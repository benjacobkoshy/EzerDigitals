using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using EzerDigitals.Core.DTOs;

namespace EzerDigitals.Presentation.Printing;

/// <summary>Sends documents to a printer chosen by the user.</summary>
public interface IPrintService
{
    /// <summary>Shows the Windows print dialog and prints the invoice. Returns false if the user cancelled.</summary>
    bool PrintInvoice(InvoiceDocument invoice);

    /// <summary>Shows the Windows print dialog and prints the job card. Returns false if the user cancelled.</summary>
    bool PrintJobCard(JobDetails job, ShopProfile shop);
}

public sealed class PrintService : IPrintService
{
    public bool PrintInvoice(InvoiceDocument invoice)
    {
        ArgumentNullException.ThrowIfNull(invoice);

        var title = invoice.InvoiceNumber is null ? "Draft invoice" : "Invoice " + invoice.InvoiceNumber;
        return Print(() => InvoiceFlowDocumentBuilder.Build(invoice), title);
    }

    public bool PrintJobCard(JobDetails job, ShopProfile shop)
    {
        ArgumentNullException.ThrowIfNull(job);
        ArgumentNullException.ThrowIfNull(shop);

        return Print(() => JobCardFlowDocumentBuilder.Build(job, shop), "Job card " + job.JobNumber);
    }

    private static bool Print(Func<FlowDocument> buildDocument, string title)
    {
        var dialog = new PrintDialog { UserPageRangeEnabled = false };
        if (dialog.ShowDialog() != true)
        {
            return false;
        }

        var document = buildDocument();

        // Fit the A4 layout to the selected printer's printable area.
        document.PageWidth = dialog.PrintableAreaWidth;
        document.PageHeight = dialog.PrintableAreaHeight;
        document.PagePadding = new Thickness(40);
        document.ColumnWidth = double.PositiveInfinity;

        dialog.PrintDocument(((IDocumentPaginatorSource)document).DocumentPaginator, title);
        return true;
    }
}
