using System.Reflection;

namespace Killright.Integration;

public static class ClientIdentity
{
    public const string ProjectUrl = "https://github.com/menaceofmorons/Killright";

    public static string UserAgent { get; } = Build(typeof(ClientIdentity).Assembly);

    public static string Build(Assembly assembly) => $"KillRight/{ReadVersion(assembly)} (+{ProjectUrl})";

    public static string ReadVersion(Assembly assembly)
    {
        var informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

        if (!string.IsNullOrWhiteSpace(informational))
            return informational.Split('+')[0];

        return assembly.GetName().Version?.ToString(3) ?? "0.0.0";
    }
}
