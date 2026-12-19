using System.Windows;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using EzerDigitals.Core.DTOs;

namespace EzerDigitals.Presentation.Printing;

/// <summary>Page setup, colours and building blocks shared by the printed documents (invoice, job card).</summary>
internal static class DocumentLayout
{
    /// <summary>A4 at 96 DPI.</summary>
    public const double A4Width = 793.7;

    public const double A4Height = 1122.5;

    public static readonly Brush Ink = Frozen(Color.FromRgb(0x1F, 0x29, 0x37));
    public static readonly Brush Muted = Frozen(Color.FromRgb(0x6B, 0x72, 0x80));
    public static readonly Brush Rule = Frozen(Color.FromRgb(0xD1, 0xD5, 0xDB));
    public static readonly Brush HeaderFill = Frozen(Color.FromRgb(0xF1, 0xF4, 0xF9));
    public static readonly Brush Accent = Frozen(Color.FromRgb(0x1D, 0x4F, 0xB8));
    public static readonly Brush Danger = Frozen(Color.FromRgb(0xC5, 0x30, 0x30));

    public static FlowDocument NewA4Document() => new()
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

    /// <summary>The shop name and contact details at the top left of every document.</summary>
    public static TableCell ShopCell(ShopProfile shop)
    {
        ArgumentNullException.ThrowIfNull(shop);

        var cell = new TableCell();
        cell.Blocks.Add(new Paragraph(new Run(shop.ShopName)) { FontSize = 24, FontWeight = FontWeights.Bold, Foreground = Accent, Margin = new Thickness(0) });
        var details = new Paragraph { Foreground = Muted, Margin = new Thickness(0, 4, 0, 0), LineHeight = 18 };
        AddLine(details, shop.Address);
        AddLine(details, string.IsNullOrWhiteSpace(shop.Phone) ? null : "Phone: " + shop.Phone);
        AddLine(details, string.IsNullOrWhiteSpace(shop.Email) ? null : "Email: " + shop.Email);
        AddLine(details, string.IsNullOrWhiteSpace(shop.Gstin) ? null : "GSTIN: " + shop.Gstin, bold: true);
        cell.Blocks.Add(details);
        return cell;
    }

    public static GridLength Star(double weight) => new(weight, GridUnitType.Star);

    public static Table NewTable(params GridLength[] columns)
    {
        var table = new Table { CellSpacing = 0, Margin = new Thickness(0) };
        foreach (var width in columns)
        {
            table.Columns.Add(new TableColumn { Width = width });
        }

        table.RowGroups.Add(new TableRowGroup());
        return table;
    }

    public static TableCell HeaderCell(string text, TextAlignment alignment = TextAlignment.Left) =>
        new(new Paragraph(new Run(text)) { Margin = new Thickness(6, 7, 6, 7) })
        {
            TextAlignment = alignment,
            BorderBrush = Rule,
            BorderThickness = new Thickness(0, 1, 0, 1),
        };

    public static TableCell BodyCell(string text, TextAlignment alignment = TextAlignment.Left, Brush? foreground = null)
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

    public static Paragraph SectionLabel(string text) =>
        new(new Run(text)) { Foreground = Muted, FontSize = 11, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) };

    public static Paragraph HorizontalRule(double bottomMargin) =>
        new() { BorderBrush = Rule, BorderThickness = new Thickness(0, 0, 0, 1), Margin = new Thickness(0, 10, 0, bottomMargin), FontSize = 1 };

    public static void AddLine(Paragraph paragraph, string? text, bool bold = false, bool muted = false)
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

    public static void AddLabelled(Paragraph paragraph, string label, string value)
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
