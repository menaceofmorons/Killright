using System.Diagnostics;
using System.Runtime.CompilerServices;
using Killright.Shared.Diagnostics;
using Xunit;

namespace Killright.UI.Tests;

internal static class IsolatedProfile
{
    private const string RootVariable = "KILLRIGHT_TEST_PROFILE_ROOT";
    private const string Marker = "ran";
    private static readonly TimeSpan ProcessLimit = TimeSpan.FromMinutes(3);

    public static void Run<TTest>(Action test, [CallerMemberName] string method = "")
    {
        if (Environment.GetEnvironmentVariable(RootVariable) is { } childRoot)
        {
            Assert.StartsWith(childRoot, ScanTimingLogPaths.GetDefaultLogPath(), StringComparison.OrdinalIgnoreCase);
            test();
            File.WriteAllText(Path.Combine(childRoot, Marker), method);
            return;
        }

        var root = Path.Combine(Path.GetTempPath(), $"killright-profile-{Guid.NewGuid():N}");
        var profile = Path.Combine(root, "profile");
        Directory.CreateDirectory(Path.Combine(profile, "AppData", "Local"));

        try
        {
            var output = RunInChildProcess(root, profile, $"{typeof(TTest).FullName}.{method}");

            Assert.True(File.Exists(Path.Combine(root, Marker)), output);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static string RunInChildProcess(string root, string profile, string test)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        foreach (var argument in new[] { "test", typeof(IsolatedProfile).Assembly.Location, "--filter", $"FullyQualifiedName={test}" })
            start.ArgumentList.Add(argument);

        start.Environment[RootVariable] = root;
        start.Environment["USERPROFILE"] = profile;
        start.Environment["DOTNET_NOLOGO"] = "1";
        start.Environment["DOTNET_SKIP_FIRST_TIME_EXPERIENCE"] = "1";
        start.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";

        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();

        if (!process.WaitForExit(ProcessLimit))
        {
            process.Kill(entireProcessTree: true);
            Assert.Fail($"{test} did not finish in its own process");
        }

        var text = output.GetAwaiter().GetResult() + errors.GetAwaiter().GetResult();
        Assert.True(process.ExitCode == 0, text);

        return text;
    }
}
