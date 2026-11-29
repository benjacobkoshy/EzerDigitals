using EzerDigitals.Core.Services;

namespace EzerDigitals.Core.Tests.Services;

public sealed class AmountInWordsTests
{
    [Theory]
    [InlineData("0", "Rupees Zero Only")]
    [InlineData("15", "Rupees Fifteen Only")]
    [InlineData("222.66", "Rupees Two Hundred Twenty Two and Sixty Six Paise Only")]
    [InlineData("1000", "Rupees One Thousand Only")]
    [InlineData("123456.50", "Rupees One Lakh Twenty Three Thousand Four Hundred Fifty Six and Fifty Paise Only")]
    [InlineData("10000000", "Rupees One Crore Only")]
    [InlineData("1234567890", "Rupees One Hundred Twenty Three Crore Forty Five Lakh Sixty Seven Thousand Eight Hundred Ninety Only")]
    public void ToIndianRupees_UsesIndianNumbering(string amount, string expected)
    {
        var value = decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Equal(expected, AmountInWords.ToIndianRupees(value));
    }
}
