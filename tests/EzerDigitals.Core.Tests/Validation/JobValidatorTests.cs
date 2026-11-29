using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Entities;
using EzerDigitals.Core.Enums;
using EzerDigitals.Core.Validation;

namespace EzerDigitals.Core.Tests.Validation;

public sealed class JobValidatorTests
{
    private static SaveJobRequest ValidRequest() => new()
    {
        CustomerName = "Anil Kumar",
        MobileNumber = "98765 43210",
        Status = JobStatus.New,
        ProblemReported = "Screen cracked",
        Parts = [new SaveJobPartRequest(null, "SCR-01", "Display", 1, null, 2500m)],
    };

    [Fact]
    public void Validate_AcceptsAValidJob()
    {
        Assert.Empty(JobValidator.Validate(ValidRequest()));
    }

    [Fact]
    public void Validate_RequiresCustomerNameMobileAndProblem()
    {
        var errors = JobValidator.Validate(ValidRequest() with { CustomerName = " ", MobileNumber = "", ProblemReported = "" });

        Assert.Contains(errors, e => e.PropertyName == nameof(SaveJobRequest.CustomerName));
        Assert.Contains(errors, e => e.PropertyName == nameof(SaveJobRequest.MobileNumber));
        Assert.Contains(errors, e => e.PropertyName == nameof(SaveJobRequest.ProblemReported));
    }

    [Fact]
    public void Validate_RejectsInvalidMobileNumber()
    {
        var errors = JobValidator.Validate(ValidRequest() with { MobileNumber = "12345" });

        var error = Assert.Single(errors);
        Assert.Equal(nameof(SaveJobRequest.MobileNumber), error.PropertyName);
    }

    [Fact]
    public void Validate_RejectsUndefinedStatus()
    {
        var errors = JobValidator.Validate(ValidRequest() with { Status = (JobStatus)99 });

        Assert.Contains(errors, e => e.PropertyName == nameof(SaveJobRequest.Status));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public void Validate_RejectsQuantityBelowOne(int quantity)
    {
        var request = ValidRequest() with { Parts = [new SaveJobPartRequest(null, null, "Battery", quantity, null, 100m)] };

        var error = Assert.Single(JobValidator.Validate(request));
        Assert.Equal("Parts[0].Quantity", error.PropertyName);
    }

    [Fact]
    public void Validate_RejectsNegativeUnitPrice()
    {
        var request = ValidRequest() with { Parts = [new SaveJobPartRequest(null, null, "Battery", 1, null, -1m)] };

        var error = Assert.Single(JobValidator.Validate(request));
        Assert.Equal("Parts[0].UnitPrice", error.PropertyName);
    }

    [Fact]
    public void Validate_AllowsZeroPricedPart()
    {
        var request = ValidRequest() with { Parts = [new SaveJobPartRequest(null, null, "Screw (free)", 2, null, 0m)] };

        Assert.Empty(JobValidator.Validate(request));
    }

    [Fact]
    public void Validate_RequiresPartName()
    {
        var request = ValidRequest() with { Parts = [new SaveJobPartRequest(null, null, "", 1, null, 10m)] };

        Assert.Contains(JobValidator.Validate(request), e => e.PropertyName == "Parts[0].PartName");
    }

    [Fact]
    public void Validate_RejectsOverlongCustomerName()
    {
        var request = ValidRequest() with { CustomerName = new string('a', FieldLengths.Name + 1) };

        Assert.Contains(JobValidator.Validate(request), e => e.PropertyName == nameof(SaveJobRequest.CustomerName));
    }

    [Fact]
    public void PartsTotal_IsQuantityTimesUnitPriceSummed()
    {
        var job = new TechnicianJob();
        job.Parts.Add(new JobPart { Quantity = 2, UnitPrice = 8m });
        job.Parts.Add(new JobPart { Quantity = 2, UnitPrice = 20m });
        job.Parts.Add(new JobPart { Quantity = 1, UnitPrice = 30.50m });

        Assert.Equal(86.50m, job.PartsTotal);
    }
}
