using System.Runtime.InteropServices;
using Killright.Core.Engine;

namespace Killright.Core.Tests.Engine;

internal sealed class FakeNativeLibrary : INativeLibrary
{
    private readonly List<nint> _allocated = [];

    public Action? OnCall { get; init; }

    public int CallThreadId { get; private set; }

    public int CallCount { get; private set; }

    public bool LoadThrows { get; init; }

    public string? MissingExport { get; init; }

    public string InitializeJson { get; init; } = "{\"success\":true,\"contract_version\":2}";

    public string? CallResponseJson { get; init; } = "{\"character_id\":0}";

    public string? ReceivedSettingsPath { get; private set; }

    public int ShutdownCalls { get; private set; }

    public nint? InitializePointer { get; init; }

    public List<nint> FreedStrings { get; } = [];

    public List<nint> Freed { get; } = [];

    public nint Load(string path)
    {
        if (LoadThrows)
            throw new DllNotFoundException(path);

        return 4242;
    }

    public TDelegate GetExport<TDelegate>(nint handle, string name)
        where TDelegate : Delegate
    {
        if (name == MissingExport)
            throw new EntryPointNotFoundException(name);

        Delegate export = name switch
        {
            "killright_initialize" => new KillrightEngineRuntime.InitializeDelegate(argument =>
            {
                ReceivedSettingsPath = Marshal.PtrToStringUTF8(argument);
                return InitializePointer ?? Allocate(InitializeJson);
            }),
            "killright_shutdown" => new KillrightEngineRuntime.ShutdownDelegate(() => ShutdownCalls++),
            "killright_free_string" => new KillrightEngineRuntime.FreeStringDelegate(pointer => FreedStrings.Add(pointer)),
            _ => new KillrightEngineRuntime.JsonExportDelegate(_ =>
            {
                CallCount++;
                CallThreadId = Environment.CurrentManagedThreadId;
                OnCall?.Invoke();
                return Allocate(CallResponseJson);
            })
        };

        return (TDelegate)export;
    }

    public void Free(nint handle)
    {
        Freed.Add(handle);
    }

    private nint Allocate(string? json)
    {
        if (json is null)
            return nint.Zero;

        var pointer = Marshal.StringToCoTaskMemUTF8(json);
        _allocated.Add(pointer);
        return pointer;
    }
}
