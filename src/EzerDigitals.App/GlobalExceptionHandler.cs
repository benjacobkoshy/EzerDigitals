using System.Windows;
using System.Windows.Threading;
using EzerDigitals.Core.Exceptions;
using EzerDigitals.Presentation.Services;
using Microsoft.Extensions.Logging;

namespace EzerDigitals.App;

/// <summary>
/// The last line of defence for exceptions that nothing else handled. Every such exception is logged
/// in full. The user sees either the business-rule message or a generic, non-technical message, never
/// a raw exception.
/// </summary>
internal sealed partial class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IDialogService dialogService)
{
    private const string UnexpectedErrorMessage =
        "Something went wrong while completing that action. Your saved data is safe.\n\n" +
        "Please try again. If the problem continues, contact support. The details have been recorded in the application log.";

    public void Register(Application application)
    {
        ArgumentNullException.ThrowIfNull(application);

        application.DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnAppDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
    }

    public void Unregister(Application application)
    {
        ArgumentNullException.ThrowIfNull(application);

        application.DispatcherUnhandledException -= OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException -= OnAppDomainUnhandledException;
        TaskScheduler.UnobservedTaskException -= OnUnobservedTaskException;
    }

    /// <summary>Exceptions thrown on the UI thread. These are recoverable: the app keeps running.</summary>
    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;

        switch (e.Exception)
        {
            case OperationCanceledException:
                LogCancelled();
                break;

            case BusinessRuleException businessRule:
                LogBusinessRule(businessRule.Message);
                dialogService.ShowWarning(businessRule.Message);
                break;

            default:
                LogUnhandledUiException(e.Exception);
                dialogService.ShowError(UnexpectedErrorMessage);
                break;
        }
    }

    /// <summary>Exceptions on background threads. The runtime terminates the process after this event.</summary>
    private void OnAppDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception exception)
        {
            LogFatal(exception, e.IsTerminating);
        }

        if (e.IsTerminating)
        {
            dialogService.ShowError(
                "Ezer Digitals has encountered a serious problem and needs to close. Your saved data is safe. " +
                "The details have been recorded in the application log.");
        }
    }

    /// <summary>Faulted tasks that nobody awaited. Logged so that they are not lost silently.</summary>
    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        LogUnobservedTask(e.Exception);
        e.SetObserved();
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "An operation was cancelled")]
    private partial void LogCancelled();

    [LoggerMessage(Level = LogLevel.Warning, Message = "Business rule violation reached the global handler: {Reason}")]
    private partial void LogBusinessRule(string reason);

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception on the UI thread")]
    private partial void LogUnhandledUiException(Exception exception);

    [LoggerMessage(Level = LogLevel.Critical, Message = "Unhandled exception on a background thread (terminating: {IsTerminating})")]
    private partial void LogFatal(Exception exception, bool isTerminating);

    [LoggerMessage(Level = LogLevel.Error, Message = "Unobserved task exception")]
    private partial void LogUnobservedTask(Exception exception);
}
