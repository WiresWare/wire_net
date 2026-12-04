using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace WireNet;

/// <summary>Signal-to-wire registration and delivery.</summary>
internal sealed class WireCommunicateLayer
{
  private readonly Dictionary<int, IWire> _wireById = new Dictionary<int, IWire>();
  private readonly Dictionary<string, List<int>> _wireIdsBySignal =
    new Dictionary<string, List<int>>(StringComparer.Ordinal);

  public IWire Add(IWire wire)
  {
    int wireId = wire.Id;
    string signal = wire.Signal;
    if (_wireById.ContainsKey(wireId))
    {
      throw new InvalidOperationException(WireConstants.ErrorWireAlreadyRegistered + wireId);
    }
    _wireById[wireId] = wire;
    if (!_wireIdsBySignal.TryGetValue(signal, out List<int>? ids))
    {
      ids = new List<int>();
      _wireIdsBySignal[signal] = ids;
    }
    ids.Add(wireId);
    return wire;
  }

  public bool HasSignal(string signal) => _wireIdsBySignal.ContainsKey(signal);

  public bool HasWire(IWire wire) => _wireById.ContainsKey(wire.Id);

  public async Task<WireSendResults> Send(string signal, object? payload, object? scope)
  {
    var results = new List<object?>();
    if (HasSignal(signal))
    {
      int[] wireIds = _wireIdsBySignal[signal].ToArray();
      foreach (int wireId in wireIds)
      {
        if (!_wireById.ContainsKey(wireId)) continue;
        object? result = await TransferOnWire(wireId, payload, scope).ConfigureAwait(false);
        if (result != null) results.Add(result);
      }
    }
    return new WireSendResults(results, !HasSignal(signal));
  }

  private async Task<object?> TransferOnWire(int wireId, object? payload, object? scope)
  {
    if (!_wireById.TryGetValue(wireId, out IWire? wire)) return null;
    if (scope != null && !ReferenceEquals(wire.Scope, scope)) return null;
    try
    {
      if (wire.WithReplies)
      {
        if (wire.Replies == 1) RemoveWire(wire, clear: false);
        wire.Replies--;
      }

      object? result;
      try
      {
        result = await wire.Transfer(payload).ConfigureAwait(false);
      }
      catch (Exception error)
      {
        result = new WireSendError(
          WireConstants.ErrorDuringProcessingSend,
          new InvalidOperationException(error.ToString()));
      }

      if (!_wireById.ContainsKey(wireId)) wire.Clear();
      return result;
    }
    catch (Exception error)
    {
      return new WireSendError(
        WireConstants.ErrorDuringProcessingSend,
        new InvalidOperationException(error.ToString()));
    }
  }

  public Task<bool> Remove(string signal, object? scope = null, object? listener = null)
  {
    bool exists = HasSignal(signal);
    bool matched = false;
    if (exists)
    {
      var toRemove = new List<IWire>();
      if (_wireIdsBySignal.TryGetValue(signal, out List<int>? ids))
      {
        foreach (int wireId in ids)
        {
          if (!_wireById.TryGetValue(wireId, out IWire? wire)) continue;
          bool wrongScope = scope != null && !ReferenceEquals(wire.Scope, scope);
          bool wrongListener = listener != null && !wire.ListenerEquals(listener);
          if (wrongScope || wrongListener) continue;
          toRemove.Add(wire);
        }
      }
      matched = toRemove.Count > 0;
      foreach (IWire wire in toRemove) RemoveWire(wire);
    }
    return Task.FromResult(exists && matched);
  }

  public async Task Clear()
  {
    IWire[] wires = _wireById.Values.ToArray();
    foreach (IWire wire in wires) RemoveWire(wire);
    _wireById.Clear();
    _wireIdsBySignal.Clear();
    await Task.CompletedTask.ConfigureAwait(false);
  }

  public IReadOnlyList<IWire> GetBySignal(string signal)
  {
    if (!_wireIdsBySignal.TryGetValue(signal, out List<int>? ids)) return Array.Empty<IWire>();
    return ids.Select(id => _wireById.TryGetValue(id, out IWire? wire) ? wire : null)
      .Where(wire => wire != null)
      .Cast<IWire>()
      .ToList();
  }

  public IReadOnlyList<IWire> GetByScope(object scope)
  {
    return _wireById.Values.Where(wire => ReferenceEquals(wire.Scope, scope)).ToList();
  }

  public IReadOnlyList<IWire> GetByListener(object listener)
  {
    return _wireById.Values.Where(wire => wire.ListenerEquals(listener)).ToList();
  }

  public IWire? GetByWireId(int wireId) => _wireById.TryGetValue(wireId, out IWire? wire) ? wire : null;

  private bool RemoveWire(IWire wire, bool clear = true)
  {
    int wireId = wire.Id;
    string signal = wire.Signal;
    _wireById.Remove(wireId);
    if (!_wireIdsBySignal.TryGetValue(signal, out List<int>? ids)) return true;
    ids.Remove(wireId);
    bool noMoreSignals = ids.Count == 0;
    if (noMoreSignals) _wireIdsBySignal.Remove(signal);
    if (clear) wire.Clear();
    return noMoreSignals;
  }
}

/// <summary>Sequential middleware dispatch.</summary>
internal sealed class WireMiddlewaresLayer
{
  private readonly List<WireMiddleware> _items = new List<WireMiddleware>();

  public bool Has(WireMiddleware middleware)
  {
    foreach (WireMiddleware item in _items)
    {
      if (ReferenceEquals(item, middleware)) return true;
    }
    return false;
  }

  public void Add(WireMiddleware middleware) => _items.Add(middleware);

  public void Clear() => _items.Clear();

  public Task OnAdd(IWire wire) => Process(middleware => middleware.OnAdd(wire));

  public Task OnSend(string signal, object? payload, object? scope) =>
    Process(middleware => middleware.OnSend(signal, payload, scope));

  public Task OnRemove(string signal, object? scope, object? listener) =>
    Process(middleware => middleware.OnRemove(signal, scope, listener));

  public Task OnData(string key, object? previousValue, object? nextValue) =>
    Process(middleware => middleware.OnData(key, previousValue, nextValue));

  public Task OnDataError(object? error, string key, object? value) =>
    Process(middleware => middleware.OnDataError(error, key, value));

  public Task OnReset(string key, object? previousValue) =>
    Process(middleware => middleware.OnReset(key, previousValue));

  private async Task Process(Func<WireMiddleware, Task> action)
  {
    if (_items.Count == 0) return;
    foreach (WireMiddleware middleware in _items.ToArray())
    {
      await action(middleware).ConfigureAwait(false);
    }
  }
}

/// <summary>WireData instances keyed by string.</summary>
internal sealed class WireDataContainerLayer
{
  private readonly Dictionary<string, IWireData> _data = new Dictionary<string, IWireData>(StringComparer.Ordinal);

  public bool Has(string key) => _data.ContainsKey(key);

  public IWireData GetAny(string key) => _data[key];

  public WireData<T> Get<T>(string key) => (WireData<T>)_data[key];

  public WireData<T> Create<T>(string key, WireDataResetHandler onReset, WireDataErrorHandler onError)
  {
    var data = new WireData<T>(key, Remove, onReset, onError);
    _data[key] = data;
    return data;
  }

  public async Task Clear()
  {
    foreach (IWireData data in _data.Values.ToArray())
    {
      await data.Remove(clean: true).ConfigureAwait(false);
    }
    _data.Clear();
  }

  private void Remove(string key) => _data.Remove(key);
}
