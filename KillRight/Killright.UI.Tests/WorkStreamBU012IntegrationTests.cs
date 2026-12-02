using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Killright.Core.UpdateCheck;
using Killright.Integration;
using Killright.Integration.UpdateCheck;
using Killright.UI.UiState;
using Killright.UI.UpdateNotice;
using Xunit;

namespace Killright.UI.Tests;

public sealed class WorkStreamBU012IntegrationTests
{
    private const string RunningVersion = "1.0.0-beta.1";

    private static string NewStatePath() => Path.Combine(Path.GetTempPath(), $"ui-state-{Guid.NewGuid():N}.json");

    private static string ReleaseList(string tag, string notes = "Release notes", string pageUrl = "https://github.com/menaceofmorons/Killright/releases/tag/x") =>
        "[{\"draft\":false,\"prerelease\":true,\"tag_name\":\"" + tag + "\",\"body\":\"" + notes + "\",\"html_url\":\"" + pageUrl + "\"}]";

    private static int FreePort()
    {
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        return port;
    }

    private sealed class ReleaseServer : IDisposable
    {
        private readonly HttpListener _listener = new();
        private readonly Func<HttpListenerContext, Task> _respond;
        private int _requests;

        public ReleaseServer(Func<HttpListenerContext, Task> respond)
        {
            _respond = respond;
            Port = FreePort();
            _listener.Prefixes.Add($"http://127.0.0.1:{Port}/");
            _listener.Start();
            _ = Task.Run(Loop);
        }

        public int Port { get; }

        public string Url => $"http://127.0.0.1:{Port}/releases";

        public int Requests => Volatile.Read(ref _requests);

        public List<string> UserAgents { get; } = [];

        public List<string> RequestPaths { get; } = [];

        public static ReleaseServer Json(int status, string body) =>
            new(async context =>
            {
                var bytes = Encoding.UTF8.GetBytes(body);
                context.Response.StatusCode = status;
                context.Response.ContentType = "application/json";
                await context.Response.OutputStream.WriteAsync(bytes);
                context.Response.Close();
            });

        public void Dispose() => _listener.Close();

        private async Task Loop()
        {
            while (_listener.IsListening)
            {
                HttpListenerContext context;
                try
                {
                    context = await _listener.GetContextAsync();
                }
                catch (Exception)
                {
                    return;
                }

                lock (UserAgents)
                {
                    UserAgents.Add(context.Request.Headers["User-Agent"] ?? string.Empty);
                    RequestPaths.Add(context.Request.Url!.AbsolutePath);
                }

                Interlocked.Increment(ref _requests);

                try
                {
                    await _respond(context);
                }
                catch (Exception)
                {
                }
            }
        }
    }

    private sealed class Start
    {
        public List<ReleaseInfo> Shown { get; } = [];

        public List<string> Log { get; } = [];

        public UpdateNoticeQueue Queue { get; }

        public UiStateStore Store { get; }

        public UpdateCheckRunner Runner { get; }

        public Start(string statePath, string releasesUrl, string runningVersion = RunningVersion)
        {
            Store = new UiStateStore(statePath);
            Queue = new UpdateNoticeQueue(Shown.Add);
            Runner = new UpdateCheckRunner(
                new UpdateCheckClient(new HttpClient(), Log.Add, releasesUrl),
                runningVersion,
                Store.Current.CheckForUpdates,
                Store.Current.SkippedUpdateVersion,
                Log.Add);
            Runner.ReleaseAvailable += Queue.Offer;
        }

        public async Task Run(CancellationToken cancellationToken = default) => await Runner.Start(cancellationToken);

        public UpdateNoticeViewModel Notice(Action<Uri>? openLink = null) =>
            new(Shown.Single(), Store.RecordSkippedUpdateVersion, openLink ?? (_ => { }));
    }

    [Fact]
    public async Task NewerRelease_ReachesTheNoticeWithVersionNotesAndLink_AfterOneRequestWithTheSharedUserAgent()
    {
        var path = NewStatePath();
        using var server = ReleaseServer.Json(200, ReleaseList("v1.0.0-beta.2", "What changed", "https://github.com/menaceofmorons/Killright/releases/tag/v1.0.0-beta.2"));
        try
        {
            var start = new Start(path, server.Url);

            await start.Run();

            Assert.Equal(1, server.Requests);
            Assert.Equal("/releases", Assert.Single(server.RequestPaths));
            Assert.Equal(ClientIdentity.UserAgent, Assert.Single(server.UserAgents));
            Assert.Empty(start.Log);

            var release = Assert.Single(start.Shown);
            Assert.Equal("1.0.0-beta.2", release.Version);
            Assert.Equal("What changed", release.Notes);

            Uri? opened = null;
            var notice = start.Notice(url => opened = url);

            Assert.True(notice.OpenLink());
            Assert.Equal("https://github.com/menaceofmorons/Killright/releases/tag/v1.0.0-beta.2", opened!.AbsoluteUri);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task CheckboxOffInTheStateFile_MakesNoRequest()
    {
        var path = NewStatePath();
        using var server = ReleaseServer.Json(200, ReleaseList("v1.0.0-beta.2"));
        try
        {
            var seed = new UiStateStore(path);
            seed.Commit(seed.Current with { CheckForUpdates = false });

            var start = new Start(path, server.Url);
            await start.Run();

            Assert.Equal(0, server.Requests);
            Assert.Empty(start.Shown);
            Assert.Empty(start.Log);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Theory]
    [InlineData("v1.0.0-beta.1")]
    [InlineData("1.0.0-beta.1")]
    [InlineData("v1.0.0-alpha.9")]
    [InlineData("v0.9.0")]
    public async Task SameOrOlderRelease_ShowsNothing(string tag)
    {
        var path = NewStatePath();
        using var server = ReleaseServer.Json(200, ReleaseList(tag));
        try
        {
            var start = new Start(path, server.Url);
            await start.Run();

            Assert.Equal(1, server.Requests);
            Assert.Empty(start.Shown);
            Assert.Empty(start.Log);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task FinalReleaseIsNewerThanThePreReleaseBuild()
    {
        var path = NewStatePath();
        using var server = ReleaseServer.Json(200, ReleaseList("v1.0.0"));
        try
        {
            var start = new Start(path, server.Url);
            await start.Run();

            Assert.Equal("1.0.0", Assert.Single(start.Shown).Version);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task Close_ShowsTheSameReleaseAgainOnTheNextStart()
    {
        var path = NewStatePath();
        using var server = ReleaseServer.Json(200, ReleaseList("v1.0.0-beta.2"));
        try
        {
            var first = new Start(path, server.Url);
            await first.Run();
            first.Notice().Close();

            var second = new Start(path, server.Url);
            await second.Run();

            Assert.Equal("1.0.0-beta.2", Assert.Single(second.Shown).Version);
            Assert.Null(second.Store.Current.SkippedUpdateVersion);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task Skip_StopsThatVersionOnLaterStarts_ButALaterReleaseShowsAgain()
    {
        var path = NewStatePath();
        try
        {
            using (var server = ReleaseServer.Json(200, ReleaseList("v1.0.0-beta.2")))
            {
                var first = new Start(path, server.Url);
                await first.Run();
                first.Notice().Skip();

                var second = new Start(path, server.Url);
                await second.Run();

                Assert.Equal(2, server.Requests);
                Assert.Equal("1.0.0-beta.2", second.Store.Current.SkippedUpdateVersion);
                Assert.Empty(second.Shown);
            }

            using var later = ReleaseServer.Json(200, ReleaseList("v1.0.0-beta.3"));
            var third = new Start(path, later.Url);
            await third.Run();

            Assert.Equal("1.0.0-beta.3", Assert.Single(third.Shown).Version);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void SkippedVersion_SurvivesAConfigTabOkAndSaveWhileCheckboxStaysOn()
    {
        var path = NewStatePath();
        try
        {
            var store = new UiStateStore(path);
            store.RecordSkippedUpdateVersion("1.0.0-beta.2");

            var working = store.Current with { CheckForUpdates = true };
            store.Commit(working with { UserDefault = UserDefaultManager.CaptureFrom(working) });

            var reloaded = UiStateLoader.LoadOrDefault(path).State;

            Assert.Equal("1.0.0-beta.2", reloaded.SkippedUpdateVersion);
            Assert.True(reloaded.CheckForUpdates);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task NoticeOffered_WhileTheMenuModalIsOpen_WaitsAndShowsOnceAfterItCloses()
    {
        var path = NewStatePath();
        using var server = ReleaseServer.Json(200, ReleaseList("v1.0.0-beta.2"));
        try
        {
            var start = new Start(path, server.Url);
            start.Queue.SetModalOpen(true);

            await start.Run();

            Assert.Empty(start.Shown);

            start.Queue.SetModalOpen(false);
            start.Queue.SetModalOpen(true);
            start.Queue.SetModalOpen(false);

            Assert.Equal("1.0.0-beta.2", Assert.Single(start.Shown).Version);
        }
        finally
        {
            File.Delete(path);
        }
    }

    public static TheoryData<string, int, string> FailureResponses => new()
    {
        { "server refusal", 503, "{}" },
        { "rate limit", 403, "{\"message\":\"rate limit exceeded\"}" },
        { "unreadable body", 200, "not json at all" },
        { "not a list", 200, "{\"tag_name\":\"v9.0.0\"}" },
        { "bad link", 200, "[{\"draft\":false,\"tag_name\":\"v9.0.0\",\"body\":\"n\",\"html_url\":\"http://example.com/r\"}]" },
        { "bad tag", 200, "[{\"draft\":false,\"tag_name\":\"latest\",\"body\":\"n\",\"html_url\":\"https://github.com/x/y/releases/tag/latest\"}]" }
    };

    [Theory]
    [MemberData(nameof(FailureResponses))]
    public async Task AnyFailure_IsLoggedOnce_ShowsNothingAndNeverThrows(string name, int status, string body)
    {
        var path = NewStatePath();
        using var server = ReleaseServer.Json(status, body);
        try
        {
            var start = new Start(path, server.Url);

            await start.Run();

            Assert.True(server.Requests == 1, name);
            Assert.Empty(start.Shown);
            Assert.True(start.Log.Count == 1, $"{name}: {string.Join(" | ", start.Log)}");
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task NoNetwork_IsLoggedOnce_ShowsNothingAndNeverThrows()
    {
        var path = NewStatePath();
        try
        {
            var start = new Start(path, $"http://127.0.0.1:{FreePort()}/releases");

            await start.Run();

            Assert.Empty(start.Shown);
            Assert.Single(start.Log);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task Exit_CancelsAPendingCheckWithoutShowingOrLoggingAFailure()
    {
        var path = NewStatePath();
        var release = new TaskCompletionSource();
        using var server = new ReleaseServer(async context =>
        {
            await release.Task;
            context.Response.Abort();
        });
        try
        {
            var start = new Start(path, server.Url);
            using var cancellation = new CancellationTokenSource();

            var run = start.Run(cancellation.Token);
            await Task.Delay(200);
            cancellation.Cancel();

            await run.WaitAsync(TimeSpan.FromSeconds(5));

            Assert.Empty(start.Shown);
            Assert.Empty(start.Log);
            release.SetResult();
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task StartupReturnsBeforeTheCheckFinishes()
    {
        var path = NewStatePath();
        var release = new TaskCompletionSource();
        using var server = new ReleaseServer(async context =>
        {
            await release.Task;
            var bytes = Encoding.UTF8.GetBytes(ReleaseList("v1.0.0-beta.2"));
            context.Response.ContentType = "application/json";
            await context.Response.OutputStream.WriteAsync(bytes);
            context.Response.Close();
        });
        try
        {
            var start = new Start(path, server.Url);

            var run = start.Run();
            await Task.Delay(200);

            Assert.False(run.IsCompleted);
            Assert.Empty(start.Shown);

            release.SetResult();
            await run.WaitAsync(TimeSpan.FromSeconds(5));

            Assert.Single(start.Shown);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
