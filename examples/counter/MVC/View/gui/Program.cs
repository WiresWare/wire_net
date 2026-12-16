using System;
using Avalonia;

namespace WireNet.Examples.Counter.MVC.View.Gui;

public static class Program
{
  [STAThread]
  public static void Main(string[] args) => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

  /// <summary>Referenced by the headless test fixture to build the application.</summary>
  public static AppBuilder BuildAvaloniaApp() =>
    AppBuilder.Configure<App>().UsePlatformDetect().LogToTrace();
}
