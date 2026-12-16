using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using WireNet;
using WireNet.Examples.Counter.MVC.Model.Middleware;
using Xunit;

namespace WireNet.Examples.Counter.MVC.View.Gui.Tests;

/// <summary>
/// Drives the real Avalonia view without a display. Wire state is process-global, so each
/// test purges it to avoid duplicate middleware registration.
/// </summary>
public sealed class CounterViewTests
{
  public CounterViewTests()
  {
    Wire.Purge(true).GetAwaiter().GetResult();
    CounterStorageMiddleware.Reset();
  }

  [AvaloniaFact]
  public async Task ButtonsIncreaseAndDecreaseTheDisplayedCount()
  {
    var window = new MainWindow();
    await window.StartAsync(() => 0.0);
    Assert.Equal("Count = 0", window.CountDisplay.Text);

    await ClickAsync(window.IncreaseControl);
    Assert.Equal("Count = 1", window.CountDisplay.Text);

    await ClickAsync(window.DecreaseControl);
    Assert.Equal("Count = 0", window.CountDisplay.Text);
  }

  [AvaloniaFact]
  public void AppStartupRegistersSignalsAndCreatesTheWindow()
  {
    Wire.Purge(true).GetAwaiter().GetResult();
    var lifetime = new Avalonia.Controls.ApplicationLifetimes.ClassicDesktopStyleApplicationLifetime();

    Program.BuildAvaloniaApp().SetupWithLifetime(lifetime);

    Assert.NotNull(lifetime.MainWindow);
    Assert.True(Wire.Has(Constants.CounterSignalsKeys.Increase));
    Assert.True(Wire.Has(Constants.CounterSignalsKeys.Decrease));
    Assert.True(((MainWindow)lifetime.MainWindow).IncreaseControl.IsEnabled);
    Assert.True(((MainWindow)lifetime.MainWindow).DecreaseControl.IsEnabled);
  }

  [AvaloniaFact]
  public async Task ControllerErrorIsShownInTheView()
  {
    var window = new MainWindow();
    await window.StartAsync(() => 0.99);

    await ClickAsync(window.IncreaseControl);
    Assert.Contains("Increase failed", window.ErrorDisplay.Text);
    Assert.Equal("Count = 0", window.CountDisplay.Text);
  }

  [AvaloniaFact]
  public void FormatterReplacesDiagnosticTextWithAFriendlyMessage()
  {
    var error = new WireSendError(
      "WR:3006 - One of the listeners for the signal thrown an error",
      new InvalidOperationException("System.InvalidOperationException: Increase failed\n   at CounterController.OnIncrease()"));
    var results = new WireSendResults(new object[] { error });

    Assert.Equal(
      "Increase failed — the count was not changed. Try again.",
      CounterErrorFormatter.Format(results));
  }

  private static Task ClickAsync(Button button)
  {
    button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    return Task.CompletedTask;
  }
}
