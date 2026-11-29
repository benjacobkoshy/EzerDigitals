using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Enums;
using EzerDigitals.Core.Exceptions;
using EzerDigitals.Core.Services;
using EzerDigitals.Infrastructure.Tests.TestSupport;

namespace EzerDigitals.Infrastructure.Tests.Services;

public sealed class PaymentServiceTests : IAsyncLifetime
{
    private readonly TemporaryAppData _appData = new();
    private PaymentService _payments = null!;
    private BillingService _billing = null!;
    private int _jobId;
    private int _invoiceId;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await _appData.InitializeDatabaseAsync();
        _payments = _appData.GetRequiredService<PaymentService>();
        _billing = _appData.GetRequiredService<BillingService>();

        var jobs = _appData.GetRequiredService<TechnicianJobService>();
        _jobId = (await jobs.SaveJobAsync(TechnicianJobServiceTests.NewJob() with { Status = JobStatus.Ready }, Token)).Id;

        // 460 parts + 200 labour + 50 fee - 10 discount = 700; GST 18% = 126; total 826.
        _invoiceId = (await _billing.GenerateAsync(new SaveInvoiceRequest(_jobId, 200m, 10m, 18m, [new FeeLine("Urgent", 50m)]), Token)).InvoiceId;
    }

    public ValueTask DisposeAsync()
    {
        _appData.Dispose();
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task NewInvoice_IsUnpaid()
    {
        var info = await _payments.GetPaymentsAsync(_invoiceId, Token);

        Assert.Equal(PaymentStatus.Unpaid, info.PaymentStatus);
        Assert.Equal(826m, info.BalanceDue);
        Assert.Empty(info.Payments);
    }

    [Fact]
    public async Task PartialThenFullPayment_UpdatesStatusAndBalance()
    {
        var partial = await _payments.RecordPaymentAsync(new RecordPaymentRequest(_invoiceId, 500m, PaymentMethod.Upi, "UPI-123"), Token);

        Assert.Equal(PaymentStatus.PartiallyPaid, partial.PaymentStatus);
        Assert.Equal(500m, partial.AmountPaid);
        Assert.Equal(326m, partial.BalanceDue);

        var full = await _payments.RecordPaymentAsync(new RecordPaymentRequest(_invoiceId, 326m, PaymentMethod.Cash, null), Token);

        Assert.Equal(PaymentStatus.Paid, full.PaymentStatus);
        Assert.Equal(0m, full.BalanceDue);
        Assert.Equal(2, full.Payments.Count);
        Assert.Equal("UPI-123", full.Payments[0].ReferenceNumber);
    }

    [Fact]
    public async Task RecordPayment_RejectsOverpaymentAndZero()
    {
        var over = await Assert.ThrowsAsync<ValidationException>(() =>
            _payments.RecordPaymentAsync(new RecordPaymentRequest(_invoiceId, 900m, PaymentMethod.Cash, null), Token));
        var zero = await Assert.ThrowsAsync<ValidationException>(() =>
            _payments.RecordPaymentAsync(new RecordPaymentRequest(_invoiceId, 0m, PaymentMethod.Cash, null), Token));

        Assert.Contains(over.Errors, e => e.PropertyName == nameof(RecordPaymentRequest.Amount));
        Assert.Contains(zero.Errors, e => e.PropertyName == nameof(RecordPaymentRequest.Amount));
    }

    [Fact]
    public async Task RecordPayment_OnFullyPaidInvoice_IsRejected()
    {
        await _payments.RecordPaymentAsync(new RecordPaymentRequest(_invoiceId, 826m, PaymentMethod.Card, null), Token);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _payments.RecordPaymentAsync(new RecordPaymentRequest(_invoiceId, 1m, PaymentMethod.Cash, null), Token));
    }

    [Fact]
    public async Task RecordPayment_OnDraft_IsRejected()
    {
        var jobs = _appData.GetRequiredService<TechnicianJobService>();
        var otherJob = (await jobs.SaveJobAsync(TechnicianJobServiceTests.NewJob("91234 56789") with { Status = JobStatus.Ready }, Token)).Id;
        var draft = await _billing.SaveDraftAsync(new SaveInvoiceRequest(otherJob, 100m, 0m, 18m, []), Token);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _payments.RecordPaymentAsync(new RecordPaymentRequest(draft.InvoiceId, 10m, PaymentMethod.Cash, null), Token));
    }

    [Fact]
    public async Task RemovePayment_RestoresBalanceAndStatus()
    {
        var paid = await _payments.RecordPaymentAsync(new RecordPaymentRequest(_invoiceId, 826m, PaymentMethod.Cash, null), Token);

        var after = await _payments.RemovePaymentAsync(_invoiceId, paid.Payments[0].Id, Token);

        Assert.Equal(PaymentStatus.Unpaid, after.PaymentStatus);
        Assert.Equal(826m, after.BalanceDue);
        Assert.Empty((await _payments.GetPaymentsAsync(_invoiceId, Token)).Payments);
    }

    [Fact]
    public async Task InvoiceList_FiltersByPaymentStatusAndShowsBalance()
    {
        await _payments.RecordPaymentAsync(new RecordPaymentRequest(_invoiceId, 26m, PaymentMethod.Cash, null), Token);

        var partial = await _billing.SearchInvoicesAsync(new InvoiceListQuery(null, null, PaymentStatus: PaymentStatus.PartiallyPaid), Token);
        var paid = await _billing.SearchInvoicesAsync(new InvoiceListQuery(null, null, PaymentStatus: PaymentStatus.Paid), Token);

        var row = Assert.Single(partial.Items);
        Assert.Equal(800m, row.BalanceDue);
        Assert.Empty(paid.Items);
    }

    [Fact]
    public async Task Dashboard_ShowsOutstandingAmount()
    {
        await _payments.RecordPaymentAsync(new RecordPaymentRequest(_invoiceId, 326m, PaymentMethod.Upi, null), Token);

        var summary = await _appData.GetRequiredService<DashboardService>().GetSummaryAsync(Token);

        Assert.Equal(1, summary.UnpaidInvoices);
        Assert.Equal(500m, summary.OutstandingAmount);
    }
}
