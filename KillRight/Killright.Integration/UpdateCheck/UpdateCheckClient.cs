using System.Text.Json;
using Killright.Core.UpdateCheck;

namespace Killright.Integration.UpdateCheck;

public sealed class UpdateCheckClient : IUpdateCheckClient
{
    public const string ReleasesUrl = "https://api.github.com/repos/menaceofmorons/Killright/releases";

    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(10);

    private readonly HttpClient _http;
    private readonly string _releasesUrl;
    private readonly TimeSpan _timeout;
    private readonly Action<string>? _log;

    public UpdateCheckClient(
        HttpClient http,
        Action<string>? log = null,
        string releasesUrl = ReleasesUrl,
        TimeSpan? timeout = null)
    {
        _http = http;
        _log = log;
        _releasesUrl = releasesUrl;
        _timeout = timeout ?? DefaultTimeout;
    }

    public async Task<UpdateCheckResult> GetLatestReleaseAsync(CancellationToken cancellationToken = default)
    {
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(_timeout);

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, _releasesUrl);
            request.Headers.UserAgent.ParseAdd(ClientIdentity.UserAgent);

            using var response = await _http.SendAsync(request, timeoutSource.Token);

            if (!response.IsSuccessStatusCode)
                return Fail($"HTTP {(int)response.StatusCode}");

            var body = await response.Content.ReadAsStringAsync(timeoutSource.Token);

            return Parse(body);
        }
        catch (Exception exception) when (IsCallFailure(exception, cancellationToken))
        {
            return Fail(Describe(exception));
        }
    }

    private UpdateCheckResult Parse(string body)
    {
        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;

        if (root.ValueKind != JsonValueKind.Array)
            return Fail("response is not a release list");

        foreach (var release in root.EnumerateArray())
        {
            if (release.ValueKind != JsonValueKind.Object)
                return Fail("release entry is not an object");

            if (ReadBool(release, "draft"))
                continue;

            return ReadRelease(release);
        }

        return UpdateCheckResult.None;
    }

    private UpdateCheckResult ReadRelease(JsonElement release)
    {
        var tag = ReadString(release, "tag_name");

        if (string.IsNullOrWhiteSpace(tag))
            return Fail("release has no tag");

        var version = tag.Trim();

        if (version.StartsWith('v'))
            version = version[1..];

        if (version.Length == 0)
            return Fail("release has no version");

        var pageUrl = ReadString(release, "html_url");

        if (!Uri.TryCreate(pageUrl, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            return Fail("release page URL is not an absolute https URL");

        return UpdateCheckResult.Found(new ReleaseInfo(version, ReadString(release, "body") ?? string.Empty, uri));
    }

    private static string? ReadString(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var property) && property.ValueKind == JsonValueKind.String
            ? property.GetString()
            : null;
    }

    private static bool ReadBool(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var property) && property.ValueKind == JsonValueKind.True;
    }

    private UpdateCheckResult Fail(string cause)
    {
        _log?.Invoke($"Update check failed: {cause}");
        return UpdateCheckResult.Failed;
    }

    private static bool IsCallFailure(Exception exception, CancellationToken cancellationToken)
    {
        return exception switch
        {
            OperationCanceledException => !cancellationToken.IsCancellationRequested,
            HttpRequestException or IOException => true,
            JsonException or FormatException or InvalidOperationException or NotSupportedException => true,
            _ => false
        };
    }

    private static string Describe(Exception exception)
    {
        return exception is OperationCanceledException
            ? "timed out"
            : $"{exception.GetType().Name}: {exception.Message}";
    }
}
