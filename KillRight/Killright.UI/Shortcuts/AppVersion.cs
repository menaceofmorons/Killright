using System.Reflection;
using Killright.Integration;

namespace Killright.UI.Shortcuts;

public static class AppVersion
{
    public static string Read(Assembly assembly) => ClientIdentity.ReadVersion(assembly);
}
