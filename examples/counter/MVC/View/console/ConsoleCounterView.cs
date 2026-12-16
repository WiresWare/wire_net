using System;
using System.Threading.Tasks;
using WireNet;
using WireNet.Examples.Counter.Constants;

namespace WireNet.Examples.Counter.MVC.View.ConsoleApp;

/// <summary>
/// A view that knows only Wire APIs: it sends signals and subscribes to data. All decisions
/// about the counter live in the controller.
/// </summary>
public static class ConsoleCounterView
{
  public static async Task RunAsync(string[] args)
  {
    bool demo = Array.Exists(args, arg => arg == "--demo");
    if (!demo)
    {
      Wire.Data<int>(CounterDataKeys.Count).Subscribe(value =>
      {
        Render(value);
        return Task.CompletedTask;
      });
    }

    Render(CurrentCount());
    if (demo)
    {
      await RunDemoAsync();
      return;
    }

    Console.WriteLine("Up/Down or +/- to change the count, Q or Esc to quit.");
    while (true)
    {
        ConsoleKey key = Console.ReadKey(intercept: true).Key;
        if (key is ConsoleKey.Q or ConsoleKey.Escape) return;
        if (key is ConsoleKey.UpArrow or ConsoleKey.Add or ConsoleKey.OemPlus)
        {
          await SendAsync(CounterSignalsKeys.Increase);
        }
        else if (key is ConsoleKey.DownArrow or ConsoleKey.Subtract or ConsoleKey.OemMinus)
        {
          await SendAsync(CounterSignalsKeys.Decrease);
        }
    }
  }

  private static async Task RunDemoAsync()
  {
    for (int i = 0; i < 3; i++)
    {
      await SendAsync(CounterSignalsKeys.Increase);
      Console.WriteLine($"Count = {CurrentCount()}");
    }
    for (int i = 0; i < 2; i++)
    {
      await SendAsync(CounterSignalsKeys.Decrease);
      Console.WriteLine($"Count = {CurrentCount()}");
    }

    // The controller fails about one increase in five; keep going until one is reported.
    for (int i = 0; i < 25; i++)
    {
      WireSendResults results = await SendAsync(CounterSignalsKeys.Increase);
      if (results.HasError) break;
    }
    Console.WriteLine($"Final count = {CurrentCount()}");
  }

  private static async Task<WireSendResults> SendAsync(string signal)
  {
    WireSendResults results = await Wire.Send(signal);
    if (results.HasError) ShowError(results);
    return results;
  }

  private static void Render(int count) => Console.WriteLine($"Count = {count}");

  private static void ShowError(WireSendResults results)
  {
    string message = CounterErrorFormatter.Format(results);
    if (message.Length == 0) return;

    ConsoleColor previous = Console.ForegroundColor;
    Console.ForegroundColor = ConsoleColor.Red;
    foreach (string line in message.Split('\n'))
    {
      Console.WriteLine($"  ✗ {line.Trim()}");
    }
    Console.ForegroundColor = previous;
  }

  private static int CurrentCount() => Wire.Data<int>(CounterDataKeys.Count).Value;
}
