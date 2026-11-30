using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Exceptions;
using EzerDigitals.Core.Services;
using EzerDigitals.Infrastructure.Tests.TestSupport;

namespace EzerDigitals.Infrastructure.Tests.Services;

public sealed class CustomerServiceTests : IAsyncLifetime
{
    private readonly TemporaryAppData _appData = new();
    private CustomerService _customers = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await _appData.InitializeDatabaseAsync();
        _customers = _appData.GetRequiredService<CustomerService>();
    }

    public ValueTask DisposeAsync()
    {
        _appData.Dispose();
        return ValueTask.CompletedTask;
    }

    private static SaveCustomerRequest NewCustomer(string name = "Anil Kumar", string mobile = "98765 43210") =>
        new() { Name = name, MobileNumber = mobile, AlternateMobileNumber = "+91 91234 56789", Address = "Kochi" };

    [Fact]
    public async Task SaveAsync_CreatesCustomerWithCodeAndNormalisedNumbers()
    {
        var saved = await _customers.SaveAsync(NewCustomer(), Token);

        Assert.Equal("CUS-00001", saved.CustomerCode);
        Assert.Equal("9876543210", saved.MobileNumber);
        Assert.Equal("9123456789", saved.AlternateMobileNumber);
    }

    [Fact]
    public async Task SaveAsync_UpdatesExistingCustomer()
    {
        var created = await _customers.SaveAsync(NewCustomer(), Token);

        await _customers.SaveAsync(NewCustomer("Anil K", "70000 11111") with { Id = created.Id, AlternateMobileNumber = null }, Token);

        var reloaded = await _customers.GetAsync(created.Id, Token);
        Assert.Equal("Anil K", reloaded.Name);
        Assert.Equal("7000011111", reloaded.MobileNumber);
        Assert.Null(reloaded.AlternateMobileNumber);
        Assert.Equal(created.CustomerCode, reloaded.CustomerCode);
    }

    [Fact]
    public async Task SaveAsync_RejectsMobileNumberOfAnotherCustomer()
    {
        await _customers.SaveAsync(NewCustomer(), Token);
        var other = await _customers.SaveAsync(NewCustomer("Beena", "81111 22222"), Token);

        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            _customers.SaveAsync(NewCustomer("Beena", "9876543210") with { Id = other.Id }, Token));

        Assert.Contains(ex.Errors, e => e.PropertyName == nameof(SaveCustomerRequest.MobileNumber) && e.Message.Contains("CUS-00001", StringComparison.Ordinal));
    }

    [Fact]
    public async Task SaveAsync_RejectsInvalidInput()
    {
        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            _customers.SaveAsync(new SaveCustomerRequest { Name = "", MobileNumber = "123", AlternateMobileNumber = "abc" }, Token));

        Assert.Contains(ex.Errors, e => e.PropertyName == nameof(SaveCustomerRequest.Name));
        Assert.Contains(ex.Errors, e => e.PropertyName == nameof(SaveCustomerRequest.MobileNumber));
        Assert.Contains(ex.Errors, e => e.PropertyName == nameof(SaveCustomerRequest.AlternateMobileNumber));
    }

    [Fact]
    public async Task SearchAsync_MatchesNameCodeAndEitherMobileAndCountsJobs()
    {
        var anil = await _customers.SaveAsync(NewCustomer(), Token);
        await _customers.SaveAsync(NewCustomer("Beena", "81111 22222") with { AlternateMobileNumber = null }, Token);
        await _appData.GetRequiredService<TechnicianJobService>().SaveJobAsync(TechnicianJobServiceTests.NewJob("9876543210", "Anil Kumar"), Token);

        Assert.Single((await _customers.SearchAsync(new CustomerListQuery("anil"), Token)).Items);
        Assert.Single((await _customers.SearchAsync(new CustomerListQuery("CUS-00002"), Token)).Items);
        Assert.Single((await _customers.SearchAsync(new CustomerListQuery("91234"), Token)).Items);

        var all = await _customers.SearchAsync(new CustomerListQuery(null), Token);
        Assert.Equal(2, all.TotalCount);
        Assert.Equal(1, all.Items.Single(c => c.Id == anil.Id).JobCount);
    }
}
