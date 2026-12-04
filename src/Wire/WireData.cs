using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace WireNet;

/// <summary>Identity token used to protect a <see cref="WireData{T}"/> instance.</summary>
public class WireDataLockToken
{
  public bool Equal(WireDataLockToken token) => ReferenceEquals(this, token);
}

internal interface IWireData
{
  bool IsSet { get; }
  object? GetValue();
  Task ResetAsync();
  Task RemoveAsync(bool clean = false);
}

/// <summary>
/// An in-memory value addressed by a string key. Subscribers are snapshotted before each refresh.
/// </summary>
public sealed class WireData<T> : IWireData
{
  private static readonly object NoRefreshValue = new object();

  private readonly object _listenersGate = new object();
  private readonly object _queueGate = new object();
  private readonly List<WireDataListener<T?>> _listeners = new List<WireDataListener<T?>>();
  private readonly List<Task> _refreshQueue = new List<Task>();

  private WireDataResetHandler? _onReset;
  private WireDataErrorHandler? _onError;
  private Action<string>? _onRemove;
  private WireDataGetter<T>? _getter;
  private WireDataLockToken? _lockToken;
  private WireDataListenersExecutionMode? _executionMode;
  private T? _value;
  private bool _isSet;

  internal WireData(string key, Action<string>? onRemove, WireDataResetHandler? onReset, WireDataErrorHandler? onError)
  {
    Key = key;
    _onRemove = onRemove;
    _onReset = onReset;
    _onError = onError;
  }

  public string Key { get; }
  public bool IsSet => _isSet;
  public bool IsLocked => _lockToken != null;
  public bool IsGetter => _getter != null;

  public T? Value
  {
    get => IsGetter ? _getter!(this) : _value;
    set
    {
      Guardian();
      _value = value;
      _isSet = value != null;
      Task refresh = RefreshAsync(value);
      lock (_queueGate)
      {
        _refreshQueue.Add(refresh);
      }
      _ = refresh.ContinueWith(
        task =>
        {
          _ = task.Exception; // observe any fault
          lock (_queueGate)
          {
            _refreshQueue.Remove(task);
          }
        },
        TaskContinuationOptions.ExecuteSynchronously);
    }
  }

  public WireDataGetter<T> Getter
  {
    set => _getter = value;
  }

  object? IWireData.GetValue() => Value;

  public int NumberOfListeners
  {
    get
    {
      lock (_listenersGate)
      {
        return _listeners.Count;
      }
    }
  }

  public WireDataListenersExecutionMode ListenersExecutionMode
  {
    get => _executionMode ?? WireDataListenersExecutionMode.Sequential;
    set => _executionMode = value;
  }

  /// <summary>Lock writes to this data with an identity token.</summary>
  public bool Lock(WireDataLockToken token)
  {
    bool locked = !IsLocked || ReferenceEquals(_lockToken, token);
    if (locked) _lockToken = token;
    return locked;
  }

  /// <summary>Unlock writes when the supplied token owns the lock.</summary>
  public bool Unlock(WireDataLockToken token)
  {
    bool opened = (IsLocked && ReferenceEquals(_lockToken, token)) || !IsLocked;
    if (opened) _lockToken = null;
    return opened;
  }

  /// <summary>Notify subscribers with the stored value.</summary>
  public Task RefreshAsync() => RefreshInternalAsync(NoRefreshValue);

  /// <summary>Notify subscribers with an explicit value, including null.</summary>
  public Task RefreshAsync(object? value) => RefreshInternalAsync(value);

  public WireData<T> Subscribe(WireDataListener<T?> listener)
  {
    if (listener == null) throw new ArgumentNullException(nameof(listener));
    if (IsGetter) throw new InvalidOperationException(WireConstants.ErrorSubscribeToGetter);
    if (!HasListener(listener))
    {
      lock (_listenersGate)
      {
        _listeners.Add(listener);
      }
    }
    return this;
  }

  public async Task<WireData<T>> UnsubscribeAsync(WireDataListener<T?>? listener = null, bool immediate = false)
  {
    if (IsGetter) throw new InvalidOperationException(WireConstants.ErrorSubscribeToGetter);
    if (listener != null)
    {
      if (HasListener(listener))
      {
        Task[] pending;
        lock (_queueGate)
        {
          pending = _refreshQueue.ToArray();
        }
        if (pending.Length > 0 && !immediate)
        {
          await Task.WhenAll(pending).ConfigureAwait(false);
        }
        lock (_listenersGate)
        {
          for (int i = _listeners.Count - 1; i >= 0; i--)
          {
            if (ReferenceEquals(_listeners[i], listener)) _listeners.RemoveAt(i);
          }
        }
      }
    }
    else
    {
      lock (_listenersGate)
      {
        _listeners.Clear();
      }
    }
    return this;
  }

  public bool HasListener(WireDataListener<T?> listener)
  {
    lock (_listenersGate)
    {
      foreach (WireDataListener<T?> candidate in _listeners)
      {
        if (ReferenceEquals(candidate, listener)) return true;
      }
      return false;
    }
  }

  /// <summary>Clear the value, notify middleware, and refresh subscribers.</summary>
  public async Task ResetAsync()
  {
    Guardian();
    object? previousValue = _value;
    _value = default;
    _isSet = false;
    if (_onReset != null) await _onReset(Key, previousValue).ConfigureAwait(false);
    await RefreshAsync().ConfigureAwait(false);
  }

  /// <summary>Drop the lock, callbacks, and listeners and remove the instance from its container.</summary>
  public async Task RemoveAsync(bool clean = false)
  {
    if (!clean) Guardian();
    _lockToken = null;
    await ResetAsync().ConfigureAwait(false);
    lock (_queueGate)
    {
      _refreshQueue.Clear();
    }
    Action<string>? onRemove = _onRemove;
    _onRemove = null;
    _onReset = null;
    _onError = null;
    lock (_listenersGate)
    {
      _listeners.Clear();
    }
    onRemove?.Invoke(Key);
  }

  private async Task RefreshInternalAsync(object? optionalValue)
  {
    int count;
    lock (_listenersGate)
    {
      count = _listeners.Count;
    }
    if (count == 0) return;

    object? valueForListener = ReferenceEquals(optionalValue, NoRefreshValue) ? Value : optionalValue;
    WireDataListener<T?>[] listeners;
    lock (_listenersGate)
    {
      listeners = _listeners.ToArray();
    }

    if (ListenersExecutionMode == WireDataListenersExecutionMode.Parallel)
    {
      Task[] tasks = listeners.Select(listener => NotifyAsync(listener, valueForListener)).ToArray();
      await Task.WhenAll(tasks).ConfigureAwait(false);
    }
    else
    {
      foreach (WireDataListener<T?> listener in listeners)
      {
        await NotifyAsync(listener, valueForListener).ConfigureAwait(false);
      }
    }
  }

  private async Task NotifyAsync(WireDataListener<T?> listener, object? value)
  {
    if (!HasListener(listener)) return;
    T? typed = value is T concrete ? concrete : default;
    try
    {
      await listener(typed).ConfigureAwait(false);
    }
    catch (Exception error)
    {
      if (_onError != null) await _onError(error, Key, value).ConfigureAwait(false);
    }
  }

  private void Guardian()
  {
    if (IsLocked) throw new InvalidOperationException(IsGetter ? WireConstants.ErrorDataIsGetter : WireConstants.ErrorDataIsLocked);
  }
}
