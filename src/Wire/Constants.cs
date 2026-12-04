namespace WireNet;

/// <summary>Shared error messages. Codes and text match wire_dart exactly.</summary>
public static class WireConstants
{
  public const string ErrorWireAlreadyRegistered = "WR:1001 - Wire already registered, wireId: ";
  public const string ErrorMiddlewareExists = "WR:2001 - Middleware already registered, middleware: ";
  public const string ErrorListenerIsNull = "WR:3000 - Listener is null";
  public const string ErrorDataIsLocked =
    "WR:3001 - WireData value change not allowed - data modification locked with token";
  public const string ErrorDataIsGetter =
    "WR:3003 - WireData is a getter - it cannot be modified only accessed";
  public const string ErrorValueTogetherWithGetter =
    "WR:3004 - WireData is a getter - setting value together with getter is not allowed";
  public const string ErrorSubscribeToGetter =
    "WR:3005 - WireData is a getter - you can not subscribe/unsubscribe to getter, its locked hence setter is prohibited";
  public const string ErrorDuringProcessingSend =
    "WR:3006 - One of the listeners for the signal thrown an error";
  public const string ErrorCantPutAlreadyExistingInstance =
    "WR:4001 - Cant put already existing instance (unlock first)";
  public const string ErrorCantFindInstanceNull = "WR:4002 - Cant find instance its not set";
  public const string ErrorMissingData = "Error: missing data on key - ";
}
