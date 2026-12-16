using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using WireNet;
using WireNet.Examples.Counter.Constants;
using WireNet.Examples.Counter.MVC.Model;

namespace WireNet.Examples.Counter.MVC.Controller;

/// <summary>
/// Owns the signal-processing decisions: which signals mean what, and whether an operation is
/// allowed to run. It never knows whether a signal came from a console key press, a desktop
/// button, or an HTTP request.
/// </summary>
public sealed class CounterController
{
  private readonly object _scope = new object();
  private readonly CounterModel _model;
  private readonly Func<double> _nextRandom;

  /// <param name="nextRandom">
  /// Seam for deterministic tests. The demo uses the shared random source, so roughly one
  /// in five increases fails, exactly like the Dart counter example.
  /// </param>
  public CounterController(CounterModel model, Func<double>? nextRandom = null)
  {
    _model = model ?? throw new ArgumentNullException(nameof(model));
    _nextRandom = nextRandom ?? (() => Random.Shared.NextDouble());
  }

  public Task<IReadOnlyList<IWire>> Register()
  {
    var handlers = new Dictionary<string, WireListener<object?>>
    {
      [CounterSignalsKeys.Decrease] = OnDecrease,
      [CounterSignalsKeys.Increase] = OnIncrease,
    };
    return Wire.AddMany(_scope, handlers);
  }

  private Task<object?> OnIncrease(object? payload, int wireId)
  {
    if (_nextRandom() > 0.8)
    {
      // A processing decision, not a model concern. Wire captures this into WireSendResults.
      throw new InvalidOperationException("Increase failed");
    }

    _model.Increase();
    return Task.FromResult<object?>(null);
  }

  private Task<object?> OnDecrease(object? payload, int wireId)
  {
    _model.Decrease();
    return Task.FromResult<object?>(null);
  }
}
