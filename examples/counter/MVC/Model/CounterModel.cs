using WireNet;
using WireNet.Examples.Counter.Constants;
using WireNet.Examples.Counter.MVC.Model.Middleware;

namespace WireNet.Examples.Counter.MVC.Model;

/// <summary>Seeds the counter from storage, then starts observing changes.</summary>
public sealed class CounterModel
{
  public CounterModel()
  {
    var storage = new CounterStorageMiddleware();
    int initialValue = storage.GetInitialValue();

    // Register middleware after seeding so the initial value is not written back.
    Wire.Data<int>(CounterDataKeys.Count, initialValue);
    Wire.Middleware(storage);
  }
}
