using System.Threading.Tasks;

namespace WireNet;

/// <summary>A signal handler. Invoked with the payload and the wire id.</summary>
public delegate Task<object?> WireListener<T>(T? payload, int wireId);

/// <summary>A value producer: receives the previous value, returns the next one.</summary>
public delegate T? WireValueFunction<T>(T? previousValue);

/// <summary>Computes a WireData value on demand. Auto-locks the data.</summary>
public delegate T WireDataGetter<T>(WireData<T> that);

/// <summary>A subscriber to WireData changes.</summary>
public delegate Task WireDataListener<T>(T? value);

/// <summary>Reset notification hook used by the data container.</summary>
public delegate Task WireDataResetHandler(string key, object? previousValue);

/// <summary>Listener error notification hook used by the data container.</summary>
public delegate Task WireDataErrorHandler(object? error, string key, object? value);

/// <summary>Refresh strategy for WireData subscribers.</summary>
public enum WireDataListenersExecutionMode
{
  /// <summary>Await each listener in turn; continue after errors.</summary>
  Sequential,

  /// <summary>Run all listeners together; report every error individually.</summary>
  Parallel
}
