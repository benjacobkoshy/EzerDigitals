using EzerDigitals.Core.Services;

namespace EzerDigitals.Core.Tests.Services;

public sealed class InvoiceCalculatorTests
{
    [Fact]
    public void Calculate_MatchesTheReferenceBill()
    {
        // Parts ₹131, labour ₹50, fees ₹25, GST 8.5% → tax 17.51, total 223.51 (8.5% of 206 = 17.51).
        var totals = InvoiceCalculator.Calculate(131m, 50m, 25m, 0m, 8.5m);

        Assert.Equal(206m, totals.SubTotal);
        Assert.Equal(17.51m, totals.TaxAmount);
        Assert.Equal(223.51m, totals.GrandTotal);
    }

    [Fact]
    public void Calculate_AppliesDiscountBeforeTax()
    {
        var totals = InvoiceCalculator.Calculate(1000m, 500m, 0m, 100m, 18m);

        Assert.Equal(1500m, totals.SubTotal);
        Assert.Equal(1400m, totals.TaxableAmount);
        Assert.Equal(252m, totals.TaxAmount);
        Assert.Equal(1652m, totals.GrandTotal);
    }

    [Fact]
    public void Calculate_RoundsTaxHalfAwayFromZero()
    {
        // 18% of 0.25 = 0.045 → 0.05 (banker's rounding would give 0.04).
        var totals = InvoiceCalculator.Calculate(0.25m, 0m, 0m, 0m, 18m);

        Assert.Equal(0.05m, totals.TaxAmount);
    }

    [Fact]
    public void Calculate_CapsDiscountAtSubtotal()
    {
        var totals = InvoiceCalculator.Calculate(100m, 0m, 0m, 500m, 18m);

        Assert.Equal(100m, totals.Discount);
        Assert.Equal(0m, totals.GrandTotal);
    }

    [Fact]
    public void Calculate_WithZeroTax_TotalEqualsSubtotal()
    {
        var totals = InvoiceCalculator.Calculate(250m, 100m, 50m, 0m, 0m);

        Assert.Equal(0m, totals.TaxAmount);
        Assert.Equal(400m, totals.GrandTotal);
    }

    [Fact]
    public void Calculate_RejectsNegativeInputs()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => InvoiceCalculator.Calculate(-1m, 0m, 0m, 0m, 0m));
        Assert.Throws<ArgumentOutOfRangeException>(() => InvoiceCalculator.Calculate(0m, 0m, 0m, 0m, -5m));
    }
}
