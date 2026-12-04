using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace WireNet;

/// <summary>Helpers for reading and updating WireData by key.</summary>
public interface IWireDataAccess
{
  bool Has(string key);
  bool HasNot(string key);
  Task<T?> GetAsync<T>(string key);
  Task<IReadOnlyDictionary<string, object?>> GetManyAsync(IEnumerable<string> keys);
  void Update<T>(string key, T? data = default, bool refresh = true);
  void Reset(string key);
  Task RemoveAsync(string key);
}

/// <summary>Default <see cref="IWireDataAccess"/> implementation backed by <see cref="Wire.Data{T}"/>.</summary>
public sealed class WireDataAccess : IWireDataAccess
{
  public bool Has(string key) => Wire.IsDataSet(key);

  public bool HasNot(string key) => !Has(key);

  public Task<T?> GetAsync<T>(string key)
  {
    if (!Has(key))
    {
      return Task.FromException<T?>(new InvalidOperationException(WireConstants.ErrorMissingData + key));
    }
    object? value = Wire.GetDataValue(key);
    return Task.FromResult(value is T typed ? typed : default);
  }

  public async Task<IReadOnlyDictionary<string, object?>> GetManyAsync(IEnumerable<string> keys)
  {
    string[] array = keys.ToArray();
    Task<object?>[] tasks = array.Select(GetValueAsync).ToArray();
    object?[] values = await Task.WhenAll(tasks).ConfigureAwait(false);
    var result = new Dictionary<string, object?>();
    for (int i = 0; i < array.Length; i++) result[array[i]] = values[i];
    return result;
  }

  public void Update<T>(string key, T? data = default, bool refresh = true)
  {
    if (data != null) Wire.Data<T>(key, data);
    else if (refresh) FireAndForget(Wire.Data<T>(key).RefreshAsync(null));
  }

  public void Reset(string key)
  {
    if (Has(key)) FireAndForget(Wire.DataResetAsync(key));
  }

  public async Task RemoveAsync(string key)
  {
    if (Has(key)) await Wire.DataRemoveAsync(key).ConfigureAwait(false);
  }

  private static Task<object?> GetValueAsync(string key)
  {
    if (!Wire.HasData(key))
    {
      return Task.FromException<object?>(new InvalidOperationException(WireConstants.ErrorMissingData + key));
    }
    return Task.FromResult(Wire.GetDataValue(key));
  }

  private static void FireAndForget(Task task)
  {
    if (task.IsCompleted && !task.IsFaulted && !task.IsCanceled) return;
    _ = task.ContinueWith(
      completed => { _ = completed.Exception; },
      TaskContinuationOptions.ExecuteSynchronously | TaskContinuationOptions.OnlyOnFaulted);
  }
}

/// <summary>Asynchronous persistence contract. Values are stored as strings.</summary>
public interface IWireDatabaseService
{
  Task<bool> Init(string? key = null);
  Task<bool> Exist(string key);
  Task<object?> Retrieve(string key);
  Task Save(string key, object? data);
  Task Delete(string key);
}

/// <summary>
/// JSON bridge injected by the host. Keeps the library dependency-free so it can be dropped
/// straight into Unity or Mono projects; consumers choose their own JSON implementation.
/// </summary>
public interface IWireSerializer
{
  string Serialize(object? value);
  T? Deserialize<T>(string json);
}

/// <summary>Service-backed persistence: primitives as strings, objects via the injected serializer.</summary>
public class WireDatabaseMixin
{
  private readonly IWireDatabaseService _databaseService;
  private readonly IWireSerializer _serializer;

  public WireDatabaseMixin(IWireDatabaseService databaseService, IWireSerializer serializer)
  {
    _databaseService = databaseService ?? throw new ArgumentNullException(nameof(databaseService));
    _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
  }

  public IWireDatabaseService DatabaseService => _databaseService;

  public Task<bool> ExistAsync(string key) => _databaseService.Exist(key);

  public Task<object?> RetrieveAsync(string key) => _databaseService.Retrieve(key);

  public async Task<T?> RetrieveAsync<T>(string key)
  {
    object? raw = await _databaseService.Retrieve(key).ConfigureAwait(false);
    if (raw == null) return default;
    if (raw is T typed) return typed;
    return _serializer.Deserialize<T>(raw.ToString()!);
  }

  public async Task PersistAsync(string key, object? value)
  {
    try
    {
      if (value == null)
      {
        await DeleteAsync(key).ConfigureAwait(false);
        return;
      }
      string payload = IsPrimitive(value) ? value.ToString()! : _serializer.Serialize(value);
      await _databaseService.Save(key, payload).ConfigureAwait(false);
    }
    catch
    {
      // Persistence failures are swallowed, matching wire_dart's mixin behavior.
    }
  }

  public async Task DeleteAsync(string key)
  {
    if (await ExistAsync(key).ConfigureAwait(false)) await _databaseService.Delete(key).ConfigureAwait(false);
  }

  public static bool IsPrimitive(object? value)
  {
    return value == null
      || value is string
      || value is bool
      || value is char
      || value is byte
      || value is sbyte
      || value is short
      || value is ushort
      || value is int
      || value is uint
      || value is long
      || value is ulong
      || value is float
      || value is double
      || value is decimal;
  }
}

/// <summary>Command pattern entry point.</summary>
public interface IWireCommand<T>
{
  Task<T?> ExecuteAsync();
}

/// <summary>Command base class with data-access helpers.</summary>
public abstract class WireCommandWithData<T> : IWireCommand<T>
{
  private readonly WireDataAccess _data = new WireDataAccess();

  protected WireDataAccess Data => _data;

  public abstract Task<T?> ExecuteAsync();
}

/// <summary>Command that exposes readiness for a set of required data keys.</summary>
public abstract class WireCommandWithRequiredData<T> : WireCommandWithData<T>
{
  protected WireCommandWithRequiredData(IEnumerable<string>? requiredDataKeys = null)
  {
    string[] keys = requiredDataKeys?.ToArray() ?? Array.Empty<string>();
    WhenReady = keys.Length == 0
      ? Task.FromResult<IReadOnlyDictionary<string, object?>>(new Dictionary<string, object?>())
      : Data.GetManyAsync(keys);
  }

  public Task<IReadOnlyDictionary<string, object?>> WhenReady { get; }
}
