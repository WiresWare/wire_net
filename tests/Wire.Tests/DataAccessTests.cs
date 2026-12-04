using System;
using System.Threading.Tasks;
using Xunit;

namespace WireNet.Tests;

public class DataAccessTests
{
  [Fact]
  public async Task Data_AlwaysReturnsSameInstanceAndNullIsNoOp()
  {
    await TestEnvironment.ResetAsync();
    WireData<object?> data = Wire.Data<object?>("key-1");

    Wire.Data<object?>("key-1", null);

    Assert.False(data.IsSet);
    Assert.Same(data, Wire.Data<object?>("key-1"));
  }

  [Fact]
  public async Task ValueProducer_ReceivesPreviousValue()
  {
    await TestEnvironment.ResetAsync();
    Wire.Data<int>("counter", 1);

    Wire.Data<int>("counter", (WireValueFunction<int>)(previous => previous + 1));

    Assert.Equal(2, Wire.Data<int>("counter").Value);
  }

  [Fact]
  public async Task PutAndFind_UseRuntimeAndStaticTypeNames()
  {
    await TestEnvironment.ResetAsync();
    var entity = new SampleEntity { Id = 7, Name = "A" };

    Wire.Put(entity);

    Assert.Same(entity, Wire.Find<SampleEntity>());
  }

  [Fact]
  public async Task FindMissing_ThrowsWR4002()
  {
    await TestEnvironment.ResetAsync();

    InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => Wire.Find<MissingEntity>());

    Assert.Contains("WR:4002", error.Message);
  }

  [Fact]
  public async Task PutAlreadyLocked_ThrowsWR4001()
  {
    await TestEnvironment.ResetAsync();
    var entity = new SampleEntity { Id = 1 };
    Wire.Put(entity);

    InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => Wire.Put(entity));

    Assert.Contains("WR:4001", error.Message);
  }

  private sealed class MissingEntity
  {
  }
}
