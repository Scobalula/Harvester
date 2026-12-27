using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Harvester.Desktop.ViewModels;

/// <summary>
/// Tells views when a property changes.
/// </summary>
public abstract class ObservableObject : INotifyPropertyChanged
{
    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged;

    private protected void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (!EqualityComparer<T>.Default.Equals(field, value))
        {
            field = value;
            Notify(name);
        }
    }

    private protected void Notify(string? name)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
