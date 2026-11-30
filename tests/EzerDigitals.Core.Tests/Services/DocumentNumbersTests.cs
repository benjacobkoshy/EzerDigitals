using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Services;
using EzerDigitals.Core.Validation;

namespace EzerDigitals.Core.Tests.Services;

public sealed class DocumentNumbersTests
{
    [Theory]
    [InlineData(2026, 4, 1, "2026-27")]
    [InlineData(2026, 11, 28, "2026-27")]
    [InlineData(2027, 3, 31, "2026-27")]
    [InlineData(2027, 4, 1, "2027-28")]
    [InlineData(2099, 6, 1, "2099-00")]
    public void FinancialYear_RunsAprilToMarch(int year, int month, int day, string expected)
    {
        Assert.Equal(expected, DocumentNumbers.FinancialYear(new DateTime(year, month, day, 0, 0, 0, DateTimeKind.Local)));
    }

    [Fact]
    public void Formats_ArePaddedAndPrefixed()
    {
        var date = new DateTime(2026, 11, 28, 0, 0, 0, DateTimeKind.Local);

        Assert.Equal("JOB-00042", DocumentNumbers.FormatJobNumber(42));
        Assert.Equal("CUS-00007", DocumentNumbers.FormatCustomerCode(7));
        Assert.Equal("INV/2026-27/0003", DocumentNumbers.FormatInvoiceNumber(date, 3));
        Assert.Equal("Invoice/2026-27", DocumentNumbers.InvoiceSequence(date));
    }

    [Fact]
    public void ShopProfileValidator_ChecksGstinFormat()
    {
        var valid = new ShopProfile("Ezer Digitals", null, null, null, "32ABCDE1234F1Z5", 18m, null);
        var invalid = valid with { Gstin = "12345" };

        Assert.Empty(ShopProfileValidator.Validate(valid));
        Assert.Contains(ShopProfileValidator.Validate(invalid), e => e.PropertyName == nameof(ShopProfile.Gstin));
    }
}
