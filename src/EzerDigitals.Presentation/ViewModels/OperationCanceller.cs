using System.Diagnostics.CodeAnalysis;

namespace EzerDigitals.Presentation.ViewModels;

/// <summary>
/// Tracks the latest run of a repeatable operation, such as reloading a list. Starting a new run cancels
/// the previous one, so results from a stale search never overwrite newer ones.
/// </summary>
[SuppressMessage("Design", "CA1001", Justification = "The token source is disposed whenever it is replaced or cancelled.")]
public sealed class OperationCanceller
{
    private CancellationTokenSource? _current;

    /// <summary>Cancels any previous run and returns the token for a new one.</summary>
    public CancellationToken Restart()
    {
        Cancel();
        _current = new CancellationTokenSource();
        return _current.Token;
    }

    /// <summary>True when the token belongs to the most recent run.</summary>
    public bool IsCurrent(CancellationToken token) => _current is not null && _current.Token == token;

    public void Cancel()
    {
        if (_current is null)
        {
            return;
        }

        _current.Cancel();
        _current.Dispose();
        _current = null;
    }
}

/// <summary>Runs an action once input has been quiet for a short delay, e.g. search-as-you-type.</summary>
public sealed class Debouncer(TimeSpan delay)
{
    private readonly OperationCanceller _canceller = new();

    public void Run(Func<CancellationToken, Task> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        _ = RunAsync(action, _canceller.Restart());
    }

    public void Cancel() => _canceller.Cancel();

    private async Task RunAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(delay, cancellationToken);
            await action(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Superseded by newer input.
        }
    }
}
