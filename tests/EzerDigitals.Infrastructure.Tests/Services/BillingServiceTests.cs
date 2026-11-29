using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Enums;
using EzerDigitals.Core.Exceptions;
using EzerDigitals.Core.Services;
using EzerDigitals.Infrastructure.Tests.TestSupport;

namespace EzerDigitals.Infrastructure.Tests.Services;

public sealed class BillingServiceTests : IAsyncLifetime
{
    private readonly TemporaryAppData _appData = new();
    private TechnicianJobService _jobs = null!;
    private BillingService _billing = null!;
    private int _jobId;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await _appData.InitializeDatabaseAsync();
        _jobs = _appData.GetRequiredService<TechnicianJobService>();
        _billing = _appData.GetRequiredService<BillingService>();

        // Parts total: 450 + 4 × 2.50 = 460.
        _jobId = (await _jobs.SaveJobAsync(TechnicianJobServiceTests.NewJob() with { Status = JobStatus.Ready }, Token)).Id;
    }

    public ValueTask DisposeAsync()
    {
        _appData.Dispose();
        return ValueTask.CompletedTask;
    }

    private SaveInvoiceRequest Request(decimal labour = 200m, decimal discount = 10m, decimal tax = 18m) =>
        new(_jobId, labour, discount, tax, [new FeeLine("Urgent charge", 50m)]);

    [Fact]
    public async Task GetBillingSheetAsync_ForNewBill_UsesJobPartsAndDefaultTaxRate()
    {
        var sheet = await _billing.GetBillingSheetAsync(_jobId, Token);

        Assert.Null(sheet.InvoiceId);
        Assert.Equal(460m, sheet.PartsSubtotal);
        Assert.Equal(18m, sheet.TaxRate);
        Assert.Equal("Anil Kumar", sheet.CustomerName);
    }

    [Fact]
    public async Task SaveDraftAsync_StoresDraftWithoutNumber()
    {
        var result = await _billing.SaveDraftAsync(Request(), Token);
        var sheet = await _billing.GetBillingSheetAsync(_jobId, Token);

        Assert.Equal(InvoiceStatus.Draft, result.Status);
        Assert.Null(result.InvoiceNumber);
        Assert.Equal(200m, sheet.LabourCharge);
        Assert.Equal(10m, sheet.Discount);
        Assert.Equal("Urgent charge", Assert.Single(sheet.OtherFees).Name);
    }

    [Fact]
    public async Task GenerateAsync_CalculatesTotalsAndAssignsFinancialYearNumber()
    {
        var result = await _billing.GenerateAsync(Request(), Token);
        var document = await _billing.GetInvoiceDocumentAsync(result.InvoiceId, Token);

        // Subtotal 460 + 200 + 50 = 710, less 10 = 700 taxable, GST 18% = 126, total 826.
        Assert.Equal(InvoiceStatus.Issued, result.Status);
        Assert.Equal("INV/2026-27/0001", result.InvoiceNumber);
        Assert.False(document.IsDraft);
        Assert.Equal(710m, document.Totals.SubTotal);
        Assert.Equal(700m, document.Totals.TaxableAmount);
        Assert.Equal(126m, document.Totals.TaxAmount);
        Assert.Equal(826m, document.Totals.GrandTotal);
        Assert.Equal("Rupees Eight Hundred Twenty Six Only", document.AmountInWords);
        Assert.Equal(4, document.Lines.Count); // 2 parts + labour + 1 fee
    }

    [Fact]
    public async Task GenerateAsync_ConvertsExistingDraft()
    {
        var draft = await _billing.SaveDraftAsync(Request(), Token);

        var issued = await _billing.GenerateAsync(Request(labour: 300m), Token);

        Assert.Equal(draft.InvoiceId, issued.InvoiceId);
        Assert.Equal(300m, (await _billing.GetBillingSheetAsync(_jobId, Token)).LabourCharge);
    }

    [Fact]
    public async Task IssuedInvoice_CannotBeChanged()
    {
        await _billing.GenerateAsync(Request(), Token);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _billing.SaveDraftAsync(Request(labour: 1m), Token));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _billing.GenerateAsync(Request(labour: 1m), Token));
    }

    [Fact]
    public async Task IssuedInvoice_KeepsItsPartsWhenTheJobChanges()
    {
        await _billing.GenerateAsync(Request(), Token);

        var job = await _jobs.GetJobAsync(_jobId, Token);
        await _jobs.SaveJobAsync(TechnicianJobServiceTests.NewJob() with { Id = _jobId, Status = JobStatus.Closed, Parts = [] }, Token);

        var sheet = await _billing.GetBillingSheetAsync(_jobId, Token);
        Assert.Equal(job.PartsTotal, sheet.PartsSubtotal);
        Assert.Equal(2, sheet.Parts.Count);
    }

    [Fact]
    public async Task GenerateAsync_NumbersInvoicesSequentiallyAndRestartsEachFinancialYear()
    {
        var otherJob = (await _jobs.SaveJobAsync(TechnicianJobServiceTests.NewJob("91234 56789", "Beena") with { Status = JobStatus.Completed }, Token)).Id;
        var thirdJob = (await _jobs.SaveJobAsync(TechnicianJobServiceTests.NewJob("81234 56789", "Charles") with { Status = JobStatus.Completed }, Token)).Id;

        var first = await _billing.GenerateAsync(Request(), Token);
        var second = await _billing.GenerateAsync(Request() with { JobId = otherJob }, Token);

        _appData.Clock.Now = new DateTimeOffset(2027, 4, 2, 9, 0, 0, TimeSpan.Zero);
        var nextYear = await _billing.GenerateAsync(Request() with { JobId = thirdJob }, Token);

        Assert.Equal("INV/2026-27/0001", first.InvoiceNumber);
        Assert.Equal("INV/2026-27/0002", second.InvoiceNumber);
        Assert.Equal("INV/2027-28/0001", nextYear.InvoiceNumber);
    }

    [Fact]
    public async Task GenerateAsync_RejectsZeroTotal()
    {
        var emptyJob = (await _jobs.SaveJobAsync(TechnicianJobServiceTests.NewJob("91234 56789") with { Parts = [] }, Token)).Id;

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _billing.GenerateAsync(new SaveInvoiceRequest(emptyJob, 0m, 0m, 18m, []), Token));
    }

    [Fact]
    public async Task GenerateAsync_RejectsInvalidBill()
    {
        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            _billing.GenerateAsync(Request(discount: 5000m), Token));

        Assert.Contains(ex.Errors, e => e.PropertyName == nameof(SaveInvoiceRequest.Discount));
    }

    [Fact]
    public async Task JobsAwaitingBilling_ExcludesBilledAndUnfinishedJobs()
    {
        await _jobs.SaveJobAsync(TechnicianJobServiceTests.NewJob("91234 56789") with { Status = JobStatus.InProgress }, Token);

        Assert.Single(await _billing.GetJobsAwaitingBillingAsync(null, Token));

        await _billing.GenerateAsync(Request(), Token);

        Assert.Empty(await _billing.GetJobsAwaitingBillingAsync(null, Token));
    }

    [Fact]
    public async Task CreatePreviewAsync_DoesNotSaveAnything()
    {
        var preview = await _billing.CreatePreviewAsync(Request(), Token);

        Assert.True(preview.IsDraft);
        Assert.Equal(826m, preview.Totals.GrandTotal);
        Assert.Null((await _billing.GetBillingSheetAsync(_jobId, Token)).InvoiceId);
    }

    [Fact]
    public async Task Dashboard_ReflectsJobsAndBilling()
    {
        await _billing.GenerateAsync(Request(), Token);

        var summary = await _appData.GetRequiredService<DashboardService>().GetSummaryAsync(Token);

        Assert.Equal(1, summary.TotalJobs);
        Assert.Equal(1, summary.ReadyJobs);
        Assert.Equal(1, summary.InvoicesToday);
        Assert.Equal(826m, summary.RevenueToday);
        Assert.Equal(826m, summary.RevenueThisMonth);
        Assert.Equal(0, summary.JobsAwaitingBilling);
        Assert.Single(summary.RecentJobs);
    }
}
