using System.Threading.Tasks;

namespace WireNet;

/// <summary>
/// Observes all Wire activity. Every hook has a no-op default so implementations override only
/// what they need; <see cref="OnResetAsync"/> mirrors Dart's optional reset hook.
/// </summary>
public abstract class WireMiddleware
{
  public virtual Task OnAddAsync(IWire wire) => Task.CompletedTask;

  public virtual Task OnSendAsync(string signal, object? payload = null, object? scope = null) => Task.CompletedTask;

  public virtual Task OnRemoveAsync(string signal, object? scope = null, object? listener = null) => Task.CompletedTask;

  public virtual Task OnDataAsync(string key, object? previousValue, object? nextValue) => Task.CompletedTask;

  public virtual Task OnDataErrorAsync(object? error, string key, object? value) => Task.CompletedTask;

  public virtual Task OnResetAsync(string key, object? previousValue) => Task.CompletedTask;
}
