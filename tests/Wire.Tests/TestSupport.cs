using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using WireNet;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace WireNet.Tests;

internal static class TestEnvironment
{
  public static async Task ResetAsync() => await Wire.PurgeAsync(true).ConfigureAwait(false);
}

internal sealed class RecordingMiddleware : WireMiddleware
{
  public List<string> Calls { get; } = new List<string>();
  public List<(string Signal, object? Payload, object? Scope)> Sends { get; } = new();
  public List<(string Signal, object? Scope)> Removes { get; } = new();
  public List<(string Key, object? Previous, object? Next)> Data { get; } = new();
  public List<(object? Error, string Key, object? Value)> Errors { get; } = new();
  public List<(string Key, object? Previous)> Resets { get; } = new();

  public override Task OnAddAsync(IWire wire)
  {
    Calls.Add("add");
    return Task.CompletedTask;
  }

  public override Task OnSendAsync(string signal, object? payload, object? scope)
  {
    Calls.Add("send");
    Sends.Add((signal, payload, scope));
    return Task.CompletedTask;
  }

  public override Task OnRemoveAsync(string signal, object? scope, object? listener)
  {
    Calls.Add("remove");
    Removes.Add((signal, scope));
    return Task.CompletedTask;
  }

  public override Task OnDataAsync(string key, object? previousValue, object? nextValue)
  {
    Calls.Add("data");
    Data.Add((key, previousValue, nextValue));
    return Task.CompletedTask;
  }

  public override Task OnDataErrorAsync(object? error, string key, object? value)
  {
    Calls.Add("dataError");
    Errors.Add((error, key, value));
    return Task.CompletedTask;
  }

  public override Task OnResetAsync(string key, object? previousValue)
  {
    Calls.Add("reset");
    Resets.Add((key, previousValue));
    return Task.CompletedTask;
  }
}

internal sealed class InMemoryDatabaseService : IWireDatabaseService
{
  private readonly Dictionary<string, object?> _store = new Dictionary<string, object?>();

  public int Count => _store.Count;

  public Task<bool> Init(string? key = null) => Task.FromResult(true);

  public Task<bool> Exist(string key) => Task.FromResult(_store.ContainsKey(key));

  public Task<object?> Retrieve(string key) =>
    Task.FromResult(_store.TryGetValue(key, out object? value) ? value : null);

  public Task Save(string key, object? data)
  {
    _store[key] = data;
    return Task.CompletedTask;
  }

  public Task Delete(string key)
  {
    _store.Remove(key);
    return Task.CompletedTask;
  }
}

internal sealed class JsonSerializerAdapter : IWireSerializer
{
  public string Serialize(object? value) => JsonSerializer.Serialize(value);

  public T? Deserialize<T>(string json) => JsonSerializer.Deserialize<T>(json);
}

internal sealed class SampleEntity
{
  public int Id { get; set; }
  public string? Name { get; set; }
}
