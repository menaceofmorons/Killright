using System.IO;
using System.Windows.Input;
using Killright.UI.UiState;

namespace Killright.UI.Diagnostics;

public sealed class DeveloperFlag
{
    public const string FileName = "developer.flag";

    public DeveloperFlag(string exeFolder, Func<string, bool>? fileExists = null)
    {
        ArgumentNullException.ThrowIfNull(exeFolder);
        IsPresent = (fileExists ?? File.Exists)(Path.Combine(exeFolder, FileName));
    }

    public bool IsPresent { get; }

    public bool IsRevealed(UiStateModel state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return IsPresent && state.DeveloperTabRevealed;
    }

    public bool IsRevealShortcut(ModifierKeys modifiers, Key key) =>
        IsPresent && modifiers == (ModifierKeys.Control | ModifierKeys.Shift) && key == Key.D;

    public T? CreateIfPresent<T>(Func<T> create) where T : class
    {
        ArgumentNullException.ThrowIfNull(create);
        return IsPresent ? create() : null;
    }
}
