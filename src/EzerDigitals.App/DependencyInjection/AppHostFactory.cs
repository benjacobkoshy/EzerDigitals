using EzerDigitals.Core.Configuration;
using EzerDigitals.Core.Services;
using EzerDigitals.Infrastructure;
using EzerDigitals.Infrastructure.Logging;
using EzerDigitals.Presentation.Navigation;
using EzerDigitals.Presentation.Printing;
using EzerDigitals.Presentation.Services;
using EzerDigitals.Presentation.ViewModels;
using EzerDigitals.Presentation.ViewModels.Billing;
using EzerDigitals.Presentation.ViewModels.Customers;
using EzerDigitals.Presentation.ViewModels.Dashboard;
using EzerDigitals.Presentation.ViewModels.Jobs;
using EzerDigitals.Presentation.ViewModels.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;

namespace EzerDigitals.App.DependencyInjection;

/// <summary>
/// The composition root. It builds the generic host (configuration, Serilog logging and dependency
/// injection) and registers every application service. This is the only place where the concrete
/// implementations of each layer are wired together.
/// </summary>
internal static class AppHostFactory
{
    public static IHost Create(string[] args, ApplicationPaths paths)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            Args = args,
            ContentRootPath = AppContext.BaseDirectory,
            ApplicationName = "EzerDigitals",
        });

        ConfigureLogging(builder, paths);

        builder.Services.AddSingleton(paths);
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddInfrastructure(paths);
        AddApplicationServices(builder.Services);
        AddPresentation(builder.Services);

        builder.Services.AddSingleton<GlobalExceptionHandler>();
        builder.Services.AddSingleton<MainWindow>();

        // Fail at startup, not on first use, when a registration is missing or has the wrong lifetime.
        builder.ConfigureContainer(
            new DefaultServiceProviderFactory(new ServiceProviderOptions
            {
                ValidateOnBuild = true,
                ValidateScopes = true,
            }));

        return builder.Build();
    }

    private static void ConfigureLogging(HostApplicationBuilder builder, ApplicationPaths paths)
    {
        var logger = SerilogConfiguration.CreateLogger(builder.Configuration, paths.LogDirectory);

        builder.Logging.ClearProviders();
        builder.Services.AddSerilog(logger, dispose: true);
    }

    /// <summary>
    /// Core application services. They are stateless (each operation opens its own unit of work), so a
    /// single instance is shared.
    /// </summary>
    private static void AddApplicationServices(IServiceCollection services)
    {
        services.AddSingleton<TechnicianJobService>();
        services.AddSingleton<CustomerService>();
        services.AddSingleton<BillingService>();
        services.AddSingleton<PaymentService>();
        services.AddSingleton<DashboardService>();
        services.AddSingleton<ShopSettingsService>();
    }

    private static void AddPresentation(IServiceCollection services)
    {
        services.AddSingleton<IDialogService, MessageBoxDialogService>();
        services.AddSingleton<IWindowService, WindowService>();
        services.AddSingleton<IPrintService, PrintService>();
        services.AddSingleton<IFileDialogService, FileDialogService>();
        services.AddSingleton<ExportRunner>();
        services.AddSingleton<IViewModelFactory, ServiceProviderViewModelFactory>();
        services.AddSingleton<INavigationService, NavigationService>();

        services.AddSingleton<MainWindowViewModel>();

        // Page and dialog view models: a fresh instance each time. See ViewModelBase for the lifetime rules.
        services.AddTransient<DashboardViewModel>();
        services.AddTransient<TechnicianJobListViewModel>();
        services.AddTransient<BillingViewModel>();
        services.AddTransient<CustomerViewModel>();
        services.AddTransient<SettingsViewModel>();
        services.AddTransient<TechnicianJobEditViewModel>();
        services.AddTransient<JobCardPreviewViewModel>();
        services.AddTransient<JobBillingViewModel>();
        services.AddTransient<InvoicePreviewViewModel>();
        services.AddTransient<CustomerEditViewModel>();
    }
}
