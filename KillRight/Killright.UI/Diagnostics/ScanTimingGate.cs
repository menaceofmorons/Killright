using Killright.Shared.Diagnostics;

namespace Killright.UI.Diagnostics;

public sealed class ScanTimingGate(DeveloperFlag developerFlag, bool enabledSetting, string? logPath = null)
{
    public bool IsOn => developerFlag.IsPresent && enabledSetting;

    public ScanTimings? Start() => IsOn ? new ScanTimings() : null;

    public void Record(Action<ScanTimings> record)
    {
        ArgumentNullException.ThrowIfNull(record);

        if (Start() is not { } timings)
            return;

        record(timings);
        timings.Flush(logPath);
    }
}
