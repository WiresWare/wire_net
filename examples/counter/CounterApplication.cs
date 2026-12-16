using System;
using System.Threading.Tasks;
using WireNet;
using WireNet.Examples.Counter.MVC.Controller;
using WireNet.Examples.Counter.MVC.Model;
using WireNet.Examples.Counter.MVC.Model.Middleware;

namespace WireNet.Examples.Counter;

/// <summary>
/// The only shared bootstrap. It wires up persistence and the business logic; after this
/// call every view talks to Wire directly, without importing the controller or the model.
/// </summary>
public static class CounterApplication
{
  public static async Task InitializeAsync(Func<double>? nextRandom = null)
  {
    var storage = new CounterStorageMiddleware();
    int initialValue = storage.GetInitialValue();

    // Register middleware after seeding so the initial value is not written back.
    _ = new CounterModel(initialValue);
    Wire.Middleware(storage);

    await new CounterController(nextRandom).Register();
    Console.WriteLine("> CounterApplication Ready");
  }
}
