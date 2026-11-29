using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Entities;
using EzerDigitals.Core.Exceptions;
using EzerDigitals.Core.Interfaces;
using EzerDigitals.Core.Validation;
using Microsoft.Extensions.Logging;

namespace EzerDigitals.Core.Services;

/// <summary>
/// Customer management: search, create and edit. Customers are also created automatically when a job
/// is saved for a new mobile number. The mobile number identifies a customer, so it must be unique.
/// </summary>
public sealed partial class CustomerService(
    IUnitOfWorkFactory unitOfWorkFactory,
    TimeProvider timeProvider,
    ILogger<CustomerService> logger)
{
    public async Task<PagedResult<CustomerListItem>> SearchAsync(CustomerListQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        await using var unitOfWork = unitOfWorkFactory.Create();
        return await unitOfWork.Customers.SearchAsync(query, cancellationToken).ConfigureAwait(false);
    }

    public async Task<CustomerDetails> GetAsync(int customerId, CancellationToken cancellationToken = default)
    {
        await using var unitOfWork = unitOfWorkFactory.Create();
        var customer = await unitOfWork.Customers.GetForUpdateAsync(customerId, cancellationToken).ConfigureAwait(false)
            ?? throw CustomerNotFound();

        return ToDetails(customer);
    }

    /// <summary>Finds an existing customer by mobile number in any common format. Returns null if not found or invalid.</summary>
    public async Task<CustomerLookup?> FindByMobileAsync(string? mobileNumber, CancellationToken cancellationToken = default)
    {
        if (!MobileNumber.TryNormalize(mobileNumber, out var normalized))
        {
            return null;
        }

        await using var unitOfWork = unitOfWorkFactory.Create();
        var customer = await unitOfWork.Customers.FindByMobileAsync(normalized, cancellationToken).ConfigureAwait(false);

        return customer is null
            ? null
            : new CustomerLookup(customer.Id, customer.CustomerCode, customer.Name, customer.MobileNumber, customer.Address);
    }

    public async Task<CustomerDetails> SaveAsync(SaveCustomerRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var errors = CustomerValidator.Validate(request);
        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }

        MobileNumber.TryNormalize(request.MobileNumber, out var mobile);
        string? alternate = null;
        if (!string.IsNullOrWhiteSpace(request.AlternateMobileNumber))
        {
            MobileNumber.TryNormalize(request.AlternateMobileNumber, out var normalizedAlternate);
            alternate = normalizedAlternate;
        }

        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;

        await using var unitOfWork = unitOfWorkFactory.Create();
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        var owner = await unitOfWork.Customers.FindByMobileAsync(mobile, cancellationToken).ConfigureAwait(false);
        if (owner is not null && owner.Id != request.Id)
        {
            throw new ValidationException(
            [
                new ValidationError(nameof(request.MobileNumber), $"This mobile number already belongs to customer {owner.CustomerCode} ({owner.Name})."),
            ]);
        }

        Customer customer;
        var isNew = request.Id is null;
        if (isNew)
        {
            var number = await unitOfWork.Sequences.NextValueAsync(DocumentNumbers.CustomerSequence, cancellationToken).ConfigureAwait(false);
            customer = new Customer { CustomerCode = DocumentNumbers.FormatCustomerCode(number), CreatedAt = nowUtc };
            unitOfWork.Customers.Add(customer);
        }
        else
        {
            customer = await unitOfWork.Customers.GetForUpdateAsync(request.Id!.Value, cancellationToken).ConfigureAwait(false)
                ?? throw CustomerNotFound();
        }

        customer.Name = TextInput.Required(request.Name);
        customer.MobileNumber = mobile;
        customer.AlternateMobileNumber = alternate;
        customer.Address = TextInput.Clean(request.Address);
        customer.UpdatedAt = nowUtc;

        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

        LogCustomerSaved(customer.CustomerCode, isNew);
        return ToDetails(customer);
    }

    private static CustomerDetails ToDetails(Customer customer) => new(
        customer.Id, customer.CustomerCode, customer.Name, customer.MobileNumber, customer.AlternateMobileNumber, customer.Address);

    private static BusinessRuleException CustomerNotFound() =>
        new("This customer could not be found. Refresh the list and try again.");

    [LoggerMessage(Level = LogLevel.Information, Message = "Customer {CustomerCode} saved (new: {IsNew})")]
    private partial void LogCustomerSaved(string customerCode, bool isNew);
}
