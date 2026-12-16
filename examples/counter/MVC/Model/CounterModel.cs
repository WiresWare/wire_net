using WireNet;
using WireNet.Examples.Counter.Constants;

namespace WireNet.Examples.Counter.MVC.Model;

/// <summary>
/// Owns the counter value and exposes simple operations on it. It makes no decisions about
/// when or whether an operation should run — that belongs to the controller.
/// </summary>
public sealed class CounterModel
{
  public CounterModel(int initialValue)
  {
    Wire.Data<int>(CounterDataKeys.Count, initialValue);
  }

  public void Increase()
  {
    Wire.Data<int>(
      CounterDataKeys.Count,
      (WireValueFunction<int>)(previous => previous + 1));
  }

  public void Decrease()
  {
    Wire.Data<int>(
      CounterDataKeys.Count,
      (WireValueFunction<int>)(previous => previous > 0 ? previous - 1 : 0));
  }
}
