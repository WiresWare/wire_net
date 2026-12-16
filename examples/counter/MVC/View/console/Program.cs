using System;
using System.Threading.Tasks;
using WireNet;
using WireNet.Examples.Counter;
using WireNet.Examples.Counter.MVC.Model.Middleware;

namespace WireNet.Examples.Counter.MVC.View.ConsoleApp;

public static class Program
{
  public static async Task Main(string[] args)
  {
    if (Array.Exists(args, arg => arg == "--reset")) CounterStorageMiddleware.Reset();

    await CounterApplication.InitializeAsync();
    await ConsoleCounterView.RunAsync(args);
    await Wire.Purge(true);
  }
}
