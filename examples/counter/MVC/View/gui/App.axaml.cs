using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace WireNet.Examples.Counter.MVC.View.Gui;

public sealed class App : Application
{
  public override void Initialize() => AvaloniaXamlLoader.Load(this);

  public override void OnFrameworkInitializationCompleted()
  {
    if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
    {
      var window = new MainWindow();
      desktop.MainWindow = window;
      _ = window.StartAsync();
    }
    base.OnFrameworkInitializationCompleted();
  }
}
