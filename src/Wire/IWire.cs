using System.Threading.Tasks;

namespace WireNet;

/// <summary>
/// Non-generic view of a wire instance, used by the communication layer, middleware, and lookups.
/// </summary>
public interface IWire
{
  string Signal { get; }
  object? Scope { get; }
  int Id { get; }
  int Replies { get; set; }
  bool WithReplies { get; }

  Task<object?> TransferAsync(object? payload);
  bool ListenerEquals(object? listener);
  void Clear();
}
