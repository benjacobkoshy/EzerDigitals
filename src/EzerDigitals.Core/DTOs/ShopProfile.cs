namespace EzerDigitals.Core.DTOs;

/// <summary>The shop's details as printed on invoices.</summary>
public sealed record ShopProfile(
    string ShopName,
    string? Address,
    string? Phone,
    string? Email,
    string? Gstin,
    decimal DefaultTaxRate,
    string? InvoiceFooter);
