using System.IO;
using Killright.UI.Diagnostics;
using Xunit;

namespace Killright.UI.Tests.Diagnostics;

public sealed class DeveloperFlagTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("killright-developer-flag-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void IsPresent_FileAbsent_IsFalse()
    {
        Assert.False(new DeveloperFlag(_folder).IsPresent);
    }

    [Fact]
    public void IsPresent_EmptyFileInTheFolder_IsTrue()
    {
        File.WriteAllText(Path.Combine(_folder, "developer.flag"), string.Empty);

        Assert.True(new DeveloperFlag(_folder).IsPresent);
    }

    [Fact]
    public void IsPresent_ReadRepeatedly_ChecksTheFileOnce()
    {
        var checkedPaths = new List<string>();
        var flag = new DeveloperFlag(_folder, path =>
        {
            checkedPaths.Add(path);
            return true;
        });

        _ = flag.IsPresent;
        _ = flag.IsPresent;

        Assert.Equal(Path.Combine(_folder, "developer.flag"), Assert.Single(checkedPaths));
    }

    [Fact]
    public void IsPresent_FileAddedAfterStartup_StaysFalse()
    {
        var flag = new DeveloperFlag(_folder);

        File.WriteAllText(Path.Combine(_folder, "developer.flag"), string.Empty);

        Assert.False(flag.IsPresent);
    }
}
