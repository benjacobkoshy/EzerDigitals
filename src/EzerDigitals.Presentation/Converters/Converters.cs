using System.Globalization;
using System.Windows;
using System.Windows.Data;
using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Enums;
using EzerDigitals.Core.Validation;
using EzerDigitals.Presentation.Printing;

namespace EzerDigitals.Presentation.Converters;

/// <summary>Shows enum values as friendly text, e.g. <c>WaitingForParts</c> → "Waiting for Parts".</summary>
public sealed class EnumDisplayConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        JobStatus status => status.ToDisplayName(),
        PaymentStatus.PartiallyPaid => "Partially Paid",
        InvoiceStatus.Issued => "Generated",
        PaymentMethod.Upi => "UPI",
        PaymentMethod.BankTransfer => "Bank Transfer",
        Enum other => other.ToString(),
        _ => value,
    };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>Formats a stored 10-digit mobile number as "98765 43210".</summary>
public sealed class MobileNumberConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        MobileNumber.Format(value as string);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class InverseBooleanConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is not true;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value is not true;
}

/// <summary>Visible when the value is false; collapsed when true.</summary>
public sealed class InverseBooleanToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>Visible when the value is non-null (and, for strings, non-empty).</summary>
public sealed class NotNullToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is null || (value is string text && string.IsNullOrWhiteSpace(text)) ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>Visible when a number is zero, e.g. for "no items" messages.</summary>
public sealed class ZeroToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is 0 ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>Renders an <see cref="InvoiceDocument"/> as an A4 page for on-screen preview.</summary>
public sealed class InvoiceDocumentConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is InvoiceDocument document ? InvoiceFlowDocumentBuilder.Build(document) : null;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
