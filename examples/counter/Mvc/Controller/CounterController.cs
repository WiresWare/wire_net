using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using WireNet;
using WireNet.Examples.Counter.Constants;

namespace WireNet.Examples.Counter.Mvc.Controller;

/// <summary>
/// Owns all decisions about the counter. It listens on signals and writes data; it never
/// knows whether the caller is a console key press, a desktop button, or an HTTP request.
/// </summary>
public sealed class CounterController
{
  private readonly object _scope = new object();
  private readonly Func<double> _nextRandom;

  /// <param name="nextRandom">
  /// Seam for deterministic tests. The demo uses the shared random source, so roughly one
  /// in five increases fails, exactly like the Dart counter example.
  /// </param>
  public CounterController(Func<double>? nextRandom = null)
  {
    _nextRandom = nextRandom ?? (() => Random.Shared.NextDouble());
  }

  public Task<IReadOnlyList<IWire>> Register()
  {
    var handlers = new Dictionary<string, WireListener<object?>>
    {
      [CounterSignalsKeys.Decrease] = (_, wireId) => OnDecrease(wireId),
      [CounterSignalsKeys.Increase] = (_, wireId) => OnIncrease(wireId),
    };
    return Wire.AddMany(_scope, handlers);
  }

  private Task<object?> OnIncrease(int wireId)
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

  private Task<object?> OnDecrease(int wireId)
  {
    Wire.Data<int>(
      CounterDataKeys.Count,
      (WireValueFunction<int>)(previous => previous > 0 ? previous - 1 : 0));
    return Task.FromResult<object?>(null);
  }
}
