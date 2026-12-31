using System.Net;
using Killright.Core.Scan;
using Killright.Integration.Esi;
using Killright.Shared;
using Xunit;

namespace Killright.UI.Tests.MenuModal;

public sealed class IgnoreEntryValidationTests
{
    [Fact]
    public async Task ValidateAsync_ValidName_ReturnsTheExactIdAndName()
    {
        var handler = new StubHandler(HttpStatusCode.OK, """{"corporations":[{"id":98765,"name":"Test Corp"}]}""");

        var resolved = await Validator(handler).ValidateAsync("test corp", IgnoreEntryType.Corporation);

        Assert.Equal((98765L, "Test Corp"), (resolved!.Id, resolved.Name));
    }

    [Fact]
    public async Task ValidateAsync_InvalidName_IsRefused()
    {
        var handler = new StubHandler(HttpStatusCode.OK, "{}");

        Assert.Null(await Validator(handler).ValidateAsync("No Such Pilot", IgnoreEntryType.Pilot));
    }

    [Fact]
    public async Task ValidateAsync_EsiErrorResponse_IsRefused()
    {
        var handler = new StubHandler(HttpStatusCode.InternalServerError, string.Empty);

        Assert.Null(await Validator(handler).ValidateAsync("Test Alliance", IgnoreEntryType.Alliance));
    }

    [Fact]
    public async Task ValidateAsync_EsiUnreachable_IsRefused()
    {
        var handler = new StubHandler(new HttpRequestException("no route to host"));

        Assert.Null(await Validator(handler).ValidateAsync("Test Alliance", IgnoreEntryType.Alliance));
    }

    [Fact]
    public async Task ValidateAsync_KnownId_IsAcceptedWithoutALookup()
    {
        var handler = new StubHandler(HttpStatusCode.OK, "{}");

        var resolved = await Validator(handler).ValidateAsync("Grid Pilot", IgnoreEntryType.Pilot, knownId: 42);

        Assert.Equal((42L, "Grid Pilot"), (resolved!.Id, resolved.Name));
        Assert.Equal(0, handler.Calls);
    }

    private static IgnoreEntryValidator Validator(StubHandler handler) => new(new EsiClient(new HttpClient(handler)));

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _status;
        private readonly string _body = string.Empty;
        private readonly Exception? _failure;

        public StubHandler(HttpStatusCode status, string body)
        {
            _status = status;
            _body = body;
        }

        public StubHandler(Exception failure) => _failure = failure;

        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;

            if (_failure is not null)
                throw _failure;

            return Task.FromResult(new HttpResponseMessage(_status) { Content = new StringContent(_body) });
        }
    }
}
