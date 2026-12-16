using System;
using System.IO;
using System.Threading.Tasks;
using WireNet;
using WireNet.Examples.Counter.Constants;

namespace WireNet.Examples.Counter.Mvc.Model.Middleware;

/// <summary>
/// File-backed replacement for the Dart example's localStorage middleware. The path is based
/// on LocalApplicationData so it works unchanged on Windows, Linux, and macOS.
/// </summary>
public sealed class CounterStorageMiddleware : WireMiddleware
{
  private static readonly string DirectoryPath = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
    "WireNet",
    "Counter");
  private static readonly string StoragePath = Path.Combine(DirectoryPath, "count.txt");

  public int GetInitialValue()
  {
    return File.Exists(StoragePath) && int.TryParse(File.ReadAllText(StoragePath), out int value)
      ? value
      : 0;
  }

  /// <summary>Remove the persisted value. Useful for demos and tests.</summary>
  public static void Reset()
  {
    if (File.Exists(StoragePath)) File.Delete(StoragePath);
  }

  public override Task OnAdd(IWire wire)
  {
    Console.WriteLine($"> CounterMiddleware -> OnAdd: signal = {wire.Signal} | scope = {wire.Scope}");
    return Task.CompletedTask;
  }

  public override Task OnData(string key, object? previousValue, object? nextValue)
  {
    Console.WriteLine($"> CounterMiddleware -> OnData - key: {key} = {nextValue} ({previousValue})");
    if (key != CounterDataKeys.Count) return Task.CompletedTask;

    if (nextValue != null)
    {
      Directory.CreateDirectory(DirectoryPath);
      File.WriteAllText(StoragePath, nextValue.ToString()!);
    }
    else if (File.Exists(StoragePath))
    {
      File.Delete(StoragePath);
    }
    return Task.CompletedTask;
  }

  public override Task OnRemove(string signal, object? scope = null, object? listener = null)
  {
    Console.WriteLine($"> CounterMiddleware -> OnRemove: signal = {signal} | {scope} | {listener}");
    return Task.CompletedTask;
  }

  public override Task OnSend(string signal, object? payload = null, object? scope = null)
  {
    Console.WriteLine($"> CounterMiddleware -> OnSend: signal = {signal} | data = {payload} | scope = {scope}");
    return Task.CompletedTask;
  }

  public override Task OnDataError(object? error, string key, object? value)
  {
    Console.WriteLine($"> CounterMiddleware -> OnDataError: key = {key} | value = {value}");
    return Task.CompletedTask;
  }

  public override Task OnReset(string key, object? previousValue)
  {
    Console.WriteLine($"> CounterMiddleware -> OnReset: key = {key} | value = {previousValue}");
    return Task.CompletedTask;
  }
}
