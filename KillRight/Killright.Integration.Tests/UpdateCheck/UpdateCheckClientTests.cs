using System.Net;
using Killright.Core.UpdateCheck;
using Killright.Integration.UpdateCheck;
using Xunit;

namespace Killright.Integration.Tests.UpdateCheck;

public sealed class UpdateCheckClientTests
{
    private const string PageUrl = "https://github.com/menaceofmorons/Killright/releases/tag/v1.0.0-beta.2";

    private static string Release(string tag, bool draft = false, bool prerelease = false, string url = PageUrl, string body = "notes")
    {
        var tagPart = tag.Length == 0 ? string.Empty : $"\"tag_name\":\"{tag}\",";
        return $"{{{tagPart}\"draft\":{draft.ToString().ToLowerInvariant()},\"prerelease\":{prerelease.ToString().ToLowerInvariant()},\"html_url\":\"{url}\",\"body\":\"{body}\"}}";
    }

    private static string List(params string[] releases) => "[" + string.Join(",", releases) + "]";

    private static (UpdateCheckClient Client, RecordingHandler Handler, List<string> Log) Build(RecordingHandler handler, TimeSpan? timeout = null)
    {
        var log = new List<string>();
        return (new UpdateCheckClient(new HttpClient(handler), log.Add, timeout: timeout), handler, log);
    }

    [Fact]
    public async Task Check_MakesOneRequestToReleasesUrl_WithOnlyTheSharedUserAgent()
    {
        var (client, handler, _) = Build(RecordingHandler.Ok(List(Release("v1.0.0"))));

        await client.GetLatestReleaseAsync();

        var request = Assert.Single(handler.Requests);
        Assert.Equal(UpdateCheckClient.ReleasesUrl, request.RequestUri!.ToString());
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal(ClientIdentity.UserAgent, request.Headers.UserAgent.ToString());
        Assert.Null(request.Headers.Authorization);
        Assert.False(request.Headers.Contains("Cookie"));
        Assert.Equal(["User-Agent"], request.Headers.Select(h => h.Key).ToArray());
    }

    [Fact]
    public async Task Check_ChoosesFirstNonDraft_AndAcceptsPreRelease()
    {
        var (client, _, _) = Build(RecordingHandler.Ok(List(
            Release("v9.9.9", draft: true),
            Release("v1.0.0-beta.2", prerelease: true),
            Release("v1.0.0-beta.1"))));

        var result = await client.GetLatestReleaseAsync();

        Assert.Equal(UpdateCheckOutcome.Release, result.Outcome);
        Assert.Equal("1.0.0-beta.2", result.Release!.Version);
    }

    [Theory]
    [InlineData("v1.2.3", "1.2.3")]
    [InlineData("1.2.3", "1.2.3")]
    public async Task Check_TagWithAndWithoutV_ReturnsVersionWithoutV(string tag, string expected)
    {
        var (client, _, _) = Build(RecordingHandler.Ok(List(Release(tag, body: "the notes"))));

        var result = await client.GetLatestReleaseAsync();

        Assert.Equal(expected, result.Release!.Version);
        Assert.Equal("the notes", result.Release.Notes);
        Assert.Equal(new Uri(PageUrl), result.Release.PageUrl);
    }

    [Theory]
    [InlineData("[]")]
    public async Task Check_EmptyList_IsNoRelease(string body)
    {
        var (client, _, log) = Build(RecordingHandler.Ok(body));

        var result = await client.GetLatestReleaseAsync();

        Assert.Equal(UpdateCheckOutcome.NoRelease, result.Outcome);
        Assert.Null(result.Release);
        Assert.Empty(log);
    }

    [Fact]
    public async Task Check_OnlyDrafts_IsNoRelease()
    {
        var (client, _, _) = Build(RecordingHandler.Ok(List(Release("v1.0.0", draft: true))));

        var result = await client.GetLatestReleaseAsync();

        Assert.Equal(UpdateCheckOutcome.NoRelease, result.Outcome);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{\"message\":\"x\"}")]
    [InlineData("[1]")]
    public async Task Check_UnreadableBody_FailsAndLogsOnce(string body)
    {
        var (client, _, log) = Build(RecordingHandler.Ok(body));

        var result = await client.GetLatestReleaseAsync();

        Assert.Equal(UpdateCheckOutcome.Failure, result.Outcome);
        Assert.Single(log);
    }

    [Fact]
    public async Task Check_MissingTag_FailsAndLogsOnce()
    {
        var (client, _, log) = Build(RecordingHandler.Ok(List(Release(""))));

        var result = await client.GetLatestReleaseAsync();

        Assert.Equal(UpdateCheckOutcome.Failure, result.Outcome);
        Assert.Single(log);
    }

    [Theory]
    [InlineData("http://github.com/x/y")]
    [InlineData("relative/path")]
    [InlineData("")]
    public async Task Check_BadPageUrl_FailsAndLogsOnce(string url)
    {
        var (client, _, log) = Build(RecordingHandler.Ok(List(Release("v1.0.0", url: url))));

        var result = await client.GetLatestReleaseAsync();

        Assert.Equal(UpdateCheckOutcome.Failure, result.Outcome);
        Assert.Single(log);
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task Check_HttpFailure_FailsLogsOnce_AndDoesNotRetry(HttpStatusCode status)
    {
        var (client, handler, log) = Build(RecordingHandler.Status(status));

        var result = await client.GetLatestReleaseAsync();

        Assert.Equal(UpdateCheckOutcome.Failure, result.Outcome);
        Assert.Single(log);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task Check_ConnectionFailure_FailsAndLogsOnce()
    {
        var (client, _, log) = Build(RecordingHandler.Throw(new HttpRequestException("no network")));

        var result = await client.GetLatestReleaseAsync();

        Assert.Equal(UpdateCheckOutcome.Failure, result.Outcome);
        Assert.Single(log);
    }

    [Fact]
    public async Task Check_Timeout_FailsAndLogsOnce()
    {
        var (client, handler, log) = Build(RecordingHandler.Hang(), TimeSpan.FromMilliseconds(100));

        var result = await client.GetLatestReleaseAsync();

        Assert.Equal(UpdateCheckOutcome.Failure, result.Outcome);
        Assert.Single(log);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task Check_CallerCancellation_IsNotAFailure()
    {
        var (client, _, log) = Build(RecordingHandler.Hang());
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.GetLatestReleaseAsync(cts.Token));

        Assert.Empty(log);
    }

    [Fact]
    public void Client_IsBuiltWithoutTheZKillboardLimiter()
    {
        var constructorTypes = typeof(UpdateCheckClient).GetConstructors()
            .SelectMany(c => c.GetParameters())
            .Select(p => p.ParameterType.Name);

        Assert.DoesNotContain(constructorTypes, name => name.Contains("Limiter", StringComparison.Ordinal));
        Assert.Equal("https://api.github.com/repos/menaceofmorons/Killright/releases", UpdateCheckClient.ReleasesUrl);
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        private readonly Func<CancellationToken, Task<HttpResponseMessage>> _respond;

        private RecordingHandler(Func<CancellationToken, Task<HttpResponseMessage>> respond) => _respond = respond;

        public List<HttpRequestMessage> Requests { get; } = [];

        public static RecordingHandler Ok(string body) => new(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(body)
        }));

        public static RecordingHandler Status(HttpStatusCode status) => new(_ => Task.FromResult(new HttpResponseMessage(status)));

        public static RecordingHandler Throw(Exception exception) => new(_ => throw exception);

        public static RecordingHandler Hang() => new(async token =>
        {
            await Task.Delay(Timeout.Infinite, token);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return _respond(cancellationToken);
        }
    }
}
