using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Entities;
using EzerDigitals.Core.Exceptions;
using EzerDigitals.Core.Interfaces;
using EzerDigitals.Core.Validation;
using Microsoft.Extensions.Logging;

namespace EzerDigitals.Core.Services;

/// <summary>Use cases for technician jobs: listing, loading and saving a job with its customer and parts.</summary>
public sealed partial class TechnicianJobService(
    IUnitOfWorkFactory unitOfWorkFactory,
    TimeProvider timeProvider,
    ILogger<TechnicianJobService> logger)
{
    public async Task<PagedResult<JobListItem>> SearchAsync(JobListQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        await using var unitOfWork = unitOfWorkFactory.Create();
        return await unitOfWork.Jobs.SearchAsync(query, cancellationToken).ConfigureAwait(false);
    }

    public async Task<JobDetails> GetJobAsync(int jobId, CancellationToken cancellationToken = default)
    {
        await using var unitOfWork = unitOfWorkFactory.Create();
        var job = await unitOfWork.Jobs.GetReadOnlyAsync(jobId, cancellationToken).ConfigureAwait(false)
            ?? throw JobNotFound();

        return ToDetails(job);
    }

    /// <summary>
    /// Creates or updates a job. The customer is matched by mobile number: an existing customer is linked
    /// and their name/address updated, otherwise a new customer is created. The customer, the job, its parts
    /// and the number sequences are written in one transaction.
    /// </summary>
    public async Task<SaveJobResult> SaveJobAsync(SaveJobRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var errors = JobValidator.Validate(request);
        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }

        MobileNumber.TryNormalize(request.MobileNumber, out var mobileNumber);
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;

        await using var unitOfWork = unitOfWorkFactory.Create();
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        var customer = await ResolveCustomerAsync(unitOfWork, request, mobileNumber, nowUtc, cancellationToken).ConfigureAwait(false);

        TechnicianJob job;
        var isNew = request.Id is null;
        if (isNew)
        {
            var number = await unitOfWork.Sequences.NextValueAsync(DocumentNumbers.JobSequence, cancellationToken).ConfigureAwait(false);
            job = new TechnicianJob
            {
                JobNumber = DocumentNumbers.FormatJobNumber(number),
                JobDate = timeProvider.GetLocalNow().DateTime,
                CreatedAt = nowUtc,
            };
            unitOfWork.Jobs.Add(job);
        }
        else
        {
            job = await unitOfWork.Jobs.GetForUpdateAsync(request.Id!.Value, cancellationToken).ConfigureAwait(false)
                ?? throw JobNotFound();
        }

        var previousStatus = job.Status;

        job.Customer = customer;
        job.Status = request.Status;
        job.DeviceCategory = TextInput.Clean(request.DeviceCategory);
        job.Brand = TextInput.Clean(request.Brand);
        job.Model = TextInput.Clean(request.Model);
        job.SerialNumber = TextInput.Clean(request.SerialNumber);
        job.ProblemReported = TextInput.Required(request.ProblemReported);
        job.ServiceNotes = TextInput.Clean(request.ServiceNotes);
        job.UpdatedAt = nowUtc;

        SyncParts(job, request.Parts, nowUtc);

        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

        if (isNew)
        {
            LogJobCreated(job.JobNumber, job.Status, job.Parts.Count);
        }
        else
        {
            LogJobUpdated(job.JobNumber, previousStatus, job.Status, job.Parts.Count);
        }

        return new SaveJobResult(job.Id, job.JobNumber, isNew);
    }

    internal static JobDetails ToDetails(TechnicianJob job) => new(
        job.Id,
        job.JobNumber,
        job.JobDate,
        job.Status,
        job.Customer.CustomerCode,
        job.Customer.Name,
        job.Customer.MobileNumber,
        job.Customer.Address,
        job.DeviceCategory,
        job.Brand,
        job.Model,
        job.SerialNumber,
        job.ProblemReported,
        job.ServiceNotes,
        job.Parts
            .OrderBy(p => p.Id)
            .Select(p => new JobPartDetails(p.Id, p.PartCode, p.PartName, p.Quantity, p.Description, p.UnitPrice))
            .ToList());

    private static async Task<Customer> ResolveCustomerAsync(
        IUnitOfWork unitOfWork,
        SaveJobRequest request,
        string mobileNumber,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var customer = await unitOfWork.Customers.FindByMobileAsync(mobileNumber, cancellationToken).ConfigureAwait(false);
        if (customer is null)
        {
            var number = await unitOfWork.Sequences.NextValueAsync(DocumentNumbers.CustomerSequence, cancellationToken).ConfigureAwait(false);
            customer = new Customer
            {
                CustomerCode = DocumentNumbers.FormatCustomerCode(number),
                MobileNumber = mobileNumber,
                CreatedAt = nowUtc,
            };
            unitOfWork.Customers.Add(customer);
        }

        customer.Name = TextInput.Required(request.CustomerName);
        customer.Address = TextInput.Clean(request.Address);
        customer.UpdatedAt = nowUtc;
        return customer;
    }

    private static void SyncParts(TechnicianJob job, IReadOnlyList<SaveJobPartRequest> requested, DateTime nowUtc)
    {
        var keptIds = requested.Where(p => p.Id is not null).Select(p => p.Id!.Value).ToHashSet();
        job.Parts.RemoveAll(p => p.Id != 0 && !keptIds.Contains(p.Id));

        foreach (var row in requested)
        {
            JobPart part;
            if (row.Id is { } id)
            {
                part = job.Parts.FirstOrDefault(p => p.Id == id)
                    ?? throw new BusinessRuleException("One of the parts was removed by someone else. Please reopen the job and try again.");
            }
            else
            {
                part = new JobPart { CreatedAt = nowUtc };
                job.Parts.Add(part);
            }

            part.PartCode = TextInput.Clean(row.PartCode);
            part.PartName = TextInput.Required(row.PartName);
            part.Quantity = row.Quantity;
            part.Description = TextInput.Clean(row.Description);
            part.UnitPrice = InvoiceCalculator.RoundMoney(row.UnitPrice);
        }
    }

    private static BusinessRuleException JobNotFound() =>
        new("This job could not be found. It may have been removed. Refresh the job list and try again.");

    [LoggerMessage(Level = LogLevel.Information, Message = "Job {JobNumber} created (status {Status}, {PartCount} part(s))")]
    private partial void LogJobCreated(string jobNumber, Enums.JobStatus status, int partCount);

    [LoggerMessage(Level = LogLevel.Information, Message = "Job {JobNumber} updated (status {PreviousStatus} -> {Status}, {PartCount} part(s))")]
    private partial void LogJobUpdated(string jobNumber, Enums.JobStatus previousStatus, Enums.JobStatus status, int partCount);
}
