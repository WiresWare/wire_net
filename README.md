# Wire Net

Communication and data-container layers for decoupled UI and business logic. This is the C#
implementation of Wire, ported from `wire_dart` 1.7.0 and aligned with the shared behavior
contract in [PARITY.md](PARITY.md) (also followed by `wire-ts` 1.4.0 and `wire_haxe` 1.0.0).

Wire is a small pub/sub "bus" plus an in-memory key/value container:

- **Communication layer** — string signals bound to handlers and scopes: `Add`,
  `AddMany`, `Send`, `Get`, `Remove`, `Detach`, `Purge`.
- **Data-container layer** — `WireData<T>` objects addressed by string keys: `Data<T>`,
  subscriptions, locks, getters, and reset/remove notifications.
- **Middleware** — observers of `OnAdd`, `OnSend`, `OnRemove`, `OnData`,
  `OnDataError`, and `OnReset`.
- **Utilities** — data-access, database, command, and readiness helpers.

The library targets **.NET Standard 2.0**, so the compiled assembly works on .NET Framework,
.NET Core, Mono, and Unity. It has **no NuGet dependencies**.

## Install

```sh
dotnet add package wire_net
```

Or use this checkout directly:

```sh
dotnet build Wire.slnx -c Release
```

## Quick start

```csharp
using System;
using System.Threading.Tasks;
using WireNet;

public class Example
{
  public async Task Run()
  {
    object scope = new object();

    await Wire.Add(scope, "GREET", (payload, id) =>
    {
      Console.WriteLine($"Hello, {payload} (wire {id})");
      return Task.FromResult<object?>(payload);
    });

    WireSendResults results = await Wire.Send("GREET", ".NET");
    Console.WriteLine(results.List[0]);                  // ".NET"
    Console.WriteLine(results.SignalHasNoSubscribers);   // False

    Wire.Data<int>("counter", 1).Subscribe(value =>
    {
      Console.WriteLine("counter = " + value);
      return Task.CompletedTask;
    });
    Wire.Data<int>("counter", (WireValueFunction<int>)(previous => previous + 1)); // notifies 2

    WireDataAccess access = new WireDataAccess();
    int counter = await access.Get<int>("counter"); // 2

    await Wire.Remove("GREET", scope);
  }
}
```

Register many signals at once:

```csharp
var map = new Dictionary<string, WireListener<object?>>
{
  ["START"] = (payload, id) => Task.FromResult<object?>("started"),
  ["STOP"]  = (payload, id) => Task.FromResult<object?>("stopped")
};
IReadOnlyList<IWire> wires = await Wire.AddMany(scope, map);
```

## API

### `Wire` (static facade)

| Method | Description |
|---|---|
| `Add(scope, signal, listener, replies = 0)` | Create a wire, notify `OnAdd`, then attach it. `replies = 0` means unlimited. |
| `AddMany(scope, map)` | Register every signal in an `IEnumerable<KeyValuePair<string, WireListener<T>>>`. |
| `Attach(wire)` / `Detach(wire)` | Add a wire, or remove by signal and scope. |
| `Has(signal)` / `Has(wire)` | Check whether a signal or wire is registered. |
| `Send(signal, payload = null, scope = null)` | Notify `OnSend`, deliver to matching wires, return `WireSendResults`. |
| `Remove(signal, scope, listener)` | Remove matching wires. Precedence: signal, then scope, then listener. |
| `Purge(withMiddleware = false)` | Clear wires, then data, then optionally middleware. Wire ids are never reset. |
| `Get(signal, scope, listener, wireId)` | Accumulate matches; criteria are concatenated, not deduplicated. |
| `GetByWireId(wireId)` | Canonical lookup by wire id; returns `null` when absent. |
| `Middleware(instance)` | Register middleware; duplicate instances throw `WR:2001`. |
| `Data<T>(key, value = null, getter = null)` | Get or create `WireData<T>`. A `WireValueFunction<T>` receives the previous value. |
| `Put<T>(instance, lockToken = null)` | Store a locked instance under its runtime type name. |
| `Find<T>()` | Retrieve an instance by its static type name; missing values throw `WR:4002`. |

### `WireData<T>`

| Member | Description |
|---|---|
| `Key`, `Value`, `IsSet` | Key, current value, and whether a non-null value has been set. |
| `IsLocked`, `IsGetter` | Lock/getter state. Getters are locked automatically. |
| `NumberOfListeners`, `ListenersExecutionMode` | Subscriber count and `Sequential` / `Parallel` mode. |
| `Lock(token)` / `Unlock(token)` | Identity-token based write protection. |
| `Subscribe(listener)` / `Unsubscribe(listener, immediate = false)` | Manage subscribers. Getter data rejects both. |
| `HasListener(listener)` | Whether a listener is subscribed. |
| `Refresh()` / `Refresh(value)` | Notify with the stored value, or with an explicit value including `null`. |
| `Reset()` | Clear the value, notify `OnReset`, and refresh subscribers. |
| `Remove(clean = false)` | Clear lock/callbacks/listeners and drop the instance from the container. |

Every value assignment triggers its own refresh, so rapid writes deliver every intermediate
value in order. Listeners are snapshotted before traversal; unsubscribing mid-refresh prevents a
pending invocation. A throwing listener is reported to `OnDataError` and does not stop the
others.

### Middleware

Derive from `WireMiddleware` and override the hooks you need:

```csharp
public sealed class Logger : WireMiddleware
{
  public override Task OnData(string key, object? previous, object? next)
  {
    Console.WriteLine($"{key}: {previous} -> {next}");
    return Task.CompletedTask;
  }
  // OnReset has a no-op default; override it to observe resets.
}

Wire.Middleware(new Logger());
```

### Utilities

| Type | Purpose |
|---|---|
| `WireDataAccess` | `Has`, `HasNot`, `Get<T>`, `GetMany`, `Update`, `Reset`, `Remove`. |
| `IWireDatabaseService` | `Init`, `Exist`, `Retrieve`, `Save`, `Delete` storage contract. |
| `IWireSerializer` | Host-supplied JSON bridge (`Serialize`, `Deserialize<T>`); no library dependency. |
| `WireDatabaseMixin` | Service-backed persistence: primitives as strings, objects via `IWireSerializer`. |
| `WireCommandWithData<T>` / `WireCommandWithRequiredData<T>` | Command helpers with `Execute` and `WhenReady`. |

## Error codes

| Code | Meaning |
|---|---|
| `WR:1001` | Wire already registered with that id. |
| `WR:2001` | Middleware already registered. |
| `WR:3000` | Listener is null. |
| `WR:3001` | `WireData` is locked. |
| `WR:3003` | `WireData` is a getter. |
| `WR:3004` | Value supplied together with a getter. |
| `WR:3005` | Subscribe/unsubscribe attempted on a getter. |
| `WR:3006` | A listener threw while sending a signal (captured in `WireSendError`). |
| `WR:4001` | Instance already stored; unlock first. |
| `WR:4002` | Requested instance is not set. |

Missing keys in `WireDataAccess.Get<T>` throw
`InvalidOperationException("Error: missing data on key - <key>")`.

## Differences from Dart / TypeScript

The behavior contract is shared, but C# idioms differ:

- **Naming** — PascalCase method names match Dart one-to-one: `add` → `Add`, `addMany` →
  `AddMany`, `getByWireId` → `GetByWireId`, `remove` → `Remove`. Asynchrony is shown by the
  `Task`/`Task<T>` return type and IDE hints, not by the method name.
- **Type model** — generics (`Wire<T>`, `WireData<T>`) plus the non-generic `IWire` view used by
  middleware and lookups. Dart mixins are represented by concrete base classes, since C# has
  single inheritance.
- **Nullability** — `IsSet` is tracked explicitly so value types such as `WireData<int>` behave
  like Dart's nullable `T?`.
- **Parallel refresh** — `Task.WhenAll` instead of `Future.wait` / `Promise.allSettled`.
- **Error class** — `InvalidOperationException` (message text identical to Dart's exceptions).
- **Type-name keying** — `Put<T>` uses `instance.GetType().FullName`; `Find<T>` uses
  `typeof(T).FullName`. A subclass stored with `Put` must be retrieved by the same static type.
- **Scope and token identity** — `ReferenceEquals`, matching Dart's object identity semantics.
- **JSON** — no dependency: the host injects `IWireSerializer` into `WireDatabaseMixin`.
- **Debug logging** — none, matching the published TypeScript bundle.
- **Viewer middleware** — absent; `wire_viewer` is in development in the other libraries.

## Unity and Mono

- Reference `WireNet.dll` (or the NuGet package) from a project targeting .NET Standard 2.0.
  Unity 2021+ and Mono both consume that assembly.
- The library never calls Unity APIs and never depends on a Unity synchronization context. UI
  updates from listeners must be marshalled to the Unity main thread by the host application.
- No JSON package is required by the library itself. Implement `IWireSerializer` with whichever
  JSON library the project already uses (for example `Newtonsoft.Json`).
- Static `Wire` state lives for the lifetime of the application domain; call
  `Wire.Purge(true)` between scenes or tests that need isolation.

## Build and test

```sh
# Build the .NET Standard 2.0 library and the test project
dotnet build Wire.slnx -c Release

# Run the xUnit suite
dotnet test Wire.slnx -c Release

# Produce the NuGet package
dotnet pack src/Wire/Wire.csproj -c Release
```

The suite covers registration, results and errors, replies and the re-entrant-send race, purge,
data access, locks and getters, subscriptions and error handling, intermediate values, execution
modes, reset/remove notifications, and all utility helpers.

## Publish

Publishing to NuGet is intentionally manual:

```sh
dotnet nuget push src/Wire/bin/Release/wire_net.1.0.0.nupkg --source https://api.nuget.org/v3/index.json
```

## Examples

[`examples/counter`](examples/counter/README.md) shows one shared controller/model/middleware
codebase driving three different views — console, Avalonia desktop, and a browser — with the
views talking to Wire directly via signals and data subscriptions. The shared controller also
fails roughly one in five `Increase` signals, and each view renders that error in its own way.

## Related implementations

- [wire_dart](https://github.com/WiresWare/wire_dart) — canonical reference
- [wire_ts](https://github.com/WiresWare/wire_ts)
- [wire_haxe](https://github.com/WiresWare/wire_haxe)
