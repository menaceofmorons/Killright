using System.Text.Json;
using System.Text.Json.Serialization;

namespace Killright.Core.Engine;

public sealed class EngineDiagnosticsClient
{
    private readonly IKillrightEngineRuntime _runtime;
    private readonly IEngineInputReader _inputReader;

    public EngineDiagnosticsClient(IKillrightEngineRuntime runtime, IEngineInputReader inputReader)
    {
        ArgumentNullException.ThrowIfNull(runtime);
        ArgumentNullException.ThrowIfNull(inputReader);
        _runtime = runtime;
        _inputReader = inputReader;
    }

    public async Task<GroupDetectionDiagnostics?> DiagnoseGroupDetectionAsync(
        IReadOnlyList<long> scannedCharacterIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scannedCharacterIds);

        if (scannedCharacterIds.Count == 0)
            return null;

        var groupInputs = await _inputReader.ReadGroupInputsAsync(scannedCharacterIds, null, cancellationToken);

        if (groupInputs.Inputs is null)
            return null;

        var request = new DiagnosticsRequest(scannedCharacterIds[0], scannedCharacterIds, null, groupInputs.Inputs);
        var requestJson = JsonSerializer.Serialize(request);
        var responseJson = await _runtime.DiagnoseGroupDetectionAsync(requestJson, cancellationToken);
        var envelope = JsonSerializer.Deserialize<Envelope<GroupDetectionDiagnostics>>(responseJson);

        return string.IsNullOrWhiteSpace(envelope?.Failure) ? envelope?.Diagnostics : null;
    }

    public async Task<ThreatDiagnosticsResult> DiagnoseThreatAsync(
        long characterId,
        CancellationToken cancellationToken = default)
    {
        var pilotInputs = (await _inputReader.ReadPilotInputsAsync([characterId], null, cancellationToken)).Single();

        if (pilotInputs.Inputs is null)
            return new ThreatDiagnosticsResult(null, pilotInputs.FailureReason);

        var request = new DiagnosticsRequest(characterId, null, pilotInputs.Inputs, null);
        var requestJson = JsonSerializer.Serialize(request);
        var responseJson = await _runtime.DiagnoseThreatAsync(requestJson, cancellationToken);
        var envelope = JsonSerializer.Deserialize<Envelope<ThreatDiagnostics>>(responseJson);

        if (!string.IsNullOrWhiteSpace(envelope?.Failure) || envelope?.Diagnostics is null)
            return new ThreatDiagnosticsResult(null, envelope?.Failure);

        return new ThreatDiagnosticsResult(envelope.Diagnostics, null);
    }

    private sealed record DiagnosticsRequest(
        long character_id,
        IReadOnlyList<long>? scanned_character_ids,
        EnginePilotInputs? pilot,
        EngineGroupInputs? group_inputs);

    private sealed record Envelope<T>
        where T : class
    {
        [JsonPropertyName("diagnostics")]
        public T? Diagnostics { get; init; }

        [JsonPropertyName("failure")]
        public string? Failure { get; init; }
    }
}
