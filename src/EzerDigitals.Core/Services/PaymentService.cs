using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Entities;
using EzerDigitals.Core.Enums;
using EzerDigitals.Core.Exceptions;
using EzerDigitals.Core.Interfaces;
using EzerDigitals.Core.Validation;
using Microsoft.Extensions.Logging;

namespace EzerDigitals.Core.Services;

/// <summary>
/// Records money received against generated invoices. An invoice can be paid in one go or in parts
/// (e.g. advance plus balance). Its payment status follows the total paid: Unpaid → Partially Paid → Paid.
/// A payment entered by mistake can be removed, which recalculates the status.
/// </summary>
public sealed partial class PaymentService(
    IUnitOfWorkFactory unitOfWorkFactory,
    TimeProvider timeProvider,
    ILogger<PaymentService> logger)
{
    public async Task<InvoicePayments> GetPaymentsAsync(int invoiceId, CancellationToken cancellationToken = default)
    {
        await using var unitOfWork = unitOfWorkFactory.Create();
        var invoice = await unitOfWork.Invoices.GetWithPaymentsForUpdateAsync(invoiceId, cancellationToken).ConfigureAwait(false)
            ?? throw InvoiceNotFound();

        return ToSummary(invoice);
    }

    public async Task<InvoicePayments> RecordPaymentAsync(RecordPaymentRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await using var unitOfWork = unitOfWorkFactory.Create();
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        var invoice = await unitOfWork.Invoices.GetWithPaymentsForUpdateAsync(request.InvoiceId, cancellationToken).ConfigureAwait(false)
            ?? throw InvoiceNotFound();

        if (invoice.Status != InvoiceStatus.Issued)
        {
            throw new BusinessRuleException("Payments can only be recorded after the bill has been generated.");
        }

        if (invoice.BalanceDue <= 0)
        {
            throw new BusinessRuleException($"Invoice {invoice.InvoiceNumber} is already fully paid.");
        }

        var errors = PaymentValidator.Validate(request, invoice.BalanceDue);
        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }

        invoice.Payments.Add(new Payment
        {
            Amount = InvoiceCalculator.RoundMoney(request.Amount),
            PaymentMethod = request.Method,
            PaymentDate = timeProvider.GetLocalNow().DateTime,
            ReferenceNumber = TextInput.Clean(request.ReferenceNumber),
        });
        UpdatePaymentStatus(invoice);
        invoice.UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;

        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

        LogPaymentRecorded(invoice.InvoiceNumber ?? "?", request.Amount, request.Method, invoice.PaymentStatus);
        return ToSummary(invoice);
    }

    public async Task<InvoicePayments> RemovePaymentAsync(int invoiceId, int paymentId, CancellationToken cancellationToken = default)
    {
        await using var unitOfWork = unitOfWorkFactory.Create();
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        var invoice = await unitOfWork.Invoices.GetWithPaymentsForUpdateAsync(invoiceId, cancellationToken).ConfigureAwait(false)
            ?? throw InvoiceNotFound();
        var payment = invoice.Payments.FirstOrDefault(p => p.Id == paymentId)
            ?? throw new BusinessRuleException("This payment could not be found. It may already have been removed.");

        invoice.Payments.Remove(payment);
        unitOfWork.Invoices.RemovePayment(payment);
        UpdatePaymentStatus(invoice);
        invoice.UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;

        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

        LogPaymentRemoved(invoice.InvoiceNumber ?? "?", payment.Amount, invoice.PaymentStatus);
        return ToSummary(invoice);
    }

    /// <summary>Recalculates the amount paid and the payment status from the invoice's payments.</summary>
    internal static void UpdatePaymentStatus(Invoice invoice)
    {
        invoice.AmountPaid = invoice.Payments.Sum(p => p.Amount);
        invoice.PaymentStatus = invoice.AmountPaid switch
        {
            <= 0 => PaymentStatus.Unpaid,
            var paid when paid >= invoice.GrandTotal => PaymentStatus.Paid,
            _ => PaymentStatus.PartiallyPaid,
        };
    }

    private static InvoicePayments ToSummary(Invoice invoice) => new(
        invoice.Id,
        invoice.InvoiceNumber,
        invoice.GrandTotal,
        invoice.AmountPaid,
        invoice.PaymentStatus,
        invoice.Payments
            .OrderBy(p => p.PaymentDate)
            .ThenBy(p => p.Id)
            .Select(p => new PaymentDetails(p.Id, p.Amount, p.PaymentMethod, p.PaymentDate, p.ReferenceNumber))
            .ToList());

    private static BusinessRuleException InvoiceNotFound() =>
        new("This invoice could not be found. Refresh the list and try again.");

    [LoggerMessage(Level = LogLevel.Information, Message = "Payment of {Amount} by {Method} recorded for invoice {InvoiceNumber} (now {PaymentStatus})")]
    private partial void LogPaymentRecorded(string invoiceNumber, decimal amount, PaymentMethod method, PaymentStatus paymentStatus);

    [LoggerMessage(Level = LogLevel.Information, Message = "Payment of {Amount} removed from invoice {InvoiceNumber} (now {PaymentStatus})")]
    private partial void LogPaymentRemoved(string invoiceNumber, decimal amount, PaymentStatus paymentStatus);
}
