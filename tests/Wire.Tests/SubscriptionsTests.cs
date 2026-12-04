using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;

namespace WireNet.Tests;

public class SubscriptionsTests
{
  [Fact]
  public async Task AddAndSend_ReturnsListenerResult()
  {
    await TestEnvironment.ResetAsync();
    WireListener<object?> listener = (payload, id) => Task.FromResult<object?>(payload);
    IWire wire = await Wire.AddAsync(new object(), "GREET", listener);

    WireSendResults results = await Wire.SendAsync("GREET", "Haxe");

    Assert.Single(results.List);
    Assert.Equal("Haxe", results.List[0]);
    Assert.False(results.SignalHasNoSubscribers);
    Assert.True(wire.Id > 0);
  }

  [Fact]
  public async Task Listener_ReceivesWireId()
  {
    await TestEnvironment.ResetAsync();
    int received = 0;
    WireListener<object?> listener = (payload, id) =>
    {
      received = id;
      return Task.FromResult<object?>(null);
    };
    IWire wire = await Wire.AddAsync(new object(), "ID", listener);

    await Wire.SendAsync("ID");

    Assert.Equal(wire.Id, received);
  }

  [Fact]
  public async Task AddMany_RegistersEverySignal()
  {
    await TestEnvironment.ResetAsync();
    var map = new Dictionary<string, WireListener<object?>>
    {
      ["START"] = (payload, id) => Task.FromResult<object?>("started"),
      ["STOP"] = (payload, id) => Task.FromResult<object?>("stopped")
    };

    IReadOnlyList<IWire> wires = await Wire.AddManyAsync(new object(), map);

    Assert.Equal(2, wires.Count);
    Assert.Single(Wire.Get(signal: "START"));
    Assert.Single(Wire.Get(signal: "STOP"));
    Assert.True(Wire.Has("START"));
  }

  [Fact]
  public async Task Scope_FiltersDelivery()
  {
    await TestEnvironment.ResetAsync();
    var first = new object();
    var second = new object();
    await Wire.AddAsync(first, "SCOPED", (payload, id) => Task.FromResult<object?>("one"));
    await Wire.AddAsync(second, "SCOPED", (payload, id) => Task.FromResult<object?>("two"));

    WireSendResults results = await Wire.SendAsync("SCOPED", null, second);

    Assert.Single(results.List);
    Assert.Equal("two", results.List[0]);
  }

  [Fact]
  public async Task Remove_ByScopeAndListener()
  {
    await TestEnvironment.ResetAsync();
    var scope = new object();
    WireListener<object?> first = (payload, id) => Task.FromResult<object?>(null);
    WireListener<object?> second = (payload, id) => Task.FromResult<object?>(null);
    await Wire.AddAsync(scope, "RM", first);
    await Wire.AddAsync(scope, "RM", second);

    Assert.True(await Wire.RemoveAsync(scope: scope));
    Assert.Empty(Wire.Get(signal: "RM"));
    Assert.False(await Wire.RemoveAsync(scope: scope));
  }

  [Fact]
  public async Task DuplicateWireRegistration_ThrowsWR1001()
  {
    await TestEnvironment.ResetAsync();
    var wire = new Wire<object?>(new object(), "DUP", (payload, id) => Task.FromResult<object?>(null));
    Wire.Attach(wire);

    InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => Wire.Attach(wire));

    Assert.Contains("WR:1001", error.Message);
  }

  [Fact]
  public async Task DuplicateMiddleware_ThrowsWR2001()
  {
    await TestEnvironment.ResetAsync();
    var middleware = new RecordingMiddleware();
    Wire.Middleware(middleware);

    InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => Wire.Middleware(middleware));

    Assert.Contains("WR:2001", error.Message);
  }

  [Fact]
  public async Task Get_AccumulatesCriteriaAndGetByWireId()
  {
    await TestEnvironment.ResetAsync();
    var scope = new object();
    WireListener<object?> listener = (payload, id) => Task.FromResult<object?>(payload);
    IWire wire = await Wire.AddAsync(scope, "GET", listener);

    IReadOnlyList<IWire> matches = Wire.Get("GET", scope, listener, wire.Id);

    Assert.Equal(4, matches.Count);
    Assert.Same(wire, Wire.GetByWireId(wire.Id));
    Assert.True(Wire.Has(wire: wire));
    Assert.Null(Wire.GetByWireId(-1));
  }
}
