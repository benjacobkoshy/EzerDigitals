using System.Windows;
using System.Windows.Documents;
using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Enums;
using EzerDigitals.Core.Validation;
using static EzerDigitals.Presentation.Printing.DocumentLayout;

namespace EzerDigitals.Presentation.Printing;

/// <summary>Lays out a technician job as an A4 job card to hand to the customer.</summary>
public static class JobCardFlowDocumentBuilder
{
    public static FlowDocument Build(JobDetails job, ShopProfile shop)
    {
        ArgumentNullException.ThrowIfNull(job);
        ArgumentNullException.ThrowIfNull(shop);

        var document = NewA4Document();
        document.Blocks.Add(BuildHeader(job, shop));
        document.Blocks.Add(HorizontalRule(12));
        document.Blocks.Add(BuildCustomerAndDevice(job));
        AddTextSection(document, "PROBLEM REPORTED", job.ProblemReported);
        AddTextSection(document, "SERVICE NOTES", job.ServiceNotes);
        if (job.Parts.Count > 0)
        {
            document.Blocks.Add(SectionLabel("PARTS"));
            document.Blocks.Add(BuildParts(job));
        }

        document.Blocks.Add(BuildFooter(shop));
        return document;
    }

    private static Table BuildHeader(JobDetails job, ShopProfile shop)
    {
        var right = new TableCell { TextAlignment = TextAlignment.Right };
        right.Blocks.Add(new Paragraph(new Run("JOB CARD"))
        {
            Foreground = Accent,
            FontSize = 18,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 4, 0, 6),
        });

        var meta = new Paragraph { Margin = new Thickness(0), LineHeight = 19 };
        AddLabelled(meta, "Job No: ", job.JobNumber);
        AddLabelled(meta, "Date: ", Formatting.DateTime(job.JobDate));
        AddLabelled(meta, "Status: ", job.Status.ToDisplayName());
        right.Blocks.Add(meta);

        var table = NewTable(Star(1.4), Star(1));
        table.RowGroups[0].Rows.Add(new TableRow { Cells = { ShopCell(shop), right } });
        return table;
    }

    private static Table BuildCustomerAndDevice(JobDetails job)
    {
        var customerCell = new TableCell { Padding = new Thickness(0, 0, 16, 0) };
        customerCell.Blocks.Add(SectionLabel("CUSTOMER"));
        var customer = new Paragraph { Margin = new Thickness(0), LineHeight = 18 };
        customer.Inlines.Add(new Run(job.CustomerName) { FontWeight = FontWeights.SemiBold, FontSize = 14 });
        AddLine(customer, "Mobile: " + MobileNumber.Format(job.MobileNumber));
        AddLine(customer, job.Address);
        AddLine(customer, "Customer ID: " + job.CustomerCode, muted: true);
        customerCell.Blocks.Add(customer);

        var deviceCell = new TableCell();
        var device = new Paragraph { Margin = new Thickness(0), LineHeight = 18 };
        AddOptional(device, "Category: ", job.DeviceCategory);
        AddOptional(device, "Brand: ", job.Brand);
        AddOptional(device, "Model: ", job.Model);
        AddOptional(device, "Serial No / IMEI: ", job.SerialNumber);
        if (device.Inlines.Count > 0)
        {
            deviceCell.Blocks.Add(SectionLabel("DEVICE"));
            deviceCell.Blocks.Add(device);
        }

        var table = NewTable(Star(1.4), Star(1));
        table.Margin = new Thickness(0, 4, 0, 16);
        table.RowGroups[0].Rows.Add(new TableRow { Cells = { customerCell, deviceCell } });
        return table;
    }

    private static Table BuildParts(JobDetails job)
    {
        var table = NewTable(Star(0.45), Star(4), Star(1.3), Star(0.65), Star(1.4), Star(1.5));

        var header = new TableRow { Background = HeaderFill, FontWeight = FontWeights.SemiBold };
        header.Cells.Add(HeaderCell("#"));
        header.Cells.Add(HeaderCell("Part"));
        header.Cells.Add(HeaderCell("Part ID"));
        header.Cells.Add(HeaderCell("Qty", TextAlignment.Right));
        header.Cells.Add(HeaderCell("Unit Price", TextAlignment.Right));
        header.Cells.Add(HeaderCell("Total", TextAlignment.Right));
        table.RowGroups[0].Rows.Add(header);

        for (var i = 0; i < job.Parts.Count; i++)
        {
            var part = job.Parts[i];
            var name = string.IsNullOrWhiteSpace(part.Description) ? part.PartName : $"{part.PartName} – {part.Description}";
            var row = new TableRow();
            row.Cells.Add(BodyCell((i + 1).ToString(Formatting.India)));
            row.Cells.Add(BodyCell(name));
            row.Cells.Add(BodyCell(part.PartCode ?? string.Empty, foreground: Muted));
            row.Cells.Add(BodyCell(part.Quantity.ToString(Formatting.India), TextAlignment.Right));
            row.Cells.Add(BodyCell(Formatting.Money(part.UnitPrice), TextAlignment.Right));
            row.Cells.Add(BodyCell(Formatting.Money(part.LineTotal), TextAlignment.Right));
            table.RowGroups[0].Rows.Add(row);
        }

        var total = new TableRow { FontWeight = FontWeights.SemiBold };
        var label = BodyCell("Parts Total", TextAlignment.Right);
        label.ColumnSpan = 5;
        total.Cells.Add(label);
        total.Cells.Add(BodyCell(Formatting.Money(job.PartsTotal), TextAlignment.Right));
        table.RowGroups[0].Rows.Add(total);
        return table;
    }

    private static Table BuildFooter(ShopProfile shop)
    {
        var left = new TableCell();
        left.Blocks.Add(new Paragraph(new Run("Customer Signature")) { Foreground = Muted, Margin = new Thickness(0, 60, 0, 0) });

        var right = new TableCell { TextAlignment = TextAlignment.Right };
        right.Blocks.Add(new Paragraph(new Run("For " + shop.ShopName)) { FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 44) });
        right.Blocks.Add(new Paragraph(new Run("Authorised Signatory")) { Foreground = Muted, Margin = new Thickness(0) });

        var note = new TableCell { ColumnSpan = 2 };
        note.Blocks.Add(new Paragraph(new Run("This is a job card, not a bill.")) { Foreground = Muted, FontSize = 11, Margin = new Thickness(0, 16, 0, 0) });

        var table = NewTable(Star(1), Star(1));
        table.Margin = new Thickness(0, 36, 0, 0);
        table.RowGroups[0].Rows.Add(new TableRow { Cells = { left, right } });
        table.RowGroups[0].Rows.Add(new TableRow { Cells = { note } });
        return table;
    }

    /// <summary>Adds a heading and free text, keeping the line breaks the user typed. Blank text is left out.</summary>
    private static void AddTextSection(FlowDocument document, string heading, string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        var label = SectionLabel(heading);
        label.KeepWithNext = true;
        document.Blocks.Add(label);

        var body = new Paragraph { Margin = new Thickness(0, 0, 0, 16), LineHeight = 18 };
        foreach (var line in text.ReplaceLineEndings("\n").Split('\n'))
        {
            if (body.Inlines.Count > 0)
            {
                body.Inlines.Add(new LineBreak());
            }

            body.Inlines.Add(new Run(line));
        }

        document.Blocks.Add(body);
    }

    private static void AddOptional(Paragraph paragraph, string label, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            AddLabelled(paragraph, label, value);
        }
    }
}
