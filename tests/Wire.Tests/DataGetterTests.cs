using System;
using System.Threading.Tasks;
using Xunit;

namespace WireNet.Tests;

public class DataGetterTests
{
  [Fact]
  public async Task Getter_ComputesValueAndAutoLocks()
  {
    await TestEnvironment.ResetAsync();
    WireData<int> data = Wire.Data<int>("getter", getter: that => that.IsSet ? 0 : 42);

    Assert.True(data.IsGetter);
    Assert.True(data.IsLocked);
    Assert.Equal(42, data.Value);
  }

  [Fact]
  public async Task Getter_RejectsValueAndSubscriptions()
  {
    await TestEnvironment.ResetAsync();
    WireData<int> data = Wire.Data<int>("getter-2", getter: that => 1);

    Assert.Contains("WR:3004", Assert.Throws<InvalidOperationException>(
      () => Wire.Data<int>("getter-2", 5)).Message);
    Assert.Contains("WR:3005", Assert.Throws<InvalidOperationException>(
      () => data.Subscribe(value => Task.CompletedTask)).Message);
    Assert.Contains("WR:3005", (await Assert.ThrowsAsync<InvalidOperationException>(
      () => data.UnsubscribeAsync())).Message);
  }
}
