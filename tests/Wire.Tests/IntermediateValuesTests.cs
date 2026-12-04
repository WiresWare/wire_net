using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;

namespace WireNet.Tests;

public class IntermediateValuesTests
{
  [Fact]
  public async Task EveryAssignment_DeliversItsOwnValue()
  {
    await TestEnvironment.ResetAsync();
    WireData<int> data = Wire.Data<int>("values");
    var seen = new List<int>();
    data.Subscribe(value =>
    {
      seen.Add(value);
      return Task.CompletedTask;
    });

    data.Value = 1;
    data.Value = 2;
    data.Value = 3;
    await Task.Yield();

    Assert.Equal(new[] { 1, 2, 3 }, seen);
  }

  [Fact]
  public async Task RefreshWithExplicitNull_DeliversNull()
  {
    await TestEnvironment.ResetAsync();
    WireData<string?> data = Wire.Data<string?>("null-refresh", "a");
    object? received = "unset";
    data.Subscribe(value =>
    {
      received = value;
      return Task.CompletedTask;
    });

    await data.RefreshAsync(null);

    Assert.Null(received);
  }

  [Fact]
  public async Task RefreshWithoutArgument_UsesStoredValue()
  {
    await TestEnvironment.ResetAsync();
    WireData<string> data = Wire.Data<string>("stored-refresh", "stored");
    string? received = null;
    data.Subscribe(value =>
    {
      received = value;
      return Task.CompletedTask;
    });

    await data.RefreshAsync();

    Assert.Equal("stored", received);
  }
}
