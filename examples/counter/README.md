# Wire counter example

One codebase, three views. Everything lives under `MVC/`: the controller and model own the
decisions, and each view under `MVC/View/` renders the same counter in a different way.

```text
.
├── Counter.Core.csproj          # shared business logic (no UI dependencies)
├── CounterApplication.cs        # bootstrap: storage middleware + model + controller
├── Constants/                   # signal and data keys
└── MVC/
    ├── Controller/              # decides what signals mean
    ├── Model/                   # seeds data from a supplied initial value
    └── View/
        ├── console/             # .NET console app
        ├── gui/                 # Avalonia desktop app (+ headless tests)
        └── web/                 # ASP.NET app served to a browser
```

## Decoupling

The views import only `Wire` APIs and the shared key constants. They never import the
controller or the model:

```text
view ──Wire.Send(SIGNAL_INCREASE / SIGNAL_DECREASE)──▶ controller
 ▲                                                      │
 └───────────── Wire.Data<int>(COUNT).Subscribe ◀────────┘
                              │
              storage middleware observes OnData → file
```

The controller owns every decision, including a deliberate 20% failure rate on `Increase`.
`WireSendResults.HasError` carries that failure back to each view, which displays it in its
own idiom. `CounterApplication.InitializeAsync(nextRandom)` accepts a random source so tests
can make the failure deterministic.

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
