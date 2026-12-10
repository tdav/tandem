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
    public static bool SetAppId(IntPtr hwnd, string appId)
    {
        var text = Marshal.StringToCoTaskMemUni(appId);
        try
        {
            // SetValue копирует значение; строку освобождаем сами.
            return WriteAppId(hwnd, new Shell32.PropVariant { Type = Shell32.VT_LPWSTR, Pointer = text });
        }
        finally
        {
            Marshal.FreeCoTaskMem(text);
        }
    }

    /// <summary>Снимает с окна System.AppUserModel.ID (запись VT_EMPTY). Оболочка требует снять свойства окна до его
    /// уничтожения, иначе их ресурсы не возвращаются. false — окно не существует или отказ оболочки; не бросает.</summary>
    public static bool ClearAppId(IntPtr hwnd) => WriteAppId(hwnd, default);

    private static unsafe bool WriteAppId(IntPtr hwnd, Shell32.PropVariant value)
    {
        if (hwnd == IntPtr.Zero || !Shell32.IsWindow(hwnd)) return false;
        if (Shell32.SHGetPropertyStoreForWindow(hwnd, in Shell32.IID_IPropertyStore, out var store) < 0 ||
            store == IntPtr.Zero)
            return false;

        try
        {
            var key = Shell32.PKEY_AppUserModel_ID;
            var vtable = *(void***)store;
            if (((delegate* unmanaged[Stdcall]<IntPtr, Shell32.PropertyKey*, Shell32.PropVariant*, int>)vtable[6])(
                    store, &key, &value) < 0)
                return false;
            // Commit у хранилища окна по документации ничего не делает; вызываем по контракту IPropertyStore.
            return ((delegate* unmanaged[Stdcall]<IntPtr, int>)vtable[7])(store) >= 0;
        }
        finally
        {
            ShellMenu.Release(store);
        }
    }
}
