# Wire counter example

One codebase, three views. Everything lives under `MVC/`: the model provides simple
`Increase()` / `Decrease()` operations on the counter value, the controller owns the signal
processing decisions, and each view under `MVC/View/` renders the same counter in a different
way.

```text
.
├── Counter.Core.csproj          # shared business logic (no UI dependencies)
├── CounterApplication.cs        # bootstrap: storage middleware + model + controller
├── Constants/                   # signal and data keys
└── MVC/
    ├── Controller/              # signal decisions (incl. randomness)
    ├── Model/                   # simple Increase() / Decrease() operations
    └── View/
        ├── console/             # .NET console app
        ├── gui/                 # Avalonia desktop app (+ headless tests)
        └── web/                 # ASP.NET app served to a browser
```

## Decoupling

The views import only `Wire` APIs and the shared key constants. They never import the
controller or the model:

```mermaid
flowchart LR
  View["View<br/>console · GUI · web"]
  Bus["Wire signal bus"]
  Controller["CounterController<br/>decisions + random failure"]
  Model["CounterModel<br/>Increase() / Decrease()"]
  Data[("WireData&lt;int&gt;<br/>DATA_KEY__COUNT")]
  Storage["CounterStorageMiddleware<br/>OnData → file"]

  View -- "Wire.Send(SIGNAL_*)" --> Bus
  Bus -- "delivers to listener" --> Controller
  Controller -- "calls" --> Model
  Model -- "Wire.Data(key, change)" --> Data
  Data -- "Subscribe → render count" --> View
  Data -- "OnData" --> Storage
  Controller -. "failure → WireSendResults.HasError" .-> View
```

The controller owns the signal-processing rules, including the random failure described below.
The model has no say in whether an operation runs: it just applies `Increase()` or `Decrease()`
when the controller asks it to. The storage middleware is injected by `CounterApplication`, so
a different host can replace file persistence with another observer of `OnData`.

## Random signal failures

`CounterController.OnIncrease` deliberately throws on roughly one in five `Increase` signals —
the same 20% failure rate as the Dart counter example. The throw happens **before** any data write, so
the count is unchanged. `Wire.Send` captures the exception in `WireSendResults.HasError` /
`ErrorsString`, and each view renders it in its own way:

| View | What you see |
|---|---|
| Console | A red `✗ Increase failed — the count was not changed. Try again.` line. `--demo` keeps increasing until one fails so the error path is visible. |
| Desktop GUI | A red error callout under the buttons; it clears on the next successful signal. |
| Web | A red callout under the buttons, returned by `POST /api/increase` and cleared on the next success. |

All three views display `CounterErrorFormatter.Format(...)` rather than Wire's raw diagnostic
text, which includes the full exception stack. The console prefixes it with a red `✗`, the GUI
shows it in a red callout, and the web view styles it as a bordered callout. Network failures in
the browser are formatted separately in `counter.js`.

Failures are random by default, including in the web view: the server runs the same controller,
so its `POST /api/increase` also fails about one time in five and reports the error in the JSON
response. Pass a random source to `CounterApplication.InitializeAsync(nextRandom)` to make the
behavior deterministic — the headless GUI tests use `() => 0.99` to force a failure and
`() => 0.0` to force success.

The counter value is persisted to `LocalApplicationData/WireNet/Counter/count.txt`, so it
survives restarts on both Windows and Unix. Remove that file (or pass `--reset` to the
console view) to start over. `Wire` is process-global static state, so run one view at a time.

## Run

Requires the .NET 10 SDK. From this folder:

```sh
dotnet build Counter.slnx -c Release
dotnet test  Counter.slnx -c Release
```

### Console (Windows and Unix)

```sh
dotnet run --project MVC/View/console/Counter.Console.csproj
```

Up/Down arrows or `+`/`-` change the value; `Q` or `Esc` quits. `--demo` runs a scripted
sequence and exits, and `--reset` clears the persisted value first:

```sh
dotnet run --project MVC/View/console/Counter.Console.csproj -- --reset --demo
```

### Desktop GUI (Windows and Unix)

```sh
dotnet run --project MVC/View/gui/Counter.Gui.csproj
```

The window has Increase/Decrease buttons, the current count, and an error label. The view
marshals `WireData` notifications onto the Avalonia UI thread with `Dispatcher.UIThread`.
Headless tests drive the real window without a display and are part of `dotnet test`.

### Web (Windows and Unix)

```sh
dotnet run --project MVC/View/web/Counter.Web.csproj
```

Open `http://localhost:5000`. The page posts to `/api/increase` and `/api/decrease`, reads
`/api/count`, and receives pushed values from `/api/events` (server-sent events backed by one
`WireData` subscription). Both buttons are disabled while a request is in flight and re-enabled
in `finally`, matching the Dart button's `whenComplete` behavior. Styles are inline so this
example adds no CSS files to the repo.

## Notes

- The shared core targets `net10.0` and references `src/Wire/Wire.csproj` only. Avalonia and
  ASP.NET dependencies belong exclusively to their view projects.
- This solution is separate from the repository's root `Wire.slnx`, so building the library
  or packing the NuGet package never pulls in example dependencies.
