using System.Collections;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace EzerDigitals.Presentation.ViewModels;

/// <summary>
/// An <see cref="ObservableObject"/> that exposes validation errors to WPF bindings through
/// <see cref="INotifyDataErrorInfo"/>. The errors themselves come from the Core validators, so the rules
/// exist in one place.
/// </summary>
public abstract class ValidatableObservableObject : ObservableObject, INotifyDataErrorInfo
{
    private Dictionary<string, List<string>> _errors = new(StringComparer.Ordinal);

    public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

    public bool HasErrors => _errors.Count > 0;

    public IEnumerable GetErrors(string? propertyName) =>
        propertyName is not null && _errors.TryGetValue(propertyName, out var messages) ? messages : Array.Empty<string>();

    /// <summary>The first error for a property, for showing under a field.</summary>
    public string? FirstError(string propertyName) =>
        _errors.TryGetValue(propertyName, out var messages) ? messages[0] : null;

    /// <summary>Replaces all current errors and notifies bindings of every property whose errors changed.</summary>
    protected void ReplaceErrors(IEnumerable<(string PropertyName, string Message)> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);

        var updated = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var (propertyName, message) in errors)
        {
            if (!updated.TryGetValue(propertyName, out var list))
            {
                updated[propertyName] = list = [];
            }

            if (!list.Contains(message, StringComparer.Ordinal))
            {
                list.Add(message);
            }
        }

        var changed = _errors.Keys.Union(updated.Keys)
            .Where(key => !_errors.TryGetValue(key, out var before)
                || !updated.TryGetValue(key, out var after)
                || !before.SequenceEqual(after, StringComparer.Ordinal))
            .ToList();

        var hadErrors = HasErrors;
        _errors = updated;

        foreach (var propertyName in changed)
        {
            ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(propertyName));
        }

        if (hadErrors != HasErrors)
        {
            OnPropertyChanged(nameof(HasErrors));
        }
    }

    protected void ClearErrors() => ReplaceErrors([]);
}
