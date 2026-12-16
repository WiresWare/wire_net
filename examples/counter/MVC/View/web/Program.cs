using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using WireNet;
using WireNet.Examples.Counter;
using WireNet.Examples.Counter.Constants;

await CounterApplication.InitializeAsync();

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();

// One WireData subscription fans changes out to every connected browser via SSE.
var listeners = new ConcurrentDictionary<int, Channel<object?>>();
int nextListenerId = 0;
WireData<int> countData = Wire.Data<int>(CounterDataKeys.Count);
countData.Subscribe(value =>
{
  foreach (Channel<object?> channel in listeners.Values) channel.Writer.TryWrite(value);
  return Task.CompletedTask;
});

app.MapGet("/api/count", () => Results.Json(new { count = countData.Value }));

app.MapPost("/api/increase", async () => await Send(CounterSignalsKeys.Increase));
app.MapPost("/api/decrease", async () => await Send(CounterSignalsKeys.Decrease));

app.MapGet("/api/events", async (HttpContext context) =>
{
  context.Response.ContentType = "text/event-stream";
  context.Response.Headers.CacheControl = "no-cache";

  int id = Interlocked.Increment(ref nextListenerId);
  var channel = Channel.CreateUnbounded<object?>();
  listeners[id] = channel;
  try
  {
    await context.Response.WriteAsync($"data: {countData.Value}\n\n", context.RequestAborted);
    await context.Response.Body.FlushAsync(context.RequestAborted);
    await foreach (object? value in channel.Reader.ReadAllAsync(context.RequestAborted))
    {
      await context.Response.WriteAsync($"data: {value}\n\n", context.RequestAborted);
      await context.Response.Body.FlushAsync(context.RequestAborted);
    }
  }
  finally
  {
    listeners.TryRemove(id, out _);
  }
});

app.Run();
await Wire.Purge(true);

async Task<IResult> Send(string signal)
{
  WireSendResults results = await Wire.Send(signal);
  return Results.Json(new
  {
    count = countData.Value,
    error = results.HasError ? results.ErrorsString : string.Empty
  });
}
