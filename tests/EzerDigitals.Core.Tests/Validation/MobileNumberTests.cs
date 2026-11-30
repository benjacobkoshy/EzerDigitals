using EzerDigitals.Core.Validation;

namespace EzerDigitals.Core.Tests.Validation;

public sealed class MobileNumberTests
{
    [Theory]
    [InlineData("9876543210")]
    [InlineData("98765 43210")]
    [InlineData("+91 98765 43210")]
    [InlineData("+91-98765-43210")]
    [InlineData("919876543210")]
    [InlineData("09876543210")]
    [InlineData(" (98765) 43210 ")]
    public void TryNormalize_AcceptsCommonFormats(string input)
    {
        Assert.True(MobileNumber.TryNormalize(input, out var normalized));
        Assert.Equal("9876543210", normalized);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("12345")]
    [InlineData("5876543210")]
    [InlineData("98765432101")]
    [InlineData("98765abc10")]
    [InlineData("98765+43210")]
    public void TryNormalize_RejectsInvalidNumbers(string? input)
    {
        Assert.False(MobileNumber.TryNormalize(input, out _));
    }

    [Fact]
    public void Format_SplitsIntoTwoGroups()
    {
        Assert.Equal("98765 43210", MobileNumber.Format("9876543210"));
    }
}
