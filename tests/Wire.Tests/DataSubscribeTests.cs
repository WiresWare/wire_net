using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace WireNet.Tests;

public class DataSubscribeTests
{
  [Fact]
  public async Task SubscribeAndUnsubscribe_TrackListeners()
  {
    await TestEnvironment.Reset();
    WireData<string> data = Wire.Data<string>("subscribe");
    WireDataListener<string?> listener = value => Task.CompletedTask;

    data.Subscribe(listener);

    Assert.Equal(1, data.NumberOfListeners);
    Assert.True(data.HasListener(listener));
    await data.Unsubscribe(listener);
    Assert.Equal(0, data.NumberOfListeners);
    Assert.False(data.HasListener(listener));
  }

  [Fact]
  public async Task UnsubscribeWithoutListener_ClearsAll()
  {
    await TestEnvironment.Reset();
    WireData<int> data = Wire.Data<int>("subscribe-all");
    data.Subscribe(value => Task.CompletedTask);
    data.Subscribe(value => Task.CompletedTask);

    Assert.Equal(2, data.NumberOfListeners);
    await data.Unsubscribe();
    Assert.Equal(0, data.NumberOfListeners);
  }

  [Fact]
  public async Task UnsubscribingDuringRefresh_PreventsPendingInvocation()
  {
    await TestEnvironment.Reset();
    WireData<string> data = Wire.Data<string>("unsubscribe-race");
    var seen = new List<string>();
    WireDataListener<string?>? second = null;
    WireDataListener<string?> first = async value =>
    {
      seen.Add("first:" + value);
      await data.Unsubscribe(second, immediate: true);
    };
    second = value =>
    {
      seen.Add("second:" + value);
      return Task.CompletedTask;
    };
    data.Subscribe(first).Subscribe(second);

    data.Value = "x";
    await Task.Yield();

    Assert.Equal(new[] { "first:x" }, seen);
  }
}
