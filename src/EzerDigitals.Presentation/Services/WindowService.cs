using System.Windows;
using EzerDigitals.Core.DTOs;
using EzerDigitals.Presentation.Navigation;
using EzerDigitals.Presentation.ViewModels.Billing;
using EzerDigitals.Presentation.ViewModels.Customers;
using EzerDigitals.Presentation.ViewModels.Jobs;
using EzerDigitals.Presentation.Views.Billing;
using EzerDigitals.Presentation.Views.Customers;
using EzerDigitals.Presentation.Views.Jobs;

namespace EzerDigitals.Presentation.Services;

/// <summary>Creates secondary windows, wires them to their view models and shows them modally.</summary>
public sealed class WindowService(IViewModelFactory viewModelFactory) : IWindowService
{
    public bool ShowJobEditor(int? jobId)
    {
        var viewModel = viewModelFactory.Create<TechnicianJobEditViewModel>();
        var window = new TechnicianJobEditWindow { DataContext = viewModel };

        // Loading runs while the modal window is open; the view model shows its own loading/error state.
        _ = viewModel.LoadAsync(jobId);
        ShowModal(window);
        return viewModel.HasSavedChanges;
    }

    public bool ShowJobBilling(int jobId)
    {
        var viewModel = viewModelFactory.Create<JobBillingViewModel>();
        var window = new JobBillingWindow { DataContext = viewModel };

        _ = viewModel.LoadAsync(jobId);
        ShowModal(window);
        return viewModel.HasSavedChanges;
    }

    public bool ShowCustomerEditor(int? customerId)
    {
        var viewModel = viewModelFactory.Create<CustomerEditViewModel>();
        var window = new CustomerEditWindow { DataContext = viewModel };

        _ = viewModel.LoadAsync(customerId);
        ShowModal(window);
        return viewModel.HasSavedChanges;
    }

    public void ShowInvoicePreview(InvoiceDocument invoice)
    {
        ArgumentNullException.ThrowIfNull(invoice);

        var viewModel = viewModelFactory.Create<InvoicePreviewViewModel>();
        viewModel.Document = invoice;
        ShowModal(new InvoicePreviewWindow { DataContext = viewModel });
    }

    public void ShowJobCardPreview(JobDetails job, ShopProfile shop)
    {
        ArgumentNullException.ThrowIfNull(job);
        ArgumentNullException.ThrowIfNull(shop);

        var viewModel = viewModelFactory.Create<JobCardPreviewViewModel>();
        viewModel.Load(job, shop);
        ShowModal(new JobCardPreviewWindow { DataContext = viewModel });
    }

    private static void ShowModal(Window window)
    {
        var application = Application.Current;
        var owner = application?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive) ?? application?.MainWindow;
        if (owner is not null && !ReferenceEquals(owner, window))
        {
            window.Owner = owner;
        }

        window.ShowDialog();
    }
}
