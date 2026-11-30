using EzerDigitals.Core.Enums;

namespace EzerDigitals.Core.DTOs;

/// <summary>A payment recorded against an invoice.</summary>
public sealed record PaymentDetails(int Id, decimal Amount, PaymentMethod Method, DateTime PaymentDate, string? ReferenceNumber);

/// <summary>Record money received against a generated invoice.</summary>
/// <param name="ReferenceNumber">UPI transaction ID, card slip number, cheque number, etc.</param>
public sealed record RecordPaymentRequest(int InvoiceId, decimal Amount, PaymentMethod Method, string? ReferenceNumber);

/// <summary>An invoice's payment position.</summary>
public sealed record InvoicePayments(
    int InvoiceId,
    string? InvoiceNumber,
    decimal GrandTotal,
    decimal AmountPaid,
    PaymentStatus PaymentStatus,
    IReadOnlyList<PaymentDetails> Payments)
{
    public decimal BalanceDue => GrandTotal - AmountPaid;
}

/// <summary>A row in the payments register export.</summary>
public sealed record PaymentListItem(
    DateTime PaymentDate,
    string? InvoiceNumber,
    string? JobNumber,
    string CustomerName,
    string MobileNumber,
    PaymentMethod Method,
    decimal Amount,
    string? ReferenceNumber);
