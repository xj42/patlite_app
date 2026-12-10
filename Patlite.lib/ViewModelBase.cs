using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Patlite.lib;

public abstract class ViewModelBase : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected bool Set<T>(ref T field, T value, bool notifyUnchanged = false, [CallerMemberName] string? name = null)
    {
        var changed = !EqualityComparer<T>.Default.Equals(field, value);
        if (changed)
        {
            field = value;
        }

        if (changed || notifyUnchanged)
        {
            OnPropertyChanged(name);
        }
        return changed;
    }

    protected void OnPropertyChanged(string? name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
