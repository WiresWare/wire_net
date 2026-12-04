using System;
using System.Threading.Tasks;
using Xunit;

namespace WireNet.Tests;

public class DataLockTests
{
  [Fact]
  public async Task LockAndUnlock_UseTokenIdentity()
  {
    await TestEnvironment.ResetAsync();
    var owner = new WireDataLockToken();
    var stranger = new WireDataLockToken();
    WireData<int> data = Wire.Data<int>("locked");

    Assert.True(data.Lock(owner));
    Assert.True(data.IsLocked);
    Assert.False(data.Unlock(stranger));
    Assert.Contains("WR:3001", Assert.Throws<InvalidOperationException>(() => data.Value = 5).Message);

    Assert.True(data.Unlock(owner));
    data.Value = 5;
    Assert.Equal(5, data.Value);
  }

  [Fact]
  public async Task LockToken_EqualUsesIdentity()
  {
    await TestEnvironment.ResetAsync();
    var token = new WireDataLockToken();

    Assert.True(token.Equal(token));
    Assert.False(token.Equal(new WireDataLockToken()));
  }

  [Fact]
  public async Task PutWithCustomLock_CanBeUnlocked()
  {
    await TestEnvironment.ResetAsync();
    var entity = new SampleEntity { Id = 3 };
    var token = new WireDataLockToken();
    Wire.Put(entity, token);

    WireData<SampleEntity> data = Wire.Data<SampleEntity>(typeof(SampleEntity).FullName!);
    Assert.True(data.IsLocked);
    Assert.False(data.Unlock(new WireDataLockToken()));
    Assert.True(data.Unlock(token));
  }
}
