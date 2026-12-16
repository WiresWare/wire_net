using System;
using System.Threading.Tasks;
using WireNet.Examples.Counter.MVC.Controller;
using WireNet.Examples.Counter.MVC.Model;

namespace WireNet.Examples.Counter;

/// <summary>
/// The only shared bootstrap. After this call every view talks to Wire directly: it sends
/// signals and subscribes to data, without importing the controller or the model.
/// </summary>
public static class CounterApplication
{
  public static async Task InitializeAsync(Func<double>? nextRandom = null)
  {
    _ = new CounterModel();
    await new CounterController(nextRandom).Register();
    Console.WriteLine("> CounterApplication Ready");
  }
}
