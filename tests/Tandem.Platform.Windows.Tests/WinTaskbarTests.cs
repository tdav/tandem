using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Tandem.Platform.Windows.Interop;

namespace Tandem.Platform.Windows.Tests;

[SupportedOSPlatform("windows")]
public sealed partial class WinTaskbarTests
{
    [Fact]
    public void SetAppId_InvalidWindow_ReturnsFalse_AndDoesNotThrow()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows only");

        Assert.False(WinTaskbar.SetAppId(IntPtr.Zero, WinTaskbar.ConsoleAppId));
        Assert.False(WinTaskbar.SetAppId(0x7FFF_FFF0, WinTaskbar.ConsoleAppId));
    }

    [Fact]
    public void SetAppId_RealWindow_ReturnsTrue()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows only");
        var hwnd = CreateWindowEx(0, "STATIC", "", 0, 0, 0, 0, 0, 0, 0, 0, 0);
        Assert.NotEqual(IntPtr.Zero, hwnd);
        try
        {
            Assert.True(WinTaskbar.SetAppId(hwnd, WinTaskbar.ConsoleAppId));
            Assert.Equal((Shell32.VT_LPWSTR, WinTaskbar.ConsoleAppId), ReadAppId(hwnd));
        }
        finally
        {
            WinTaskbar.ClearAppId(hwnd);
            DestroyWindow(hwnd);
        }
    }

    [Fact]
    public void ClearAppId_InvalidWindow_ReturnsFalse_AndDoesNotThrow()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows only");

        Assert.False(WinTaskbar.ClearAppId(IntPtr.Zero));
        Assert.False(WinTaskbar.ClearAppId(0x7FFF_FFF0));
    }

    [Fact]
    public void ClearAppId_RealWindow_RemovesTheValue()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows only");
        var hwnd = CreateWindowEx(0, "STATIC", "", 0, 0, 0, 0, 0, 0, 0, 0, 0);
        Assert.NotEqual(IntPtr.Zero, hwnd);
        try
        {
            Assert.True(WinTaskbar.SetAppId(hwnd, WinTaskbar.ConsoleAppId));

            Assert.True(WinTaskbar.ClearAppId(hwnd));

            Assert.Equal(((ushort)0, (string?)null), ReadAppId(hwnd));
        }
        finally
        {
            DestroyWindow(hwnd);
        }
    }

    // Читает System.AppUserModel.ID окна обратно: IPropertyStore.GetValue — слот 5 таблицы виртуальных методов.
    // Возвращает тип PROPVARIANT (0 — VT_EMPTY) и строку, если тип VT_LPWSTR.
    private static unsafe (ushort Type, string? Value) ReadAppId(IntPtr hwnd)
    {
        var iid = Shell32.IID_IPropertyStore;
        Assert.Equal(0, Shell32.SHGetPropertyStoreForWindow(hwnd, in iid, out var store));
        try
        {
            var key = Shell32.PKEY_AppUserModel_ID;
            Shell32.PropVariant value = default;
            var hr = ((delegate* unmanaged[Stdcall]<IntPtr, Shell32.PropertyKey*, Shell32.PropVariant*, int>)
                (*(void***)store)[5])(store, &key, &value);
            Assert.Equal(0, hr);
            try
            {
                return (value.Type, value.Type == Shell32.VT_LPWSTR ? Marshal.PtrToStringUni(value.Pointer) : null);
            }
            finally
            {
                Shell32.PropVariantClear(ref value);
            }
        }
        finally
        {
            ShellMenu.Release(store);
        }
    }

    [LibraryImport("user32.dll", EntryPoint = "CreateWindowExW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial IntPtr CreateWindowEx(uint exStyle, string className, string windowName, uint style,
        int x, int y, int width, int height, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DestroyWindow(IntPtr hwnd);
}
