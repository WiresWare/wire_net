using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using WireNet;
using WireNet.Examples.Counter.Constants;

namespace WireNet.Examples.Counter.MVC.View.Gui;

/// <summary>
/// A view that knows only Wire APIs. It sends signals on button clicks and renders whatever
/// WireData supplies; the controller alone decides how the counter changes.
/// </summary>
public sealed partial class MainWindow : Window
{
  private WireDataListener<int>? _listener;

  /// <summary>Exposed for headless verification of the view's rendering.</summary>
  public TextBlock CountDisplay => CountText;
  public TextBlock ErrorDisplay => ErrorText;
  public Button IncreaseControl => IncreaseButton;
  public Button DecreaseControl => DecreaseButton;

  public MainWindow()
  {
    InitializeComponent();
    // Disabled until StartAsync has registered the controller and the data subscription.
    IncreaseButton.IsEnabled = false;
    DecreaseButton.IsEnabled = false;
    IncreaseButton.Click += OnIncrease;
    DecreaseButton.Click += OnDecrease;
    Closing += (_, _) => Stop();
  }

  /// <summary>Bootstraps the shared business logic. Called by the app and by headless tests.</summary>
  public async Task StartAsync(Func<double>? nextRandom = null)
  {
    await CounterApplication.InitializeAsync(nextRandom);
    _listener = value =>
    {
      Dispatcher.UIThread.Post(() => CountText.Text = $"Count = {value}");
      return Task.CompletedTask;
    };
    Wire.Data<int>(CounterDataKeys.Count).Subscribe(_listener);
    CountText.Text = $"Count = {Wire.Data<int>(CounterDataKeys.Count).Value}";
    IncreaseButton.IsEnabled = true;
    DecreaseButton.IsEnabled = true;
  }

  private async void OnIncrease(object? sender, RoutedEventArgs e) => await SendAsync(CounterSignalsKeys.Increase);

  private async void OnDecrease(object? sender, RoutedEventArgs e) => await SendAsync(CounterSignalsKeys.Decrease);

  private async Task SendAsync(string signal)
  {
    WireSendResults results = await Wire.Send(signal);
    string message = results.HasError ? CounterErrorFormatter.Format(results) : string.Empty;
    ErrorText.Text = message;
    ErrorBorder.IsVisible = message.Length > 0;
    Dispatcher.UIThread.RunJobs();
  }

  private void Stop()
  {
    if (_listener != null) Wire.Data<int>(CounterDataKeys.Count).Unsubscribe(_listener);
    _listener = null;
  }
}
