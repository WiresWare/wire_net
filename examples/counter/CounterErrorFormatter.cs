using System;
using System.Collections.Generic;
using System.Linq;
using WireNet;

namespace WireNet.Examples.Counter;

/// <summary>
/// Turns Wire's diagnostic error text into a short, user-facing message. Wire keeps the full
/// exception details for debugging; views show this formatted version instead.
/// </summary>
public static class CounterErrorFormatter
{
  public static string Format(WireSendResults results)
  {
    if (!results.HasError) return string.Empty;

    var messages = new List<string>();
    foreach (WireSendError error in results.Errors)
    {
      string detail = FirstLine(error.Error.Message);
      messages.Add(detail.StartsWith("Increase failed", StringComparison.Ordinal)
        ? "Increase failed — the count was not changed. Try again."
        : detail.Length == 0
          ? "The signal could not be processed. Try again."
          : $"The signal could not be processed: {detail}");
    }
    return string.Join(Environment.NewLine, messages.Distinct());
  }

  private static string FirstLine(string message)
  {
    if (string.IsNullOrWhiteSpace(message)) return string.Empty;
    string line = message.Split(new[] { '\r', '\n' }, 2)[0].Trim();
    int separator = line.IndexOf(':');
    return separator > 0 && separator + 1 < line.Length ? line[(separator + 1)..].Trim() : line;
  }
}
