using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using Killright.Core.Engine;
using Killright.Integration.zKill;
using Killright.Shared.Time;
using Killright.Storage.Database;
using Xunit;

namespace Killright.UI.Tests.Architecture;

public sealed class ArchitectureTests
{
    private const string EngineExportPrefix = "killright_";

    [Theory]
    [InlineData(typeof(App))]
    [InlineData(typeof(zKillClient))]
    [InlineData(typeof(KillRightDatabase))]
    [InlineData(typeof(ApplicationClock))]
    public void AssemblyOutsideCore_HasNoNativeLibraryCalls(Type assemblyMarker)
    {
        Assert.Empty(FindNativeEngineCalls(assemblyMarker.Assembly));
    }

    [Fact]
    public void CoreAssembly_HoldsTheNativeLibraryCalls()
    {
        var calls = FindNativeEngineCalls(typeof(KillrightEngineRuntime).Assembly);

        Assert.Contains("NativeLibrary", calls);
        Assert.Contains("GetDelegateForFunctionPointer", calls);
        Assert.Contains("killright_initialize", calls);
    }

    private static IReadOnlyList<string> FindNativeEngineCalls(Assembly assembly)
    {
        using var stream = File.OpenRead(assembly.Location);
        using var portableExecutable = new PEReader(stream);
        var metadata = portableExecutable.GetMetadataReader();
        var calls = new List<string>();

        calls.AddRange(metadata.TypeReferences
            .Select(handle => metadata.GetString(metadata.GetTypeReference(handle).Name))
            .Where(name => name == "NativeLibrary"));

        calls.AddRange(metadata.MemberReferences
            .Select(handle => metadata.GetString(metadata.GetMemberReference(handle).Name))
            .Where(name => name == "GetDelegateForFunctionPointer"));

        for (var row = 1; row <= metadata.GetTableRowCount(TableIndex.ModuleRef); row++)
        {
            var module = metadata.GetModuleReference(MetadataTokens.ModuleReferenceHandle(row));
            var name = metadata.GetString(module.Name);

            if (name.Contains("killright", StringComparison.OrdinalIgnoreCase))
                calls.Add(name);
        }

        var heapSize = metadata.GetHeapSize(HeapIndex.UserString);
        var userString = MetadataTokens.UserStringHandle(1);

        while (!userString.IsNil && MetadataTokens.GetHeapOffset(userString) < heapSize)
        {
            var value = metadata.GetUserString(userString);

            if (value.StartsWith(EngineExportPrefix, StringComparison.Ordinal) && !value.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                calls.Add(value);

            userString = metadata.GetNextHandle(userString);
        }

        return calls;
    }
}
