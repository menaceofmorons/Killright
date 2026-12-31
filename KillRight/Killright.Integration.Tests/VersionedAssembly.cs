using System.Reflection;
using System.Reflection.Emit;

namespace Killright.Integration.Tests;

public static class VersionedAssembly
{
    public static Assembly Create(string informationalVersion)
    {
        var name = new AssemblyName($"Versioned{Guid.NewGuid():N}") { Version = new Version(1, 0, 0, 0) };
        var constructor = typeof(AssemblyInformationalVersionAttribute).GetConstructor([typeof(string)])!;
        var attribute = new CustomAttributeBuilder(constructor, [informationalVersion]);

        return AssemblyBuilder.DefineDynamicAssembly(name, AssemblyBuilderAccess.RunAndCollect, [attribute]);
    }
}
