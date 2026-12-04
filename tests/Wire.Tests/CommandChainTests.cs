using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace WireNet.Tests;

public class CommandChainTests
{
  [Fact]
  public async Task ListenerCanSendAnotherSignal()
  {
    await TestEnvironment.Reset();
    await Wire.Add(new object(), "CHAIN-A", async (payload, id) =>
    {
      WireSendResults inner = await Wire.Send("CHAIN-B", "inner");
      return inner.List.FirstOrDefault();
    });
    await Wire.Add(new object(), "CHAIN-B", (payload, id) => Task.FromResult<object?>("B-result"));

    WireSendResults results = await Wire.Send("CHAIN-A", "outer");

    Assert.Contains("B-result", results.List);
  }

  [Fact]
  public async Task UnlimitedReplies_KeepTheWireRegistered()
  {
    await TestEnvironment.Reset();
    int calls = 0;
    await Wire.Add(new object(), "FOREVER", (payload, id) =>
    {
      calls++;
      return Task.FromResult<object?>(payload);
    });

    await Wire.Send("FOREVER", 1);
    WireSendResults second = await Wire.Send("FOREVER", 2);

    Assert.Equal(2, calls);
    Assert.False(second.SignalHasNoSubscribers);
  }
}
