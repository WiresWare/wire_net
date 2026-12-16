using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using WireNet;
using WireNet.Examples.Counter.Constants;
using WireNet.Examples.Counter.MVC.Model;

namespace WireNet.Examples.Counter.MVC.Controller;

/// <summary>
/// Binds signals to the model's handlers. It never knows whether a signal came from a console
/// key press, a desktop button, or an HTTP request.
/// </summary>
public sealed class CounterController
{
  private readonly object _scope = new object();
  private readonly CounterModel _model;

  public CounterController(CounterModel model)
  {
    _model = model ?? throw new ArgumentNullException(nameof(model));
  }

  public Task<IReadOnlyList<IWire>> Register()
  {
    var handlers = new Dictionary<string, WireListener<object?>>
    {
      [CounterSignalsKeys.Decrease] = _model.OnDecrease,
      [CounterSignalsKeys.Increase] = _model.OnIncrease,
    };
    return Wire.AddMany(_scope, handlers);
  }
}
