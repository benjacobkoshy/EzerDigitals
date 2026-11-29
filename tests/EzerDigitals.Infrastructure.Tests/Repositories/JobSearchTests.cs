using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Enums;
using EzerDigitals.Core.Services;
using EzerDigitals.Infrastructure.Tests.Services;
using EzerDigitals.Infrastructure.Tests.TestSupport;

namespace EzerDigitals.Infrastructure.Tests.Repositories;

public sealed class JobSearchTests : IAsyncLifetime
{
    private readonly TemporaryAppData _appData = new();
    private TechnicianJobService _service = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await _appData.InitializeDatabaseAsync();
        _service = _appData.GetRequiredService<TechnicianJobService>();

        await Create("Anil Kumar", "9876543210", JobStatus.New);
        await Create("Beena Thomas", "9123456789", JobStatus.Ready);
        await Create("Chandran P", "8000011111", JobStatus.WaitingForParts);
        await Create("Anitha 100%", "7000022222", JobStatus.Ready);
    }

    public ValueTask DisposeAsync()
    {
        _appData.Dispose();
        return ValueTask.CompletedTask;
    }

    [Theory]
    [InlineData("anil", 1)]
    [InlineData("ANI", 2)]
    [InlineData("JOB-00002", 1)]
    [InlineData("91234", 1)]
    [InlineData("+91 91234 56789", 1)]
    [InlineData("100%", 1)]
    [InlineData("nobody", 0)]
    public async Task SearchAsync_MatchesJobNumberNameOrMobile(string text, int expected)
    {
        var result = await _service.SearchAsync(new JobListQuery(text, []), Token);

        Assert.Equal(expected, result.TotalCount);
    }

    [Fact]
    public async Task SearchAsync_FiltersByStatus()
    {
        var result = await _service.SearchAsync(new JobListQuery(null, [JobStatus.Ready, JobStatus.WaitingForParts]), Token);

        Assert.Equal(3, result.TotalCount);
        Assert.All(result.Items, j => Assert.Contains(j.Status, new[] { JobStatus.Ready, JobStatus.WaitingForParts }));
    }

    [Fact]
    public async Task SearchAsync_CombinesSearchAndStatus()
    {
        var result = await _service.SearchAsync(new JobListQuery("ani", [JobStatus.Ready]), Token);

        var job = Assert.Single(result.Items);
        Assert.Equal("Anitha 100%", job.CustomerName);
    }

    [Fact]
    public async Task SearchAsync_PagesNewestFirst()
    {
        var firstPage = await _service.SearchAsync(new JobListQuery(null, [], Page: 1, PageSize: 3), Token);
        var secondPage = await _service.SearchAsync(new JobListQuery(null, [], Page: 2, PageSize: 3), Token);

        Assert.Equal(4, firstPage.TotalCount);
        Assert.Equal(2, firstPage.TotalPages);
        Assert.Equal(["JOB-00004", "JOB-00003", "JOB-00002"], firstPage.Items.Select(j => j.JobNumber));
        Assert.Equal("JOB-00001", Assert.Single(secondPage.Items).JobNumber);
        Assert.True(firstPage.HasNextPage);
        Assert.False(secondPage.HasNextPage);
    }

    private async Task Create(string name, string mobile, JobStatus status)
    {
        _appData.Clock.Now = _appData.Clock.Now.AddMinutes(1);
        await _service.SaveJobAsync(TechnicianJobServiceTests.NewJob(mobile, name) with { Status = status }, Token);
    }
}
