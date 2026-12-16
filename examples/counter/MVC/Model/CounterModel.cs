using System;
using System.Threading.Tasks;
using WireNet;
using WireNet.Examples.Counter.Constants;

namespace WireNet.Examples.Counter.MVC.Model;

/// <summary>
/// Owns the counter data and the state changes caused by signals. The controller only binds
/// signals to these handlers; no UI concerns are involved.
/// </summary>
public sealed class CounterModel
{
  private readonly Func<double> _nextRandom;

  /// <param name="nextRandom">
  /// Seam for deterministic tests. The demo uses the shared random source, so roughly one
  /// in five increases fails, exactly like the Dart counter example.
  /// </param>
  public CounterModel(int initialValue, Func<double>? nextRandom = null)
  {
    _nextRandom = nextRandom ?? (() => Random.Shared.NextDouble());
    Wire.Data<int>(CounterDataKeys.Count, initialValue);
  }

  public Task<object?> OnIncrease(object? payload, int wireId)
  {
    if (_nextRandom() > 0.8)
    {
      // Wire captures listener exceptions into WireSendResults, so views can show them.
      throw new InvalidOperationException("Increase failed");
    }

    Wire.Data<int>(
      CounterDataKeys.Count,
      (WireValueFunction<int>)(previous => previous + 1));
    return Task.FromResult<object?>(null);
  }

  public Task<object?> OnDecrease(object? payload, int wireId)
  {
    Wire.Data<int>(
      CounterDataKeys.Count,
      (WireValueFunction<int>)(previous => previous > 0 ? previous - 1 : 0));
    return Task.FromResult<object?>(null);
  }
}
