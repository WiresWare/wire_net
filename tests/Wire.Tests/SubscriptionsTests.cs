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
    await TestEnvironment.Reset();
    WireListener<object?> listener = (payload, id) => Task.FromResult<object?>(payload);
    IWire wire = await Wire.Add(new object(), "GREET", listener);

    WireSendResults results = await Wire.Send("GREET", "Haxe");

    Assert.Single(results.List);
    Assert.Equal("Haxe", results.List[0]);
    Assert.False(results.SignalHasNoSubscribers);
    Assert.True(wire.Id > 0);
  }

  [Fact]
  public async Task Listener_ReceivesWireId()
  {
    await TestEnvironment.Reset();
    int received = 0;
    WireListener<object?> listener = (payload, id) =>
    {
      received = id;
      return Task.FromResult<object?>(null);
    };
    IWire wire = await Wire.Add(new object(), "ID", listener);

    await Wire.Send("ID");

    Assert.Equal(wire.Id, received);
  }

  [Fact]
  public async Task AddMany_RegistersEverySignal()
  {
    await TestEnvironment.Reset();
    var map = new Dictionary<string, WireListener<object?>>
    {
      ["START"] = (payload, id) => Task.FromResult<object?>("started"),
      ["STOP"] = (payload, id) => Task.FromResult<object?>("stopped")
    };

    IReadOnlyList<IWire> wires = await Wire.AddMany(new object(), map);

    Assert.Equal(2, wires.Count);
    Assert.Single(Wire.Get(signal: "START"));
    Assert.Single(Wire.Get(signal: "STOP"));
    Assert.True(Wire.Has("START"));
  }

  [Fact]
  public async Task Scope_FiltersDelivery()
  {
    await TestEnvironment.Reset();
    var first = new object();
    var second = new object();
    await Wire.Add(first, "SCOPED", (payload, id) => Task.FromResult<object?>("one"));
    await Wire.Add(second, "SCOPED", (payload, id) => Task.FromResult<object?>("two"));

    WireSendResults results = await Wire.Send("SCOPED", null, second);

    Assert.Single(results.List);
    Assert.Equal("two", results.List[0]);
  }

  [Fact]
  public async Task Remove_ByScopeAndListener()
  {
    await TestEnvironment.Reset();
    var scope = new object();
    WireListener<object?> first = (payload, id) => Task.FromResult<object?>(null);
    WireListener<object?> second = (payload, id) => Task.FromResult<object?>(null);
    await Wire.Add(scope, "RM", first);
    await Wire.Add(scope, "RM", second);

    Assert.True(await Wire.Remove(scope: scope));
    Assert.Empty(Wire.Get(signal: "RM"));
    Assert.False(await Wire.Remove(scope: scope));
  }

  [Fact]
  public async Task DuplicateWireRegistration_ThrowsWR1001()
  {
    await TestEnvironment.Reset();
    var wire = new Wire<object?>(new object(), "DUP", (payload, id) => Task.FromResult<object?>(null));
    Wire.Attach(wire);

    InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => Wire.Attach(wire));

    Assert.Contains("WR:1001", error.Message);
  }

  [Fact]
  public async Task DuplicateMiddleware_ThrowsWR2001()
  {
    await TestEnvironment.Reset();
    var middleware = new RecordingMiddleware();
    Wire.Middleware(middleware);

    InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => Wire.Middleware(middleware));

    Assert.Contains("WR:2001", error.Message);
  }

  [Fact]
  public async Task Get_AccumulatesCriteriaAndGetByWireId()
  {
    await TestEnvironment.Reset();
    var scope = new object();
    WireListener<object?> listener = (payload, id) => Task.FromResult<object?>(payload);
    IWire wire = await Wire.Add(scope, "GET", listener);

    IReadOnlyList<IWire> matches = Wire.Get("GET", scope, listener, wire.Id);

    Assert.Equal(4, matches.Count);
    Assert.Same(wire, Wire.GetByWireId(wire.Id));
    Assert.True(Wire.Has(wire: wire));
    Assert.Null(Wire.GetByWireId(-1));
  }
}
