using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;

namespace WireNet.Tests;

public class UtilitiesTests
{
  [Fact]
  public async Task DataAccess_HasGetManyUpdateResetRemove()
  {
    await TestEnvironment.ResetAsync();
    var access = new WireDataAccess();

    Assert.True(access.HasNot("a"));
    access.Update("a", 10);
    Assert.True(access.Has("a"));
    Assert.Equal(10, await access.GetAsync<int>("a"));

    IReadOnlyDictionary<string, object?> many = await access.GetManyAsync(new[] { "a" });
    Assert.Equal(10, many["a"]);

    access.Reset("a");
    Assert.True(access.HasNot("a"));
    access.Update("a", 20);
    await access.RemoveAsync("a");
    Assert.True(access.HasNot("a"));
  }

  [Fact]
  public async Task DataAccess_MissingKeyThrowsTypedError()
  {
    await TestEnvironment.ResetAsync();
    var access = new WireDataAccess();

    InvalidOperationException error = await Assert.ThrowsAsync<InvalidOperationException>(
      () => access.GetAsync<int>("absent"));

    Assert.Equal("Error: missing data on key - absent", error.Message);
  }

  [Fact]
  public async Task DatabaseMixin_PersistsPrimitivesAndObjects()
  {
    var service = new InMemoryDatabaseService();
    var mixin = new WireDatabaseMixin(service, new JsonSerializerAdapter());

    await mixin.PersistAsync("primitive", 42);
    Assert.Equal("42", await service.Retrieve("primitive"));

    var entity = new SampleEntity { Id = 5, Name = "E" };
    await mixin.PersistAsync("object", entity);
    string json = (string)(await service.Retrieve("object"))!;
    Assert.Contains("\"Id\":5", json);

    SampleEntity? restored = await mixin.RetrieveAsync<SampleEntity>("object");
    Assert.Equal(5, restored!.Id);
    Assert.Equal("E", restored.Name);
  }

  [Fact]
  public async Task DatabaseMixin_NullDeletesAndDeleteIgnoresMissingKey()
  {
    var service = new InMemoryDatabaseService();
    var mixin = new WireDatabaseMixin(service, new JsonSerializerAdapter());

    await mixin.PersistAsync("x", "value");
    Assert.True(await mixin.ExistAsync("x"));
    await mixin.PersistAsync("x", null);
    Assert.False(await mixin.ExistAsync("x"));
    await mixin.DeleteAsync("never-existed");
    Assert.Equal(0, service.Count);
  }

  [Fact]
  public async Task RequiredDataCommand_WhenReadyResolvesOrFaults()
  {
    await TestEnvironment.ResetAsync();
    Wire.Data<int>("required", 1);

    var ready = new TestCommand(new[] { "required" });
    IReadOnlyDictionary<string, object?> values = await ready.WhenReady;
    Assert.Equal(1, values["required"]);
    Assert.Equal("done", await ready.ExecuteAsync());

    var missing = new TestCommand(new[] { "absent" });
    await Assert.ThrowsAsync<InvalidOperationException>(() => missing.WhenReady);

    var empty = new TestCommand(Array.Empty<string>());
    Assert.Empty(await empty.WhenReady);
  }

  private sealed class TestCommand : WireCommandWithRequiredData<string>
  {
    public TestCommand(IEnumerable<string> keys) : base(keys)
    {
    }

    public override Task<string?> ExecuteAsync() => Task.FromResult<string?>("done");
  }
}
