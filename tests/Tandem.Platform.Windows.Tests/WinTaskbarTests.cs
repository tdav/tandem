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
            Assert.Equal(WinTaskbar.ConsoleAppId, ReadAppId(hwnd));
        }
        finally
        {
            DestroyWindow(hwnd);
        }
    }

    // Читает System.AppUserModel.ID окна обратно: IPropertyStore.GetValue — слот 5 таблицы виртуальных методов.
    private static unsafe string? ReadAppId(IntPtr hwnd)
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
                Assert.Equal(Shell32.VT_LPWSTR, value.Type);
                return Marshal.PtrToStringUni(value.Pointer);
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
