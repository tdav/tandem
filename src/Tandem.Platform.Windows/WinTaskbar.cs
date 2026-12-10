using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Tandem.Platform.Windows.Interop;

namespace Tandem.Platform.Windows;

/// <summary>Группировка окон на панели задач: окно со своим AppUserModelID получает отдельную кнопку.</summary>
[SupportedOSPlatform("windows")]
public static class WinTaskbar
{
    public const string ConsoleAppId = "Tandem.SshConsole";

    /// <summary>Задаёт окну System.AppUserModel.ID. false — не удалось (окно не существует, отказ оболочки); не бросает.</summary>
    public static unsafe bool SetAppId(IntPtr hwnd, string appId)
    {
        if (hwnd == IntPtr.Zero || !Shell32.IsWindow(hwnd)) return false;        if (Shell32.SHGetPropertyStoreForWindow(hwnd, in Shell32.IID_IPropertyStore, out var store) < 0 ||
            store == IntPtr.Zero)
            return false;

        var text = Marshal.StringToCoTaskMemUni(appId);
        try
        {
            var key = Shell32.PKEY_AppUserModel_ID;
            var value = new Shell32.PropVariant { Type = Shell32.VT_LPWSTR, Pointer = text };
            var vtable = *(void***)store;
            // SetValue копирует значение; строку освобождаем сами.
            if (((delegate* unmanaged[Stdcall]<IntPtr, Shell32.PropertyKey*, Shell32.PropVariant*, int>)vtable[6])(
                    store, &key, &value) < 0)
                return false;
            return ((delegate* unmanaged[Stdcall]<IntPtr, int>)vtable[7])(store) >= 0;
        }
        finally
        {
            Marshal.FreeCoTaskMem(text);
            ShellMenu.Release(store);
        }
    }
}
