using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using NSubstitute;
using SportMatch.API.Middleware;
using SportMatch.API.Monitoring;

namespace SportMatch.API.Tests.Unit.Middleware;

public class ActivityMiddlewareTests
{
    private readonly IActiveUserTracker _tracker = Substitute.For<IActiveUserTracker>();
    private bool _nextCalled;

    private ActivityMiddleware CreateMiddleware() => new(_ => { _nextCalled = true; return Task.CompletedTask; });

    private static DefaultHttpContext ContextFor(ClaimsIdentity identity) =>
        new() { User = new ClaimsPrincipal(identity) };

    [Fact]
    public async Task Invoke_AuthenticatedUser_RecordsHeartbeatAndCallsNext()
    {
        // arrange
        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, "john") }, "Bearer");

        // act
        await CreateMiddleware().InvokeAsync(ContextFor(identity), _tracker);

        // assert
        _tracker.Received(1).Heartbeat("john");
        Assert.True(_nextCalled);
    }

    [Fact]
    public async Task Invoke_AnonymousUser_SkipsHeartbeatButCallsNext()
    {
        // arrange (no authentication type means the identity is not authenticated)
        var identity = new ClaimsIdentity();

        // act
        await CreateMiddleware().InvokeAsync(ContextFor(identity), _tracker);

        // assert
        _tracker.DidNotReceive().Heartbeat(Arg.Any<string>());
        Assert.True(_nextCalled);
    }

    [Fact]
    public async Task Invoke_AuthenticatedUserWithoutName_SkipsHeartbeatButCallsNext()
    {
        // arrange
        var identity = new ClaimsIdentity(new[] { new Claim("other", "x") }, "Bearer");

        // act
        await CreateMiddleware().InvokeAsync(ContextFor(identity), _tracker);

        // assert
        _tracker.DidNotReceive().Heartbeat(Arg.Any<string>());
        Assert.True(_nextCalled);
    }
}
