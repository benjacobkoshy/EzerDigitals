using System.Globalization;
using System.Windows;
using System.Windows.Markup;
using EzerDigitals.App.DependencyInjection;
using EzerDigitals.Core.Configuration;
using EzerDigitals.Infrastructure.Persistence;
using EzerDigitals.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EzerDigitals.App;

/// <summary>
/// Application entry point. Startup order:
/// single-instance check → data folders → host (config, logging, DI) → global exception handling
/// → database creation/migration → main window.
/// </summary>
public partial class App
{
    private const string SingleInstanceMutexName = @"Local\EzerDigitals.SingleInstance";
    private const string DataDirectoryVariable = "EZERDIGITALS_DATA_DIR";
    private static readonly TimeSpan HostShutdownTimeout = TimeSpan.FromSeconds(5);

    private Mutex? _singleInstanceMutex;
    private IHost? _host;
    private ILogger<App>? _logger;
    private GlobalExceptionHandler? _exceptionHandler;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ConfigureIndianFormatting();

        // Two instances writing to the same SQLite file would be confusing for staff and risk lock contention.
        if (!TryAcquireSingleInstance())
        {
            MessageBox.Show(
                "Ezer Digitals is already running. Switch to the open window using the taskbar.",
                "Ezer Digitals",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            Shutdown(0);
            return;
        }

        // EZERDIGITALS_DATA_DIR points the app at a separate data folder, e.g. for training or testing,
        // so the shop's real database is never touched.
        var dataDirectoryOverride = Environment.GetEnvironmentVariable(DataDirectoryVariable);
        var paths = string.IsNullOrWhiteSpace(dataDirectoryOverride)
            ? ApplicationPaths.CreateDefault()
            : new ApplicationPaths(dataDirectoryOverride);

        try
        {
            paths.EnsureDirectoriesExist();

            _host = AppHostFactory.Create(e.Args, paths);
            await _host.StartAsync();

            var services = _host.Services;
            _logger = services.GetRequiredService<ILogger<App>>();
            var version = typeof(App).Assembly.GetName().Version?.ToString(3) ?? "unknown";
            var operatingSystem = Environment.OSVersion.VersionString;
            LogStarting(_logger, version, operatingSystem);

            _exceptionHandler = services.GetRequiredService<GlobalExceptionHandler>();
            _exceptionHandler.Register(this);

            await services.GetRequiredService<DatabaseInitializer>().InitializeAsync();

            var mainWindow = services.GetRequiredService<MainWindow>();
            MainWindow = mainWindow;
            ShutdownMode = ShutdownMode.OnMainWindowClose;
            mainWindow.Show();

            services.GetRequiredService<MainWindowViewModel>().Initialize();
            LogStarted(_logger);
        }
        catch (Exception ex)
        {
            if (_logger is not null)
            {
                LogStartupFailed(_logger, ex);
            }

            MessageBox.Show(
                "Ezer Digitals could not start because the application data could not be prepared.\n\n" +
                $"Make sure this folder exists and is not read-only:\n{paths.RootDirectory}\n\n" +
                "If the problem continues, contact support. The details have been recorded in the application log.",
                "Ezer Digitals",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        if (_logger is not null)
        {
            LogStopping(_logger, e.ApplicationExitCode);
        }

        _exceptionHandler?.Unregister(this);

        if (_host is not null)
        {
            // The host's shutdown code uses ConfigureAwait(false). Task.Run keeps the UI thread's
            // synchronization context out of it, so blocking here cannot deadlock.
            Task.Run(() => _host.StopAsync(HostShutdownTimeout)).GetAwaiter().GetResult();

            // Disposing the host flushes and closes the Serilog file sink.
            _host.Dispose();
        }

        if (_singleInstanceMutex is not null)
        {
            _singleInstanceMutex.ReleaseMutex();
            _singleInstanceMutex.Dispose();
        }

        base.OnExit(e);
    }

    /// <summary>
    /// Formats money as Indian Rupees (₹1,23,456.00) and dates day-first everywhere. WPF bindings use the
    /// element language rather than the thread culture, so both are set.
    /// </summary>
    private static void ConfigureIndianFormatting()
    {
        var india = CultureInfo.GetCultureInfo("en-IN");
        CultureInfo.DefaultThreadCurrentCulture = india;
        CultureInfo.DefaultThreadCurrentUICulture = india;
        Thread.CurrentThread.CurrentCulture = india;
        Thread.CurrentThread.CurrentUICulture = india;

        var language = XmlLanguage.GetLanguage(india.IetfLanguageTag);
        // FrameworkContentElement shares this property, so one override covers documents too.
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement), new FrameworkPropertyMetadata(language));

        // Lets users type "12." or "0.5" into amount fields without the text being reformatted mid-typing.
        FrameworkCompatibilityPreferences.KeepTextBoxDisplaySynchronizedWithTextProperty = false;
    }

    private bool TryAcquireSingleInstance()
    {
        var mutex = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out var createdNew);
        if (!createdNew)
        {
            mutex.Dispose();
            return false;
        }

        _singleInstanceMutex = mutex;
        return true;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Ezer Digitals {Version} starting on {OperatingSystem}")]
    private static partial void LogStarting(ILogger logger, string version, string operatingSystem);

    [LoggerMessage(Level = LogLevel.Information, Message = "Startup complete")]
    private static partial void LogStarted(ILogger logger);

    [LoggerMessage(Level = LogLevel.Critical, Message = "Application failed to start")]
    private static partial void LogStartupFailed(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Information, Message = "Ezer Digitals shutting down (exit code {ExitCode})")]
    private static partial void LogStopping(ILogger logger, int exitCode);
}
