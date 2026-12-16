using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Killright.UI.ViewModels;

public static class PropertyChangeNotifier
{
    public static bool SetField<T>(
        object sender,
        PropertyChangedEventHandler? handler,
        ref T field,
        T value,
        [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;

        field = value;
        handler?.Invoke(sender, new PropertyChangedEventArgs(propertyName));
        return true;
    }
}
