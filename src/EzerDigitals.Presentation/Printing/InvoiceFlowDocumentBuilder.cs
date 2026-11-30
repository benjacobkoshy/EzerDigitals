using System.Windows;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Validation;

namespace EzerDigitals.Presentation.Printing;

/// <summary>
/// Lays out an invoice as an A4 <see cref="FlowDocument"/>. The same document is used for the on-screen
/// preview and for printing (including "Microsoft Print to PDF").
/// </summary>
public static class InvoiceFlowDocumentBuilder
{
    /// <summary>A4 at 96 DPI.</summary>
    public const double A4Width = 793.7;

    public const double A4Height = 1122.5;

    private static readonly Brush Ink = Frozen(Color.FromRgb(0x1F, 0x29, 0x37));
    private static readonly Brush Muted = Frozen(Color.FromRgb(0x6B, 0x72, 0x80));
    private static readonly Brush Rule = Frozen(Color.FromRgb(0xD1, 0xD5, 0xDB));
    private static readonly Brush HeaderFill = Frozen(Color.FromRgb(0xF1, 0xF4, 0xF9));
    private static readonly Brush Accent = Frozen(Color.FromRgb(0x1D, 0x4F, 0xB8));
    private static readonly Brush Danger = Frozen(Color.FromRgb(0xC5, 0x30, 0x30));

    public static FlowDocument Build(InvoiceDocument invoice)
    {
        ArgumentNullException.ThrowIfNull(invoice);

        var document = new FlowDocument
        {
            PageWidth = A4Width,
            PageHeight = A4Height,
            PagePadding = new Thickness(48),
            ColumnWidth = double.PositiveInfinity,
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 12.5,
            Foreground = Ink,
            Background = Brushes.White,
            Language = XmlLanguage.GetLanguage(Formatting.India.IetfLanguageTag),
            TextAlignment = TextAlignment.Left,
        };

        document.Blocks.Add(BuildHeader(invoice));
        document.Blocks.Add(HorizontalRule(12));
        document.Blocks.Add(BuildParties(invoice));
        document.Blocks.Add(BuildLines(invoice));
        document.Blocks.Add(BuildTotals(invoice));
        document.Blocks.Add(new Paragraph(new Run("Amount in words: ") { FontWeight = FontWeights.SemiBold })
        {
            Inlines = { new Run(invoice.AmountInWords) { FontStyle = FontStyles.Italic } },
            Margin = new Thickness(0, 12, 0, 0),
        });
        document.Blocks.Add(BuildFooter(invoice));

        return document;
    }

    private static Table BuildHeader(InvoiceDocument invoice)
    {
        var shop = invoice.Shop;
        var table = NewTable(Star(1.4), Star(1));

        var left = new TableCell();
        left.Blocks.Add(new Paragraph(new Run(shop.ShopName)) { FontSize = 24, FontWeight = FontWeights.Bold, Foreground = Accent, Margin = new Thickness(0) });
        var details = new Paragraph { Foreground = Muted, Margin = new Thickness(0, 4, 0, 0), LineHeight = 18 };
        AddLine(details, shop.Address);
        AddLine(details, string.IsNullOrWhiteSpace(shop.Phone) ? null : "Phone: " + shop.Phone);
        AddLine(details, string.IsNullOrWhiteSpace(shop.Email) ? null : "Email: " + shop.Email);
        AddLine(details, string.IsNullOrWhiteSpace(shop.Gstin) ? null : "GSTIN: " + shop.Gstin, bold: true);
        left.Blocks.Add(details);

        var right = new TableCell { TextAlignment = TextAlignment.Right };
        var title = invoice.IsDraft
            ? new Paragraph(new Run("DRAFT – NOT A VALID INVOICE")) { Foreground = Danger }
            : new Paragraph(new Run(string.IsNullOrWhiteSpace(shop.Gstin) ? "INVOICE" : "TAX INVOICE")) { Foreground = Accent };
        title.FontSize = 18;
        title.FontWeight = FontWeights.Bold;
        title.Margin = new Thickness(0, 4, 0, 6);
        right.Blocks.Add(title);

        var meta = new Paragraph { Margin = new Thickness(0), LineHeight = 19 };
        AddLabelled(meta, "Invoice No: ", invoice.InvoiceNumber ?? "—");
        AddLabelled(meta, "Date: ", Formatting.Date(invoice.InvoiceDate));
        if (!string.IsNullOrWhiteSpace(invoice.JobNumber))
        {
            AddLabelled(meta, "Job No: ", invoice.JobNumber);
        }

        right.Blocks.Add(meta);

        table.RowGroups[0].Rows.Add(new TableRow { Cells = { left, right } });
        return table;
    }

    private static Table BuildParties(InvoiceDocument invoice)
    {
        var table = NewTable(Star(1.4), Star(1));
        table.Margin = new Thickness(0, 4, 0, 16);

        var billTo = new TableCell();
        billTo.Blocks.Add(SectionLabel("BILL TO"));
        var customer = new Paragraph { Margin = new Thickness(0), LineHeight = 18 };
        customer.Inlines.Add(new Run(invoice.CustomerName) { FontWeight = FontWeights.SemiBold, FontSize = 14 });
        AddLine(customer, "Mobile: " + MobileNumber.Format(invoice.CustomerMobile));
        AddLine(customer, invoice.CustomerAddress);
        AddLine(customer, "Customer ID: " + invoice.CustomerCode, muted: true);
        billTo.Blocks.Add(customer);

        var device = new TableCell { TextAlignment = TextAlignment.Right };
        if (!string.IsNullOrWhiteSpace(invoice.DeviceSummary))
        {
            device.Blocks.Add(SectionLabel("DEVICE"));
            device.Blocks.Add(new Paragraph(new Run(invoice.DeviceSummary)) { Margin = new Thickness(0) });
        }

        table.RowGroups[0].Rows.Add(new TableRow { Cells = { billTo, device } });
        return table;
    }

    private static Table BuildLines(InvoiceDocument invoice)
    {
        // Proportional widths only: FlowDocument tables lay out mixed fixed/star columns unreliably.
        var table = NewTable(Star(0.45), Star(4), Star(1.3), Star(0.65), Star(1.4), Star(1.5));
        table.BorderBrush = Rule;
        table.BorderThickness = new Thickness(0, 0, 0, 1);

        var header = new TableRow { Background = HeaderFill, FontWeight = FontWeights.SemiBold };
        header.Cells.Add(HeaderCell("#"));
        header.Cells.Add(HeaderCell("Description"));
        header.Cells.Add(HeaderCell("Part ID"));
        header.Cells.Add(HeaderCell("Qty", TextAlignment.Right));
        header.Cells.Add(HeaderCell("Rate", TextAlignment.Right));
        header.Cells.Add(HeaderCell("Amount", TextAlignment.Right));
        table.RowGroups[0].Rows.Add(header);

        foreach (var line in invoice.Lines)
        {
            var row = new TableRow();
            row.Cells.Add(BodyCell(line.Number.ToString(Formatting.India)));
            row.Cells.Add(BodyCell(line.Description));
            row.Cells.Add(BodyCell(line.ItemCode ?? string.Empty, foreground: Muted));
            row.Cells.Add(BodyCell(line.Quantity.ToString(Formatting.India), TextAlignment.Right));
            row.Cells.Add(BodyCell(Formatting.Money(line.UnitPrice), TextAlignment.Right));
            row.Cells.Add(BodyCell(Formatting.Money(line.Amount), TextAlignment.Right));
            table.RowGroups[0].Rows.Add(row);
        }

        if (invoice.Lines.Count == 0)
        {
            var empty = new TableRow();
            empty.Cells.Add(new TableCell(new Paragraph(new Run("No items")) { Foreground = Muted, Margin = new Thickness(6) }) { ColumnSpan = 6 });
            table.RowGroups[0].Rows.Add(empty);
        }

        return table;
    }

    private static Table BuildTotals(InvoiceDocument invoice)
    {
        var totals = invoice.Totals;
        var table = NewTable(Star(2.2), Star(1.6), Star(1.2));
        table.Margin = new Thickness(0, 8, 0, 0);

        AddTotalRow(table, "Sub Total", Formatting.Money(totals.SubTotal));
        if (totals.Discount > 0)
        {
            AddTotalRow(table, "Discount", "– " + Formatting.Money(totals.Discount));
            AddTotalRow(table, "Taxable Value", Formatting.Money(totals.TaxableAmount));
        }

        if (totals.TaxRate > 0)
        {
            AddTotalRow(table, $"GST @ {Formatting.Percent(totals.TaxRate)}", Formatting.Money(totals.TaxAmount));
        }

        var grand = AddTotalRow(table, "Grand Total", Formatting.Money(totals.GrandTotal));
        grand.FontWeight = FontWeights.Bold;
        grand.FontSize = 15;
        foreach (var cell in grand.Cells.Skip(1))
        {
            cell.BorderBrush = Ink;
            cell.BorderThickness = new Thickness(0, 1, 0, 1);
        }

        return table;
    }

    private static Table BuildFooter(InvoiceDocument invoice)
    {
        var table = NewTable(Star(1.4), Star(1));
        table.Margin = new Thickness(0, 36, 0, 0);

        var left = new TableCell();
        if (!string.IsNullOrWhiteSpace(invoice.Shop.InvoiceFooter))
        {
            left.Blocks.Add(new Paragraph(new Run(invoice.Shop.InvoiceFooter)) { Margin = new Thickness(0, 0, 0, 6) });
        }

        left.Blocks.Add(new Paragraph(new Run("This is a computer-generated invoice.")) { Foreground = Muted, FontSize = 11, Margin = new Thickness(0) });

        var right = new TableCell { TextAlignment = TextAlignment.Right };
        right.Blocks.Add(new Paragraph(new Run("For " + invoice.Shop.ShopName)) { FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 44) });
        right.Blocks.Add(new Paragraph(new Run("Authorised Signatory")) { Foreground = Muted, Margin = new Thickness(0) });

        table.RowGroups[0].Rows.Add(new TableRow { Cells = { left, right } });
        return table;
    }

    private static TableRow AddTotalRow(Table table, string label, string value)
    {
        var row = new TableRow();
        row.Cells.Add(new TableCell());
        row.Cells.Add(new TableCell(new Paragraph(new Run(label)) { Margin = new Thickness(6, 4, 6, 4) }) { TextAlignment = TextAlignment.Right });
        row.Cells.Add(new TableCell(new Paragraph(new Run(value)) { Margin = new Thickness(6, 4, 6, 4) }) { TextAlignment = TextAlignment.Right });
        table.RowGroups[0].Rows.Add(row);
        return row;
    }

    private static GridLength Star(double weight) => new(weight, GridUnitType.Star);

    private static Table NewTable(params GridLength[] columns)
    {
        var table = new Table { CellSpacing = 0, Margin = new Thickness(0) };
        foreach (var width in columns)
        {
            table.Columns.Add(new TableColumn { Width = width });
        }

        table.RowGroups.Add(new TableRowGroup());
        return table;
    }

    private static TableCell HeaderCell(string text, TextAlignment alignment = TextAlignment.Left) =>
        new(new Paragraph(new Run(text)) { Margin = new Thickness(6, 7, 6, 7) })
        {
            TextAlignment = alignment,
            BorderBrush = Rule,
            BorderThickness = new Thickness(0, 1, 0, 1),
        };

    private static TableCell BodyCell(string text, TextAlignment alignment = TextAlignment.Left, Brush? foreground = null)
    {
        var paragraph = new Paragraph(new Run(text)) { Margin = new Thickness(6, 6, 6, 6) };
        if (foreground is not null)
        {
            paragraph.Foreground = foreground;
        }

        return new TableCell(paragraph)
        {
            TextAlignment = alignment,
            BorderBrush = Rule,
            BorderThickness = new Thickness(0, 0, 0, 1),
        };
    }

    private static Paragraph SectionLabel(string text) =>
        new(new Run(text)) { Foreground = Muted, FontSize = 11, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) };

    private static Paragraph HorizontalRule(double bottomMargin) =>
        new() { BorderBrush = Rule, BorderThickness = new Thickness(0, 0, 0, 1), Margin = new Thickness(0, 10, 0, bottomMargin), FontSize = 1 };

    private static void AddLine(Paragraph paragraph, string? text, bool bold = false, bool muted = false)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        if (paragraph.Inlines.Count > 0)
        {
            paragraph.Inlines.Add(new LineBreak());
        }

        var run = new Run(text);
        if (bold)
        {
            run.FontWeight = FontWeights.SemiBold;
            run.Foreground = Ink;
        }

        if (muted)
        {
            run.Foreground = Muted;
        }

        paragraph.Inlines.Add(run);
    }

    private static void AddLabelled(Paragraph paragraph, string label, string value)
    {
        if (paragraph.Inlines.Count > 0)
        {
            paragraph.Inlines.Add(new LineBreak());
        }

        paragraph.Inlines.Add(new Run(label) { Foreground = Muted });
        paragraph.Inlines.Add(new Run(value) { FontWeight = FontWeights.SemiBold });
    }

    private static SolidColorBrush Frozen(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}
