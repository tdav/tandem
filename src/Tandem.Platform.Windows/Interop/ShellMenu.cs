using System.Runtime.InteropServices;

namespace Tandem.Platform.Windows.Interop;

/// <summary>Вызовы для системного контекстного меню Проводника (shlobj_core.h, shobjidl_core.h, winuser.h,
/// commctrl.h). COM-интерфейсы вызываются через vtable напрямую: без ComWrappers это работает под NativeAOT.</summary>
internal static partial class ShellMenu
{
    public static readonly Guid IID_IShellFolder = new("000214E6-0000-0000-C000-000000000046");
    public static readonly Guid IID_IContextMenu = new("000214E4-0000-0000-C000-000000000046");
    public static readonly Guid IID_IContextMenu2 = new("000214F4-0000-0000-C000-000000000046");
    public static readonly Guid IID_IContextMenu3 = new("BCFCE0A0-EC17-11D0-8D10-00A0C90F2719");

    public const uint CMF_NORMAL = 0x0;
    public const uint CMF_EXPLORE = 0x4;
    public const uint CMF_EXTENDEDVERBS = 0x100;
    public const uint CMIC_MASK_UNICODE = 0x4000;
    public const uint CMIC_MASK_PTINVOKE = 0x20000000;
    public const uint TPM_RIGHTBUTTON = 0x2;
    public const uint TPM_RETURNCMD = 0x100;
    public const int SW_SHOWNORMAL = 1;
    public const int VK_SHIFT = 0x10;

    public const uint WM_DRAWITEM = 0x002B;
    public const uint WM_MEASUREITEM = 0x002C;
    public const uint WM_INITMENUPOPUP = 0x0117;
    public const uint WM_MENUCHAR = 0x0120;

    /// <summary>Номер первой команды меню; 0 у TrackPopupMenuEx значит «ничего не выбрано».</summary>
    public const uint FirstCommand = 1;
    public const uint LastCommand = 0x7FFF;

    [StructLayout(LayoutKind.Sequential)]
    public struct Point
    {
        public int X;
        public int Y;
    }

    /// <summary>CMINVOKECOMMANDINFOEX с естественной раскладкой x64.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct InvokeCommandInfoEx
    {
        public uint Size;
        public uint Mask;
        public IntPtr Hwnd;
        public IntPtr Verb;
        public IntPtr Parameters;
        public IntPtr Directory;
        public int Show;
        public uint HotKey;
        public IntPtr Icon;
        public IntPtr Title;
        public IntPtr VerbW;
        public IntPtr ParametersW;
        public IntPtr DirectoryW;
        public IntPtr TitleW;
        public Point Invoke;
    }

    [LibraryImport("shell32.dll", StringMarshalling = StringMarshalling.Utf16)]
    public static partial int SHParseDisplayName(string name, IntPtr bindContext, out IntPtr pidl, uint attributesIn,
        out uint attributesOut);

    [LibraryImport("shell32.dll")]
    public static partial int SHBindToParent(IntPtr pidl, in Guid riid, out IntPtr folder, out IntPtr childPidl);

    [LibraryImport("shell32.dll")]
    public static partial IntPtr ILFindLastID(IntPtr pidl);

    [LibraryImport("user32.dll")]
    public static partial IntPtr CreatePopupMenu();

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool DestroyMenu(IntPtr menu);

    [LibraryImport("user32.dll")]
    public static partial uint TrackPopupMenuEx(IntPtr menu, uint flags, int x, int y, IntPtr hwnd, IntPtr parameters);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool GetCursorPos(out Point point);

    [LibraryImport("user32.dll")]
    public static partial IntPtr GetActiveWindow();

    [LibraryImport("user32.dll")]
    public static partial short GetKeyState(int key);

    [LibraryImport("comctl32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static unsafe partial bool SetWindowSubclass(IntPtr hwnd,
        delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr, IntPtr, UIntPtr, UIntPtr, IntPtr> proc, UIntPtr id,
        UIntPtr refData);

    [LibraryImport("comctl32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static unsafe partial bool RemoveWindowSubclass(IntPtr hwnd,
        delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr, IntPtr, UIntPtr, UIntPtr, IntPtr> proc, UIntPtr id);

    [LibraryImport("comctl32.dll")]
    public static partial IntPtr DefSubclassProc(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam);

    // ---- COM через vtable: IUnknown 0..2, IShellFolder.GetUIObjectOf 10, IContextMenu 3..5, IContextMenu2 6, IContextMenu3 7

    public static unsafe int QueryInterface(IntPtr unknown, in Guid iid, out IntPtr result)
    {
        fixed (Guid* riid = &iid)
        fixed (IntPtr* ppv = &result)
            return ((delegate* unmanaged[Stdcall]<IntPtr, Guid*, IntPtr*, int>)(*(void***)unknown)[0])(unknown, riid, ppv);
    }

    public static unsafe void Release(IntPtr unknown)
    {
        if (unknown != IntPtr.Zero) ((delegate* unmanaged[Stdcall]<IntPtr, uint>)(*(void***)unknown)[2])(unknown);
    }

    public static unsafe int GetUIObjectOf(IntPtr folder, IntPtr hwnd, IntPtr[] children, in Guid iid,
        out IntPtr result)
    {
        fixed (IntPtr* apidl = children)
        fixed (Guid* riid = &iid)
        fixed (IntPtr* ppv = &result)
            return ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, IntPtr*, Guid*, uint*, IntPtr*, int>)
                (*(void***)folder)[10])(folder, hwnd, (uint)children.Length, apidl, riid, null, ppv);
    }

    public static unsafe int QueryContextMenu(IntPtr menu, IntPtr hmenu, uint index, uint first, uint last, uint flags) =>
        ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, uint, uint, uint, int>)(*(void***)menu)[3])(
            menu, hmenu, index, first, last, flags);

    public static unsafe int InvokeCommand(IntPtr menu, ref InvokeCommandInfoEx info)
    {
        fixed (InvokeCommandInfoEx* p = &info)
            return ((delegate* unmanaged[Stdcall]<IntPtr, InvokeCommandInfoEx*, int>)(*(void***)menu)[4])(menu, p);
    }

    public static unsafe int HandleMenuMsg(IntPtr menu, uint message, IntPtr wParam, IntPtr lParam) =>
        ((delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr, IntPtr, int>)(*(void***)menu)[6])(
            menu, message, wParam, lParam);

    public static unsafe int HandleMenuMsg2(IntPtr menu, uint message, IntPtr wParam, IntPtr lParam, out IntPtr result)
    {
        fixed (IntPtr* p = &result)
            return ((delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr, IntPtr, IntPtr*, int>)(*(void***)menu)[7])(
                menu, message, wParam, lParam, p);
    }
}
