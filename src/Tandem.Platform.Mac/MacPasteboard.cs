using System.Runtime.Versioning;
using Tandem.Platform.Mac.Interop;

namespace Tandem.Platform.Mac;

/// <summary>Общий буфер обмена macOS (<c>NSPasteboard.generalPasteboard</c>).</summary>
[SupportedOSPlatform("macos")]
public static class MacPasteboard
{
    /// <summary><c>changeCount</c> общего буфера: растёт при каждой смене его содержимого любым приложением.</summary>
    public static long ChangeCount()
    {
        ObjC.LoadAppKit();
        using var pool = new ObjC.AutoreleasePool();
        var pasteboard = ObjC.Send(ObjC.Class("NSPasteboard"), ObjC.Selector("generalPasteboard"));
        // NSInteger и NSUInteger возвращаются одинаково; значение не бывает отрицательным.
        return (long)ObjC.SendNUInt(pasteboard, ObjC.Selector("changeCount"));
    }
}
