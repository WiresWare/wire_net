using System;
using System.Threading.Tasks;
using Xunit;

namespace WireNet.Tests;

public class PurgeRemoveTests
{
  [Fact]
  public async Task Purge_ClearsWiresAndDataButKeepsIdCounter()
  {
    await TestEnvironment.Reset();
    IWire first = await Wire.Add(new object(), "PURGE", (payload, id) => Task.FromResult<object?>(null));
    Wire.Data<string>("purge-key", "value");

    await Wire.Purge();

    Assert.False(Wire.Has("PURGE"));
    Assert.False(Wire.Data<string>("purge-key").IsSet);
    IWire second = await Wire.Add(new object(), "PURGE2", (payload, id) => Task.FromResult<object?>(null));
    Assert.True(second.Id > first.Id);
  }

  [Fact]
  public async Task PurgeWithMiddleware_ClearsMiddleware()
  {
    await TestEnvironment.Reset();
    var middleware = new RecordingMiddleware();
    Wire.Middleware(middleware);

    await Wire.Purge(true);

    Wire.Middleware(middleware); // no duplicate error after purge
    Assert.True(middleware.Calls.Count == 0);
  }

  [Fact]
  public async Task Remove_AppliesAllFilters()
  {
    await TestEnvironment.Reset();
    var scope = new object();
    WireListener<object?> first = (payload, id) => Task.FromResult<object?>(null);
    WireListener<object?> second = (payload, id) => Task.FromResult<object?>(null);
    await Wire.Add(scope, "FILTER", first);
    await Wire.Add(scope, "FILTER", second);

    Assert.True(await Wire.Remove("FILTER", scope, first));
    Assert.Single(Wire.Get(signal: "FILTER"));
    Assert.False(await Wire.Remove("FILTER", scope, first));
  }

  [Fact]
  public async Task Detach_RemovesBySignalAndScopeIgnoringListener()
  {
    await TestEnvironment.Reset();
    IWire wire = await Wire.Add(new object(), "DETACH", (payload, id) => Task.FromResult<object?>(null));

    Assert.True(await Wire.Detach(wire));
    Assert.Empty(Wire.Get(signal: "DETACH"));
    Assert.False(await Wire.Detach(wire));
  }

  [Fact]
  public async Task Remove_ByListenerOnly()
  {
    await TestEnvironment.Reset();
    WireListener<object?> listener = (payload, id) => Task.FromResult<object?>(null);
    await Wire.Add(new object(), "BY-L", listener);
    await Wire.Add(new object(), "BY-L-2", listener);

    Assert.True(await Wire.Remove(listener: listener));
    Assert.Empty(Wire.Get(signal: "BY-L"));
    Assert.Empty(Wire.Get(signal: "BY-L-2"));
  }
}
