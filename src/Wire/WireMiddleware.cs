using System.Threading.Tasks;

namespace WireNet;

/// <summary>
/// Observes all Wire activity. Every hook has a no-op default so implementations override only
/// what they need; <see cref="OnReset"/> mirrors Dart's optional reset hook.
/// </summary>
public abstract class WireMiddleware
{
  public virtual Task OnAdd(IWire wire) => Task.CompletedTask;

  public virtual Task OnSend(string signal, object? payload = null, object? scope = null) => Task.CompletedTask;

  public virtual Task OnRemove(string signal, object? scope = null, object? listener = null) => Task.CompletedTask;

  public virtual Task OnData(string key, object? previousValue, object? nextValue) => Task.CompletedTask;

  public virtual Task OnDataError(object? error, string key, object? value) => Task.CompletedTask;

  public virtual Task OnReset(string key, object? previousValue) => Task.CompletedTask;
}
