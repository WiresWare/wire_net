using System;
using System.Collections.Generic;
using System.Linq;

namespace WireNet;

/// <summary>Outcome of a <see cref="Wire.SendAsync"/> call.</summary>
public sealed class WireSendResults
{
  private readonly List<object?> _list;
  private readonly bool _noSubscribers;

  public WireSendResults(IEnumerable<object?> list, bool noSubscribers = false)
  {
    _list = list.ToList();
    _noSubscribers = noSubscribers;
  }

  public IReadOnlyList<object?> List => _list;

  public bool HasError => _list.Any(item => item is WireSendError);

  public IReadOnlyList<WireSendError> Errors => _list.OfType<WireSendError>().ToList();

  public string ErrorsString => string.Join("\n", Errors.Select(error => $"{error.Message} ({error.Error.Message})"));

  /// <summary>True when the signal had no registered wires after the send.</summary>
  public bool SignalHasNoSubscribers => _noSubscribers;
}

/// <summary>A listener failure captured during a send.</summary>
public sealed class WireSendError
{
  public WireSendError(string message, InvalidOperationException error)
  {
    Message = message;
    Error = error;
  }

  public string Message { get; }
  public InvalidOperationException Error { get; }
}
