using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Entities;
using EzerDigitals.Core.Enums;
using EzerDigitals.Core.Exceptions;
using EzerDigitals.Core.Interfaces;
using EzerDigitals.Core.Services;
using EzerDigitals.Infrastructure.Tests.TestSupport;

namespace EzerDigitals.Infrastructure.Tests.Services;

public sealed class TechnicianJobServiceTests : IAsyncLifetime
{
    private readonly TemporaryAppData _appData = new();
    private TechnicianJobService _service = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await _appData.InitializeDatabaseAsync();
        _service = _appData.GetRequiredService<TechnicianJobService>();
    }

    public ValueTask DisposeAsync()
    {
        _appData.Dispose();
        return ValueTask.CompletedTask;
    }

    internal static SaveJobRequest NewJob(string mobile = "98765 43210", string name = "Anil Kumar") => new()
    {
        CustomerName = name,
        MobileNumber = mobile,
        Address = "MG Road, Kochi",
        Status = JobStatus.New,
        DeviceCategory = "Mobile Phone",
        Brand = "Samsung",
        Model = "Galaxy A52",
        ProblemReported = "Phone does not charge",
        Parts =
        [
            new SaveJobPartRequest(null, "CHG-01", "Charging port", 1, null, 450m),
            new SaveJobPartRequest(null, null, "Screws", 4, "M1.4", 2.5m),
        ],
    };

    [Fact]
    public async Task SaveJobAsync_CreatesJobCustomerAndParts()
    {
        var result = await _service.SaveJobAsync(NewJob(), Token);

        Assert.True(result.WasCreated);
        Assert.Equal("JOB-00001", result.JobNumber);

        var job = await _service.GetJobAsync(result.Id, Token);
        Assert.Equal("Anil Kumar", job.CustomerName);
        Assert.Equal("9876543210", job.MobileNumber);
        Assert.Equal("CUS-00001", job.CustomerCode);
        Assert.Equal(JobStatus.New, job.Status);
        Assert.Equal(new DateTime(2026, 11, 28, 10, 30, 0, DateTimeKind.Unspecified), job.JobDate, TimeSpan.FromSeconds(1));
        Assert.Equal(2, job.Parts.Count);
        Assert.Equal(460m, job.PartsTotal);
    }

    [Fact]
    public async Task SaveJobAsync_AssignsSequentialJobNumbers()
    {
        var first = await _service.SaveJobAsync(NewJob(), Token);
        var second = await _service.SaveJobAsync(NewJob("91234 56789", "Beena"), Token);

        Assert.Equal("JOB-00001", first.JobNumber);
        Assert.Equal("JOB-00002", second.JobNumber);
    }

    [Fact]
    public async Task SaveJobAsync_ReusesCustomerWithSameMobileNumber()
    {
        var first = await _service.SaveJobAsync(NewJob("9876543210"), Token);
        var second = await _service.SaveJobAsync(NewJob("+91 98765-43210", "Anil K."), Token);

        var firstJob = await _service.GetJobAsync(first.Id, Token);
        var secondJob = await _service.GetJobAsync(second.Id, Token);

        Assert.Equal(firstJob.CustomerCode, secondJob.CustomerCode);
        Assert.Equal("Anil K.", secondJob.CustomerName);
    }

    [Fact]
    public async Task SaveJobAsync_UpdatesFieldsStatusAndParts()
    {
        var created = await _service.SaveJobAsync(NewJob(), Token);
        var original = await _service.GetJobAsync(created.Id, Token);
        var keptPart = original.Parts.Single(p => p.PartName == "Charging port");

        var update = NewJob() with
        {
            Id = created.Id,
            Status = JobStatus.WaitingForParts,
            ServiceNotes = "Port replaced, waiting for battery",
            Parts =
            [
                new SaveJobPartRequest(keptPart.Id, "CHG-01", "Charging port", 2, null, 400m),
                new SaveJobPartRequest(null, "BAT-02", "Battery", 1, null, 1200m),
            ],
        };

        var result = await _service.SaveJobAsync(update, Token);
        var job = await _service.GetJobAsync(created.Id, Token);

        Assert.False(result.WasCreated);
        Assert.Equal(original.JobNumber, job.JobNumber);
        Assert.Equal(JobStatus.WaitingForParts, job.Status);
        Assert.Equal("Port replaced, waiting for battery", job.ServiceNotes);
        Assert.Equal(2, job.Parts.Count);
        Assert.DoesNotContain(job.Parts, p => p.PartName == "Screws");
        Assert.Equal(keptPart.Id, job.Parts.Single(p => p.PartName == "Charging port").Id);
        Assert.Equal(2000m, job.PartsTotal);
    }

    [Theory]
    [InlineData(JobStatus.Diagnosing)]
    [InlineData(JobStatus.Ready)]
    [InlineData(JobStatus.Cancelled)]
    public async Task SaveJobAsync_ChangesStatus(JobStatus status)
    {
        var created = await _service.SaveJobAsync(NewJob(), Token);

        await _service.SaveJobAsync(NewJob() with { Id = created.Id, Status = status }, Token);

        Assert.Equal(status, (await _service.GetJobAsync(created.Id, Token)).Status);
    }

    [Fact]
    public async Task SaveJobAsync_RejectsInvalidInputWithoutSaving()
    {
        var invalid = NewJob() with { MobileNumber = "123", Parts = [new SaveJobPartRequest(null, null, "Battery", 0, null, -5m)] };

        var ex = await Assert.ThrowsAsync<ValidationException>(() => _service.SaveJobAsync(invalid, Token));

        Assert.Contains(ex.Errors, e => e.PropertyName == "MobileNumber");
        Assert.Contains(ex.Errors, e => e.PropertyName == "Parts[0].Quantity");
        Assert.Contains(ex.Errors, e => e.PropertyName == "Parts[0].UnitPrice");
        Assert.Equal(0, (await _service.SearchAsync(new JobListQuery(null, []), Token)).TotalCount);
    }

    [Fact]
    public async Task SaveJobAsync_ForMissingJob_ThrowsBusinessRuleException()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.SaveJobAsync(NewJob() with { Id = 999 }, Token));
    }

    [Fact]
    public async Task Database_PreventsDuplicateJobNumbers()
    {
        await _service.SaveJobAsync(NewJob(), Token);

        await using var unitOfWork = _appData.GetRequiredService<IUnitOfWorkFactory>().Create();
        var customer = new Customer { CustomerCode = "CUS-99999", Name = "Test", MobileNumber = "9000000000" };
        unitOfWork.Customers.Add(customer);
        unitOfWork.Jobs.Add(new TechnicianJob { JobNumber = "JOB-00001", Customer = customer, ProblemReported = "Duplicate" });

        await Assert.ThrowsAsync<DuplicateRecordException>(() => unitOfWork.SaveChangesAsync(Token));
    }
}
