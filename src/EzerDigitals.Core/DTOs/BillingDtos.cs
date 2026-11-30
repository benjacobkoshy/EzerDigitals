using EzerDigitals.Core.Enums;

namespace EzerDigitals.Core.DTOs;

/// <summary>Everything shown on the job billing screen.</summary>
public sealed record BillingSheet(
    int JobId,
    string JobNumber,
    DateTime JobDate,
    JobStatus JobStatus,
    string CustomerName,
    string MobileNumber,
    IReadOnlyList<BillingPartLine> Parts,
    int? InvoiceId,
    string? InvoiceNumber,
    InvoiceStatus? InvoiceStatus,
    DateTime? InvoiceDate,
    decimal LabourCharge,
    decimal Discount,
    decimal TaxRate,
    IReadOnlyList<FeeLine> OtherFees)
{
    public bool IsIssued => InvoiceStatus == Enums.InvoiceStatus.Issued;

    public decimal PartsSubtotal => Parts.Sum(p => p.LineTotal);
}

public sealed record BillingPartLine(string? PartCode, string PartName, int Quantity, decimal UnitPrice)
{
    public decimal LineTotal => Quantity * UnitPrice;
}

public sealed record FeeLine(string Name, decimal Amount);

/// <summary>The editable part of a bill. Parts always come from the job itself.</summary>
public sealed record SaveInvoiceRequest(
    int JobId,
    decimal LabourCharge,
    decimal Discount,
    decimal TaxRate,
    IReadOnlyList<FeeLine> OtherFees);

public sealed record InvoiceSaveResult(int InvoiceId, InvoiceStatus Status, string? InvoiceNumber, DateTime InvoiceDate);

/// <param name="PaymentStatus">Only generated invoices with this payment status. Null means any.</param>
public sealed record InvoiceListQuery(string? SearchText, InvoiceStatus? Status, int Page = 1, int PageSize = 50, PaymentStatus? PaymentStatus = null);

public sealed record InvoiceListItem(
    int Id,
    string? InvoiceNumber,
    InvoiceStatus Status,
    PaymentStatus PaymentStatus,
    int? JobId,
    string? JobNumber,
    string CustomerName,
    string MobileNumber,
    DateTime InvoiceDate,
    decimal GrandTotal,
    decimal AmountPaid)
{
    public decimal BalanceDue => GrandTotal - AmountPaid;
}

/// <summary>The money breakdown of a bill.</summary>
public sealed record InvoiceTotals(
    decimal PartsSubtotal,
    decimal LabourCharge,
    decimal OtherFeesTotal,
    decimal SubTotal,
    decimal Discount,
    decimal TaxableAmount,
    decimal TaxRate,
    decimal TaxAmount,
    decimal GrandTotal);

/// <summary>A fully resolved invoice, ready to preview or print.</summary>
public sealed record InvoiceDocument(
    ShopProfile Shop,
    bool IsDraft,
    string? InvoiceNumber,
    DateTime InvoiceDate,
    string? JobNumber,
    string? DeviceSummary,
    string CustomerCode,
    string CustomerName,
    string CustomerMobile,
    string? CustomerAddress,
    IReadOnlyList<InvoiceDocumentLine> Lines,
    InvoiceTotals Totals,
    string AmountInWords);

public sealed record InvoiceDocumentLine(int Number, string Description, string? ItemCode, int Quantity, decimal UnitPrice)
{
    public decimal Amount => Quantity * UnitPrice;
}
