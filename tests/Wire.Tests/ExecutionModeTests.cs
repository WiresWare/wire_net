using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace WireNet.Tests;

public class ExecutionModeTests
{
  [Fact]
  public async Task DefaultModeIsSequential_AndPreservesOrder()
  {
    await TestEnvironment.ResetAsync();
    WireData<int> data = Wire.Data<int>("mode-sequential");
    var order = new List<string>();
    data.Subscribe(async value =>
    {
      await Task.Yield();
      order.Add("a");
    });
    data.Subscribe(async value =>
    {
      await Task.Yield();
      order.Add("b");
    });

    Assert.Equal(WireDataListenersExecutionMode.Sequential, data.ListenersExecutionMode);
    await data.RefreshAsync(1);

    Assert.Equal(new[] { "a", "b" }, order);
  }

  [Fact]
  public async Task ParallelMode_RunsAllListeners()
  {
    await TestEnvironment.ResetAsync();
    WireData<int> data = Wire.Data<int>("mode-parallel");
    data.ListenersExecutionMode = WireDataListenersExecutionMode.Parallel;
    int calls = 0;
    data.Subscribe(async value =>
    {
      await Task.Yield();
      Interlocked.Increment(ref calls);
    });
    data.Subscribe(async value =>
    {
      await Task.Yield();
      Interlocked.Increment(ref calls);
    });

    await data.RefreshAsync(1);

    Assert.Equal(2, calls);
  }
}
