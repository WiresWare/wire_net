using System;
using System.Threading.Tasks;
using Xunit;

namespace WireNet.Tests;

public class PurgeRemoveTests
{
  [Fact]
  public async Task Purge_ClearsWiresAndDataButKeepsIdCounter()
  {
    await TestEnvironment.ResetAsync();
    IWire first = await Wire.AddAsync(new object(), "PURGE", (payload, id) => Task.FromResult<object?>(null));
    Wire.Data<string>("purge-key", "value");

    await Wire.PurgeAsync();

    Assert.False(Wire.Has("PURGE"));
    Assert.False(Wire.Data<string>("purge-key").IsSet);
    IWire second = await Wire.AddAsync(new object(), "PURGE2", (payload, id) => Task.FromResult<object?>(null));
    Assert.True(second.Id > first.Id);
  }

  [Fact]
  public async Task PurgeWithMiddleware_ClearsMiddleware()
  {
    await TestEnvironment.ResetAsync();
    var middleware = new RecordingMiddleware();
    Wire.Middleware(middleware);

    await Wire.PurgeAsync(true);

    Wire.Middleware(middleware); // no duplicate error after purge
    Assert.True(middleware.Calls.Count == 0);
  }

  [Fact]
  public async Task Remove_AppliesAllFilters()
  {
    await TestEnvironment.ResetAsync();
    var scope = new object();
    WireListener<object?> first = (payload, id) => Task.FromResult<object?>(null);
    WireListener<object?> second = (payload, id) => Task.FromResult<object?>(null);
    await Wire.AddAsync(scope, "FILTER", first);
    await Wire.AddAsync(scope, "FILTER", second);

    Assert.True(await Wire.RemoveAsync("FILTER", scope, first));
    Assert.Single(Wire.Get(signal: "FILTER"));
    Assert.False(await Wire.RemoveAsync("FILTER", scope, first));
  }

  [Fact]
  public async Task Detach_RemovesBySignalAndScopeIgnoringListener()
  {
    await TestEnvironment.ResetAsync();
    IWire wire = await Wire.AddAsync(new object(), "DETACH", (payload, id) => Task.FromResult<object?>(null));

    Assert.True(await Wire.DetachAsync(wire));
    Assert.Empty(Wire.Get(signal: "DETACH"));
    Assert.False(await Wire.DetachAsync(wire));
  }

  [Fact]
  public async Task Remove_ByListenerOnly()
  {
    await TestEnvironment.ResetAsync();
    WireListener<object?> listener = (payload, id) => Task.FromResult<object?>(null);
    await Wire.AddAsync(new object(), "BY-L", listener);
    await Wire.AddAsync(new object(), "BY-L-2", listener);

    Assert.True(await Wire.RemoveAsync(listener: listener));
    Assert.Empty(Wire.Get(signal: "BY-L"));
    Assert.Empty(Wire.Get(signal: "BY-L-2"));
  }
}
