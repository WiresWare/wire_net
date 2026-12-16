using WireNet;
using WireNet.Examples.Counter.Constants;

namespace WireNet.Examples.Counter.MVC.Model;

/// <summary>Seeds the data-container layer with the initial value supplied by the host.</summary>
public sealed class CounterModel
{
  public CounterModel(int initialValue)
  {
    Wire.Data<int>(CounterDataKeys.Count, initialValue);
  }
}
