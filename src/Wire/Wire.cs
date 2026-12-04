using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace WireNet;

/// <summary>
/// A communication unit bound to a signal. It stays inert until attached with
/// <see cref="Wire.Attach"/> or <see cref="Wire.AddAsync{T}"/>.
/// </summary>
public sealed class Wire<T> : IWire
{
  private static int _index;

  private object? _scope;
  private WireListener<T>? _listener;
  private readonly string _signal;
  private readonly int _id;
  private int _replies;
  private bool _withReplies;

  public Wire(object scope, string signal, WireListener<T> listener, int replies = 0)
  {
    _scope = scope;
    _signal = signal;
    _listener = listener;
    _id = Interlocked.Increment(ref _index);
    Replies = replies;
  }

  public string Signal => _signal;
  public object? Scope => _scope;
  public WireListener<T>? Listener => _listener;
  public int Id => _id;

  public int Replies
  {
    get => _replies;
    set
    {
      _replies = value;
      _withReplies = value > 0;
    }
  }

  public bool WithReplies => _withReplies;

  public async Task<object?> TransferAsync(object? payload)
  {
    WireListener<T>? listener = _listener;
    if (listener == null) throw new InvalidOperationException(WireConstants.ErrorListenerIsNull);
    if (payload != null && !(payload is T)) return null;
    T? typed = payload is T concrete ? concrete : default;
    return await listener(typed, _id).ConfigureAwait(false);
  }

  public bool ListenerEqual(WireListener<T>? listener)
  {
    return listener != null && Delegate.Equals(_listener, listener);
  }

  bool IWire.ListenerEquals(object? listener)
  {
    if (listener == null) return false;
    if (ReferenceEquals(_listener, listener)) return true;
    return _listener is Delegate self && listener is Delegate other && self.Equals(other);
  }

  /// <summary>Release the scope and listener reference, keeping id and signal for diagnostics.</summary>
  public void Clear()
  {
    _scope = null;
    _listener = null;
  }
}

/// <summary>Static facade over the communication, middleware, and data layers.</summary>
public static class Wire
{
  private static readonly WireCommunicateLayer Communication = new WireCommunicateLayer();
  private static readonly WireDataContainerLayer Container = new WireDataContainerLayer();
  private static readonly WireMiddlewaresLayer Middlewares = new WireMiddlewaresLayer();

  /// <summary>Create a wire with an object payload, notify middleware, then attach it.</summary>
  public static Task<IWire> AddAsync(object scope, string signal, WireListener<object?> listener, int replies = 0) =>
    AddAsync<object?>(scope, signal, listener, replies);

  /// <summary>Create a wire, notify middleware, then attach it.</summary>
  public static async Task<IWire> AddAsync<T>(object scope, string signal, WireListener<T> listener, int replies = 0)
  {
    var wire = new Wire<T>(scope, signal, listener, replies);
    await Middlewares.OnAddAsync(wire).ConfigureAwait(false);
    Communication.Add(wire);
    return wire;
  }

  /// <summary>Register every signal in the map.</summary>
  public static async Task<IReadOnlyList<IWire>> AddManyAsync<T>(
    object scope,
    IEnumerable<KeyValuePair<string, WireListener<T>>> map)
  {
    var result = new List<IWire>();
    foreach (KeyValuePair<string, WireListener<T>> entry in map)
    {
      result.Add(await AddAsync(scope, entry.Key, entry.Value).ConfigureAwait(false));
    }
    return result;
  }

  public static void Attach(IWire wire) => Communication.Add(wire);

  public static Task<bool> DetachAsync(IWire wire) => RemoveAsync(wire.Signal, wire.Scope);

  public static bool Has(string? signal = null, IWire? wire = null)
  {
    if (signal != null) return Communication.HasSignal(signal);
    if (wire != null) return Communication.HasWire(wire);
    return false;
  }

  /// <summary>Notify middleware before delivery, then deliver to matching wires in order.</summary>
  public static async Task<WireSendResults> SendAsync(string signal, object? payload = null, object? scope = null)
  {
    await Middlewares.OnSendAsync(signal, payload, scope).ConfigureAwait(false);
    return await Communication.SendAsync(signal, payload, scope).ConfigureAwait(false);
  }

  /// <summary>Clear wires, then data, then optionally middleware. Wire ids are never reset.</summary>
  public static async Task PurgeAsync(bool withMiddleware = false)
  {
    await Communication.ClearAsync().ConfigureAwait(false);
    await Container.ClearAsync().ConfigureAwait(false);
    if (withMiddleware) Middlewares.Clear();
  }

  /// <summary>Remove wires matching all supplied filters (signal &gt; scope &gt; listener).</summary>
  public static async Task<bool> RemoveAsync(string? signal = null, object? scope = null, object? listener = null)
  {
    if (signal != null) return await RemoveAllBySignalAsync(signal, scope, listener).ConfigureAwait(false);
    if (scope != null)
    {
      bool removed = false;
      foreach (IWire wire in Communication.GetByScope(scope).ToArray())
      {
        if (await RemoveAllBySignalAsync(wire.Signal, scope, listener).ConfigureAwait(false)) removed = true;
      }
      return removed;
    }
    if (listener != null)
    {
      bool removed = false;
      foreach (IWire wire in Communication.GetByListener(listener).ToArray())
      {
        if (await RemoveAllBySignalAsync(wire.Signal, wire.Scope, listener).ConfigureAwait(false)) removed = true;
      }
      return removed;
    }
    return false;
  }

  private static async Task<bool> RemoveAllBySignalAsync(string signal, object? scope, object? listener)
  {
    bool existed = await Communication.RemoveAsync(signal, scope, listener).ConfigureAwait(false);
    if (existed) await Middlewares.OnRemoveAsync(signal, scope, listener).ConfigureAwait(false);
    return existed;
  }

  public static void Middleware(WireMiddleware value)
  {
    if (Middlewares.Has(value)) throw new InvalidOperationException(WireConstants.ErrorMiddlewareExists + value);
    Middlewares.Add(value);
  }

  /// <summary>Accumulate matches by signal, scope, listener, and wire id (no deduplication).</summary>
  public static IReadOnlyList<IWire> Get(string? signal = null, object? scope = null, object? listener = null, int? wireId = null)
  {
    var result = new List<IWire>();
    if (signal != null) result.AddRange(Communication.GetBySignal(signal));
    if (scope != null) result.AddRange(Communication.GetByScope(scope));
    if (listener != null) result.AddRange(Communication.GetByListener(listener));
    if (wireId.HasValue)
    {
      IWire? wire = Communication.GetByWireId(wireId.Value);
      if (wire != null) result.Add(wire);
    }
    return result;
  }

  public static IWire? GetByWireId(int wireId) => Communication.GetByWireId(wireId);

  internal static bool HasData(string key) => Container.Has(key);

  internal static bool IsDataSet(string key) => Container.Has(key) && Container.GetAny(key).IsSet;

  internal static Task DataResetAsync(string key) => Container.GetAny(key).ResetAsync();

  internal static Task DataRemoveAsync(string key) => Container.GetAny(key).RemoveAsync();

  internal static object? GetDataValue(string key) => Container.GetAny(key).GetValue();

  /// <summary>
  /// Get or create a WireData instance. A non-null <paramref name="value"/> updates it; a
  /// <see cref="WireValueFunction{T}"/> receives the previous value.
  /// </summary>
  public static WireData<T> Data<T>(string key, object? value = null, WireDataGetter<T>? getter = null)
  {
    WireData<T> data = Container.Has(key)
      ? Container.Get<T>(key)
      : Container.Create<T>(key, OnReset, OnDataError);

    if (getter != null)
    {
      data.Getter = getter;
      data.Lock(new WireDataLockToken());
    }

    if (value != null)
    {
      if (data.IsGetter) throw new InvalidOperationException(WireConstants.ErrorValueTogetherWithGetter);
      object? previousValue = data.IsSet ? data.Value : null;
      object? nextValue = value is WireValueFunction<T> producer
        ? producer(previousValue is T typed ? typed : default)
        : value;
      Notify(Middlewares.OnDataAsync(key, previousValue, nextValue));
      data.Value = nextValue is T typedNext ? typedNext : default;
    }
    return data;
  }

  /// <summary>Store an instance keyed by its runtime type and lock it.</summary>
  public static T Put<T>(T instance, WireDataLockToken? lockToken = null)
  {
    if (instance == null) throw new ArgumentNullException(nameof(instance));
    Type type = instance.GetType();
    string key = type.FullName ?? type.Name;
    WireData<T> data = Data<T>(key);
    if (data.IsSet && data.IsLocked) throw new InvalidOperationException(WireConstants.ErrorCantPutAlreadyExistingInstance);
    Data<T>(key, instance);
    data.Lock(lockToken ?? new WireDataLockToken());
    return instance;
  }

  /// <summary>Retrieve an instance stored by <see cref="Put{T}"/> using its static type.</summary>
  public static T Find<T>()
  {
    Type type = typeof(T);
    string key = type.FullName ?? type.Name;
    WireData<T> data = Data<T>(key);
    if (!data.IsSet) throw new InvalidOperationException(WireConstants.ErrorCantFindInstanceNull);
    return data.Value!;
  }

  private static Task OnReset(string key, object? previousValue) => Middlewares.OnResetAsync(key, previousValue);

  private static Task OnDataError(object? error, string key, object? value) => Middlewares.OnDataErrorAsync(error, key, value);

  /// <summary>Fire-and-forget notification matching Dart's un-awaited middleware calls.</summary>
  private static void Notify(Task task)
  {
    if (task.IsCompleted && !task.IsFaulted && !task.IsCanceled) return;
    _ = task.ContinueWith(
      completed => { _ = completed.Exception; },
      TaskContinuationOptions.ExecuteSynchronously | TaskContinuationOptions.OnlyOnFaulted);
  }
}
