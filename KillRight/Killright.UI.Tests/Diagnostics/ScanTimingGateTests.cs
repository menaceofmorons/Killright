using System.IO;
using Killright.Shared.Diagnostics;
using Killright.UI.Diagnostics;
using Xunit;

namespace Killright.UI.Tests.Diagnostics;

public sealed class ScanTimingGateTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("killright-timing-gate-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    [InlineData(true, true, true)]
    public void Record_WritesATimingFileOnlyWithTheFileAndTheSetting(bool present, bool setting, bool expected)
    {
        var logPath = Path.Combine(_folder, "timings.csv");
        var gate = new ScanTimingGate(new DeveloperFlag(_folder, _ => present), setting, logPath);

        gate.Record(timings => timings.Record(ScanTimings.ScanLevel, "purge_pass", 1));

        Assert.Equal(expected, File.Exists(logPath));
        Assert.Equal(expected, gate.Start() is not null);
        Assert.Equal(expected, gate.IsOn);
    }
}
