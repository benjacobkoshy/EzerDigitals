using System.Text;
using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Enums;
using EzerDigitals.Core.Interfaces;
using EzerDigitals.Core.Services;
using EzerDigitals.Infrastructure.Export;
using EzerDigitals.Infrastructure.Tests.Services;
using EzerDigitals.Infrastructure.Tests.TestSupport;

namespace EzerDigitals.Infrastructure.Tests.Export;

public sealed class CsvExportTests : IAsyncLifetime
{
    private readonly TemporaryAppData _appData = new();
    private IExportService _export = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private string OutputPath(string name) => Path.Combine(_appData.Paths.RootDirectory, name);

    public async ValueTask InitializeAsync()
    {
        await _appData.InitializeDatabaseAsync();
        _export = _appData.GetRequiredService<IExportService>();

        var jobs = _appData.GetRequiredService<TechnicianJobService>();
        var job = await jobs.SaveJobAsync(TechnicianJobServiceTests.NewJob() with
        {
            Status = JobStatus.Ready,
            ProblemReported = "Screen \"flickers\", then goes black",
            ServiceNotes = "=HYPERLINK(\"http://example.com\")",
        }, Token);
        await jobs.SaveJobAsync(TechnicianJobServiceTests.NewJob("91234 56789", "Beena") with { Status = JobStatus.New }, Token);

        var billing = _appData.GetRequiredService<BillingService>();
        var invoice = await billing.GenerateAsync(new SaveInvoiceRequest(job.Id, 200m, 10m, 18m, [new FeeLine("Urgent", 50m)]), Token);
        await _appData.GetRequiredService<PaymentService>().RecordPaymentAsync(new RecordPaymentRequest(invoice.InvoiceId, 300m, PaymentMethod.Upi, "TXN-9"), Token);
    }

    public ValueTask DisposeAsync()
    {
        _appData.Dispose();
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task ExportJobs_WritesHeaderAndOneRowPerMatchingJob()
    {
        var path = OutputPath("jobs.csv");

        var count = await _export.ExportJobsAsync(new JobListQuery(null, [JobStatus.Ready]), path, Token);
        var lines = await File.ReadAllLinesAsync(path, Token);

        Assert.Equal(1, count);
        Assert.Equal(2, lines.Length);
        Assert.StartsWith("Job ID,Date,Customer ID,Customer Name,Mobile Number,Status", lines[0], StringComparison.Ordinal);
        Assert.Contains("JOB-00001,2026-11-28 10:30,CUS-00001,Anil Kumar,9876543210,Ready", lines[1], StringComparison.Ordinal);
        Assert.Contains("\"Screen \"\"flickers\"\", then goes black\"", lines[1], StringComparison.Ordinal);
        Assert.Contains("\"'=HYPERLINK(\"\"http://example.com\"\")\"", lines[1], StringComparison.Ordinal);
        Assert.EndsWith(",2,460.00", lines[1], StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExportFile_IsUtf8WithBom()
    {
        var path = OutputPath("bom.csv");

        await _export.ExportCustomersAsync(new CustomerListQuery(null), path, Token);
        var bytes = await File.ReadAllBytesAsync(path, Token);

        Assert.Equal(Encoding.UTF8.Preamble.ToArray(), bytes.Take(3).ToArray());
    }

    [Fact]
    public async Task ExportInvoices_IncludesPaidAndBalance()
    {
        var path = OutputPath("invoices.csv");

        var count = await _export.ExportInvoicesAsync(new InvoiceListQuery(null, null), path, Token);
        var lines = await File.ReadAllLinesAsync(path, Token);

        Assert.Equal(1, count);
        Assert.EndsWith("826.00,300.00,526.00,Partially Paid", lines[1], StringComparison.Ordinal);
        Assert.StartsWith("INV/2026-27/0001,Generated,", lines[1], StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExportPayments_ListsEachPayment()
    {
        var path = OutputPath("payments.csv");

        var count = await _export.ExportPaymentsAsync(path, Token);
        var lines = await File.ReadAllLinesAsync(path, Token);

        Assert.Equal(1, count);
        Assert.EndsWith("UPI,300.00,TXN-9", lines[1], StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExportCustomers_HonoursSearch()
    {
        var path = OutputPath("customers.csv");

        var count = await _export.ExportCustomersAsync(new CustomerListQuery("beena"), path, Token);
        var lines = await File.ReadAllLinesAsync(path, Token);

        Assert.Equal(1, count);
        Assert.StartsWith("CUS-00002,Beena,9123456789", lines[1], StringComparison.Ordinal);
    }

    [Fact]
    public async Task Export_OverwritesExistingFileAndLeavesNoTempFiles()
    {
        var path = OutputPath("overwrite.csv");
        await File.WriteAllTextAsync(path, "old content", Token);

        await _export.ExportJobsAsync(new JobListQuery(null, []), path, Token);

        Assert.StartsWith("Job ID", (await File.ReadAllLinesAsync(path, Token))[0], StringComparison.Ordinal);
        Assert.Empty(Directory.GetFiles(_appData.Paths.RootDirectory, "*.tmp"));
    }

    [Theory]
    [InlineData("plain", "plain")]
    [InlineData("a,b", "\"a,b\"")]
    [InlineData("say \"hi\"", "\"say \"\"hi\"\"\"")]
    [InlineData("line1\nline2", "\"line1\nline2\"")]
    public void Escape_QuotesWhenNeeded(string input, string expected)
    {
        Assert.Equal(expected, CsvWriter.Escape(input));
    }

    [Theory]
    [InlineData("=SUM(A1)", "'=SUM(A1)")]
    [InlineData("+91 98765", "'+91 98765")]
    [InlineData("-5", "'-5")]
    [InlineData("@cmd", "'@cmd")]
    [InlineData("Normal text", "Normal text")]
    public void Neutralise_BlocksFormulaInjection(string input, string expected)
    {
        Assert.Equal(expected, CsvWriter.Neutralise(input));
    }
}
