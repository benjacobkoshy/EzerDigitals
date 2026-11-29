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
}

public sealed class PrintService : IPrintService
{
    public bool PrintInvoice(InvoiceDocument invoice)
    {
        ArgumentNullException.ThrowIfNull(invoice);

        var dialog = new PrintDialog { UserPageRangeEnabled = false };
        if (dialog.ShowDialog() != true)
        {
            return false;
        }

        var document = InvoiceFlowDocumentBuilder.Build(invoice);

        // Fit the A4 layout to the selected printer's printable area.
        document.PageWidth = dialog.PrintableAreaWidth;
        document.PageHeight = dialog.PrintableAreaHeight;
        document.PagePadding = new Thickness(40);
        document.ColumnWidth = double.PositiveInfinity;

        var title = invoice.InvoiceNumber is null ? "Draft invoice" : "Invoice " + invoice.InvoiceNumber;
        dialog.PrintDocument(((IDocumentPaginatorSource)document).DocumentPaginator, title);
        return true;
    }
}
