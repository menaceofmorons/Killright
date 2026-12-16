using System.Diagnostics;
using Killright.Storage.Diagnostics;

namespace Killright.UI.Interop;

public static class BrowserLauncher
{
    public static bool Open(string address, string description)
    {
        ArgumentNullException.ThrowIfNull(address);

        try
        {
            Process.Start(new ProcessStartInfo(address) { UseShellExecute = true });
            return true;
        }
        catch (Exception ex)
        {
            EngineFailureLog.Record($"Opening {description} failed. {ex.Message}");
            return false;
        }
    }
}
