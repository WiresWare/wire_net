using System;
using System.Threading.Tasks;
using Xunit;

namespace WireNet.Tests;

public class RobustErrorTests
{
  [Fact]
  public async Task ThrowingSendListener_IsCapturedAndChainContinues()
  {
    await TestEnvironment.ResetAsync();
    var middleware = new RecordingMiddleware();
    Wire.Middleware(middleware);
    int called = 0;

    await Wire.AddAsync(new object(), "SEND-ERROR", (payload, id) => throw new InvalidOperationException("boom"));
    await Wire.AddAsync(new object(), "SEND-ERROR", (payload, id) =>
    {
      called++;
      return Task.FromResult<object?>("ok");
    });

    WireSendResults results = await Wire.SendAsync("SEND-ERROR");

    Assert.True(results.HasError);
    Assert.Single(results.Errors);
    Assert.Contains("WR:3006", results.ErrorsString);
    Assert.Contains("boom", results.Errors[0].Error.Message);
    Assert.Equal(1, called);
    Assert.Contains("ok", results.List);
  }

  [Fact]
  public async Task ThrowingDataListener_IsReportedAndLoopContinues()
  {
    await TestEnvironment.ResetAsync();
    var middleware = new RecordingMiddleware();
    Wire.Middleware(middleware);
    WireData<int> data = Wire.Data<int>("DATA-ERROR");
    int called = 0;

    data.Subscribe(value => throw new InvalidOperationException("data-boom"));
    data.Subscribe(value =>
    {
      called++;
      return Task.CompletedTask;
    });

    await data.RefreshAsync(1);

    Assert.Equal(1, called);
    Assert.Single(middleware.Errors);
    Assert.Equal("data-boom", ((InvalidOperationException)middleware.Errors[0].Error!).Message);
  }

  [Fact]
  public async Task ParallelMode_ReportsEveryListenerError()
  {
    await TestEnvironment.ResetAsync();
    var middleware = new RecordingMiddleware();
    Wire.Middleware(middleware);
    WireData<int> data = Wire.Data<int>("PARALLEL-ERROR");
    data.ListenersExecutionMode = WireDataListenersExecutionMode.Parallel;
    int called = 0;

    data.Subscribe(value => throw new InvalidOperationException("first"));
    data.Subscribe(value => throw new InvalidOperationException("second"));
    data.Subscribe(value =>
    {
      called++;
      return Task.CompletedTask;
    });

    await data.RefreshAsync(1);

    Assert.Equal(1, called);
    Assert.Equal(2, middleware.Errors.Count);
  }
}
