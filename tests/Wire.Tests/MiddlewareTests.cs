using System.Threading.Tasks;
using Xunit;

namespace WireNet.Tests;

public class MiddlewareTests
{
  [Fact]
  public async Task HooksAreCalled_InRegistrationOrderWithScope()
  {
    await TestEnvironment.Reset();
    var first = new RecordingMiddleware();
    var second = new RecordingMiddleware();
    Wire.Middleware(first);
    Wire.Middleware(second);
    var scope = new object();

    await Wire.Add(scope, "MW", (payload, id) => Task.FromResult<object?>("ok"));
    await Wire.Send("MW", "payload", scope);
    await Wire.Remove("MW", scope);

    Assert.Equal(new[] { "add", "send", "remove" }, first.Calls);
    Assert.Equal(new[] { "add", "send", "remove" }, second.Calls);
    Assert.Equal("payload", first.Sends[0].Payload);
    Assert.Same(scope, first.Sends[0].Scope);
    Assert.Same(scope, first.Removes[0].Scope);
  }

  [Fact]
  public async Task DataAndResetHooks_ReceiveKeysAndPreviousValues()
  {
    await TestEnvironment.Reset();
    var middleware = new RecordingMiddleware();
    Wire.Middleware(middleware);

    Wire.Data<string>("hooked", "old");
    WireData<string> data = Wire.Data<string>("hooked");
    await data.Reset();

    Assert.Contains("data", middleware.Calls);
    Assert.Equal("hooked", middleware.Data[0].Key);
    Assert.Equal("old", middleware.Data[0].Next);
    Assert.Contains("reset", middleware.Calls);
    Assert.Equal("hooked", middleware.Resets[0].Key);
    Assert.Equal("old", middleware.Resets[0].Previous);
  }

  [Fact]
  public async Task RemoveHook_OnlyRunsWhenAWireWasRemoved()
  {
    await TestEnvironment.Reset();
    var middleware = new RecordingMiddleware();
    Wire.Middleware(middleware);
    await Wire.Add(new object(), "HOOK-RM", (payload, id) => Task.FromResult<object?>(null));

    Assert.True(await Wire.Remove("HOOK-RM"));
    Assert.False(await Wire.Remove("HOOK-RM"));
    Assert.Single(middleware.Removes);
  }
}
