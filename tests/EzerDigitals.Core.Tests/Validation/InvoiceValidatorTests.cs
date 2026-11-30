using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Validation;

namespace EzerDigitals.Core.Tests.Validation;

public sealed class InvoiceValidatorTests
{
    [Fact]
    public void Validate_AcceptsAValidBill()
    {
        var request = new SaveInvoiceRequest(1, 50m, 10m, 18m, [new FeeLine("Urgent charge", 15m)]);

        Assert.Empty(InvoiceValidator.Validate(request, partsSubtotal: 131m));
    }

    [Fact]
    public void Validate_RejectsNegativeAmounts()
    {
        var request = new SaveInvoiceRequest(1, -1m, -1m, 18m, [new FeeLine("Fee", -5m)]);

        var errors = InvoiceValidator.Validate(request, 0m);

        Assert.Contains(errors, e => e.PropertyName == nameof(SaveInvoiceRequest.LabourCharge));
        Assert.Contains(errors, e => e.PropertyName == nameof(SaveInvoiceRequest.Discount));
        Assert.Contains(errors, e => e.PropertyName == "OtherFees[0]");
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Validate_RejectsTaxRateOutsideRange(int taxRate)
    {
        var request = new SaveInvoiceRequest(1, 0m, 0m, taxRate, []);

        Assert.Contains(InvoiceValidator.Validate(request, 100m), e => e.PropertyName == nameof(SaveInvoiceRequest.TaxRate));
    }

    [Fact]
    public void Validate_RejectsDiscountAboveSubtotal()
    {
        var request = new SaveInvoiceRequest(1, 50m, 500m, 18m, []);

        Assert.Contains(InvoiceValidator.Validate(request, 100m), e => e.PropertyName == nameof(SaveInvoiceRequest.Discount));
    }

    [Fact]
    public void Validate_RequiresFeeName()
    {
        var request = new SaveInvoiceRequest(1, 0m, 0m, 0m, [new FeeLine(" ", 10m)]);

        Assert.Contains(InvoiceValidator.Validate(request, 0m), e => e.PropertyName == "OtherFees[0]");
    }
}
