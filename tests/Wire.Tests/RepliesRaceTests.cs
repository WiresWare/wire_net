using System.Threading.Tasks;
using Xunit;

namespace WireNet.Tests;

public class RepliesRaceTests
{
  [Fact]
  public async Task ExhaustedWireIsRemoved_BeforeListenerReSends()
  {
    await TestEnvironment.ResetAsync();
    int calls = 0;
    await Wire.AddAsync(new object(), "RACE", async (payload, id) =>
    {
      calls++;
      if ((int)payload! == 1)
      {
        WireSendResults inner = await Wire.SendAsync("RACE", 2);
        return inner.List.Count;
      }
      return "second";
    }, replies: 1);

    WireSendResults results = await Wire.SendAsync("RACE", 1);

    Assert.Equal(1, calls);
    Assert.True(results.SignalHasNoSubscribers);
  }

  [Fact]
  public async Task RepliesCounter_LimitsDeliveries()
  {
    await TestEnvironment.ResetAsync();
    int calls = 0;
    await Wire.AddAsync(new object(), "LIMIT", (payload, id) =>
    {
      calls++;
      return Task.FromResult<object?>(payload);
    }, replies: 2);

    await Wire.SendAsync("LIMIT", 1);
    await Wire.SendAsync("LIMIT", 2);
    WireSendResults third = await Wire.SendAsync("LIMIT", 3);

    Assert.Equal(2, calls);
    Assert.True(third.SignalHasNoSubscribers);
    Assert.Empty(third.List);
  }
}
