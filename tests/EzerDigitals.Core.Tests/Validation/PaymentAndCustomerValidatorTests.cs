using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Entities;
using EzerDigitals.Core.Enums;
using EzerDigitals.Core.Services;
using EzerDigitals.Core.Validation;

namespace EzerDigitals.Core.Tests.Validation;

public sealed class PaymentAndCustomerValidatorTests
{
    [Theory]
    [InlineData("100", true)]
    [InlineData("500", true)]
    [InlineData("500.01", false)]
    [InlineData("0", false)]
    [InlineData("-1", false)]
    public void PaymentAmount_MustBePositiveAndWithinBalance(string amount, bool valid)
    {
        var request = new RecordPaymentRequest(1, decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture), PaymentMethod.Cash, null);

        Assert.Equal(valid, PaymentValidator.Validate(request, balanceDue: 500m).Count == 0);
    }

    [Fact]
    public void PaymentMethod_MustBeDefined()
    {
        var request = new RecordPaymentRequest(1, 10m, (PaymentMethod)42, null);

        Assert.Contains(PaymentValidator.Validate(request, 100m), e => e.PropertyName == nameof(RecordPaymentRequest.Method));
    }

    [Theory]
    [InlineData(0, PaymentStatus.Unpaid)]
    [InlineData(1, PaymentStatus.PartiallyPaid)]
    [InlineData(100, PaymentStatus.Paid)]
    public void PaymentStatus_FollowsAmountPaid(int paid, PaymentStatus expected)
    {
        var invoice = new Invoice { GrandTotal = 100m };
        if (paid > 0)
        {
            invoice.Payments.Add(new Payment { Amount = paid });
        }

        PaymentService.UpdatePaymentStatus(invoice);

        Assert.Equal(expected, invoice.PaymentStatus);
        Assert.Equal(paid, invoice.AmountPaid);
    }

    [Fact]
    public void Customer_AlternateNumberMustDifferFromMain()
    {
        var request = new SaveCustomerRequest { Name = "A", MobileNumber = "9876543210", AlternateMobileNumber = "+91 98765 43210" };

        Assert.Contains(CustomerValidator.Validate(request), e => e.PropertyName == nameof(SaveCustomerRequest.AlternateMobileNumber));
    }

    [Fact]
    public void Customer_ValidWithoutAlternateOrAddress()
    {
        Assert.Empty(CustomerValidator.Validate(new SaveCustomerRequest { Name = "A", MobileNumber = "9876543210" }));
    }
}
