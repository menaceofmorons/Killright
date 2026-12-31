using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using Killright.Core.Engine;
using Killright.Core.Esi;
using Killright.Core.Scan;
using Killright.Integration.zKill;
using Killright.Shared;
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

    [Fact]
    public void CoreAssembly_ReferencesNeitherIntegrationNorStorage()
    {
        var references = typeof(ScanPipeline).Assembly.GetReferencedAssemblies().Select(name => name.Name).ToList();

        Assert.Contains("Killright.Shared", references);
        Assert.DoesNotContain("Killright.Integration", references);
        Assert.DoesNotContain("Killright.Storage", references);
    }

    [Theory]
    [InlineData(typeof(App))]
    [InlineData(typeof(zKillClient))]
    [InlineData(typeof(KillRightDatabase))]
    [InlineData(typeof(ApplicationClock))]
    public void ScanTypes_ExistOnlyInCore(Type assemblyMarker)
    {
        var scanTypes = new[]
        {
            typeof(ScanCoordinator), typeof(ScanContext), typeof(ScanPipeline), typeof(PilotIdentityResolver),
            typeof(RecentKillmailRefresher), typeof(ScanActivityResolver), typeof(ScanPilotSelector),
            typeof(BoundedConcurrentRunner), typeof(PilotListParser), typeof(IgnoreListFilter), typeof(ScanWriteBatch),
            typeof(KillmailPurgeScheduler), typeof(IgnoreEntryValidator), typeof(EngineDiagnosticsClient)
        };

        Assert.All(scanTypes, type => Assert.Equal(typeof(ScanPipeline).Assembly, type.Assembly));
        Assert.Empty(assemblyMarker.Assembly.GetTypes()
            .Select(type => type.Name)
            .Intersect(scanTypes.Select(type => type.Name)));
    }

    [Fact]
    public void UiAssembly_MakesNoZKillCallOrStoreAccessForTheInfoSheet()
    {
        Assert.Empty(FindInfoSheetServiceAccess(typeof(App).Assembly));
    }

    [Fact]
    public void InfoSheetServiceAccess_IsFoundInAnAssemblyThatMakesIt()
    {
        var access = FindInfoSheetServiceAccess(typeof(ArchitectureTests).Assembly);

        Assert.Contains("PilotLastKillmailCache.GetAsync", access);
        Assert.Contains("SdeReferenceDataStore.HasShipClassification", access);
        Assert.Contains("SdeReferenceDataStore.GetShips", access);
    }

    [Fact]
    public void UiAssembly_CallsNeitherTheEngineNorAnExternalServiceClient()
    {
        Assert.Empty(FindServiceCalls(typeof(App).Assembly));
    }

    [Fact]
    public void ServiceCalls_AreFoundInAnAssemblyThatMakesThem()
    {
        var calls = FindServiceCalls(typeof(ArchitectureTests).Assembly);

        Assert.Contains("IEsiClient.ResolveEntityByExactNameAsync", calls);
        Assert.Contains("IKillrightEngineRuntime.DiagnoseThreatAsync", calls);
    }

    private static Task CallServices(IEsiClient esiClient, IKillrightEngineRuntime runtime) => Task.WhenAll(
        esiClient.ResolveEntityByExactNameAsync(string.Empty, IgnoreEntryType.Pilot),
        runtime.DiagnoseThreatAsync(string.Empty));

    private static IReadOnlyList<string> FindServiceCalls(Assembly assembly)
    {
        string[] owners =
        [
            "IKillrightEngineRuntime", "KillrightEngineRuntime", "IEsiClient", "EsiClient",
            "IzKillClient", "IzKillScanClient", "zKillClient", "IUpdateCheckClient", "UpdateCheckClient",
            "ISdeClient", "SdeClient"
        ];

        return FindMemberCalls(assembly)
            .Where(call => owners.Contains(call.Owner) && call.Name.EndsWith("Async", StringComparison.Ordinal))
            .Select(call => $"{call.Owner}.{call.Name}")
            .ToList();
    }

    private static IReadOnlyList<(string Owner, string Name)> FindMemberCalls(Assembly assembly)
    {
        using var stream = File.OpenRead(assembly.Location);
        using var portableExecutable = new PEReader(stream);
        var metadata = portableExecutable.GetMetadataReader();
        var calls = new List<(string Owner, string Name)>();

        foreach (var handle in metadata.MemberReferences)
        {
            var member = metadata.GetMemberReference(handle);

            if (member.Parent.Kind != HandleKind.TypeReference && member.Parent.Kind != HandleKind.TypeDefinition)
                continue;

            var owner = member.Parent.Kind == HandleKind.TypeReference
                ? metadata.GetString(metadata.GetTypeReference((TypeReferenceHandle)member.Parent).Name)
                : metadata.GetString(metadata.GetTypeDefinition((TypeDefinitionHandle)member.Parent).Name);

            calls.Add((owner, metadata.GetString(member.Name)));
        }

        return calls;
    }

    private static IReadOnlyList<string> FindInfoSheetServiceAccess(Assembly assembly)
    {
        string[] anyOwner =
        [
            "GetLastKillmailAsync", "GetMostRecentKillmailAsync", "GetBirthdayAsync", "HasShipClassification", "GetShips"
        ];
        string[] cacheOwners =
        [
            "IzKillStatisticsCache", "zKillStatisticsCache", "IPilotLastKillmailCache", "PilotLastKillmailCache"
        ];
        string[] cacheMembers = ["GetAsync", "UpsertAsync"];

        return FindMemberCalls(assembly)
            .Where(call => anyOwner.Contains(call.Name) || (cacheOwners.Contains(call.Owner) && cacheMembers.Contains(call.Name)))
            .Select(call => $"{call.Owner}.{call.Name}")
            .ToList();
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
