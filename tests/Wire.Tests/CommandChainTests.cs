using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace WireNet.Tests;

public class CommandChainTests
{
  [Fact]
  public async Task ListenerCanSendAnotherSignal()
  {
    await TestEnvironment.ResetAsync();
    await Wire.AddAsync(new object(), "CHAIN-A", async (payload, id) =>
    {
      WireSendResults inner = await Wire.SendAsync("CHAIN-B", "inner");
      return inner.List.FirstOrDefault();
    });
    await Wire.AddAsync(new object(), "CHAIN-B", (payload, id) => Task.FromResult<object?>("B-result"));

    WireSendResults results = await Wire.SendAsync("CHAIN-A", "outer");

    Assert.Contains("B-result", results.List);
  }

  [Fact]
  public async Task UnlimitedReplies_KeepTheWireRegistered()
  {
    await TestEnvironment.ResetAsync();
    int calls = 0;
    await Wire.AddAsync(new object(), "FOREVER", (payload, id) =>
    {
      calls++;
      return Task.FromResult<object?>(payload);
    });

    await Wire.SendAsync("FOREVER", 1);
    WireSendResults second = await Wire.SendAsync("FOREVER", 2);

    Assert.Equal(2, calls);
    Assert.False(second.SignalHasNoSubscribers);
  }
}
