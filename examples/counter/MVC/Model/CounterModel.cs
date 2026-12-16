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

  public void Increase() => ChangeCount(previous => previous + 1);

  public void Decrease() => ChangeCount(previous => previous > 0 ? previous - 1 : 0);

  /// <summary>The single authoritative way this model mutates the count.</summary>
  private static void ChangeCount(WireValueFunction<int> change) =>
    Wire.Data<int>(CounterDataKeys.Count, change);
}
