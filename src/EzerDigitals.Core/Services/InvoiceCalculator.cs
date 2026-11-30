using EzerDigitals.Core.DTOs;

namespace EzerDigitals.Core.Services;

/// <summary>
/// The single source of truth for bill arithmetic, used both for the live totals on screen and for
/// what is saved. GST is charged on the subtotal after discount and rounded to the paisa
/// (half away from zero).
/// </summary>
public static class InvoiceCalculator
{
    public static InvoiceTotals Calculate(
        decimal partsSubtotal,
        decimal labourCharge,
        decimal otherFeesTotal,
        decimal discount,
        decimal taxRatePercent)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(partsSubtotal);
        ArgumentOutOfRangeException.ThrowIfNegative(labourCharge);
        ArgumentOutOfRangeException.ThrowIfNegative(otherFeesTotal);
        ArgumentOutOfRangeException.ThrowIfNegative(discount);
        ArgumentOutOfRangeException.ThrowIfNegative(taxRatePercent);

        var subTotal = RoundMoney(partsSubtotal + labourCharge + otherFeesTotal);
        var appliedDiscount = Math.Min(RoundMoney(discount), subTotal);
        var taxable = subTotal - appliedDiscount;
        var tax = RoundMoney(taxable * taxRatePercent / 100m);

        return new InvoiceTotals(
            PartsSubtotal: RoundMoney(partsSubtotal),
            LabourCharge: RoundMoney(labourCharge),
            OtherFeesTotal: RoundMoney(otherFeesTotal),
            SubTotal: subTotal,
            Discount: appliedDiscount,
            TaxableAmount: taxable,
            TaxRate: taxRatePercent,
            TaxAmount: tax,
            GrandTotal: taxable + tax);
    }

    public static decimal RoundMoney(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
