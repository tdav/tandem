using System.Runtime.InteropServices;

namespace Tandem.Platform.Windows.Interop;

/// <summary>shell32's file operation (shellapi.h).</summary>
internal static partial class Shell32
{
    public const uint FO_DELETE = 0x3;

    public const ushort FOF_SILENT = 0x0004;
    public const ushort FOF_NOCONFIRMATION = 0x0010;
    public const ushort FOF_ALLOWUNDO = 0x0040;
    public const ushort FOF_NOCONFIRMMKDIR = 0x0200;
    public const ushort FOF_NOERRORUI = 0x0400;
    public const ushort FOF_WANTNUKEWARNING = 0x4000;

    /// <summary>SHFILEOPSTRUCTW. shellapi.h packs it to 1 byte on 32-bit Windows only; on x64 it has the natural
    /// layout, which is what <see cref="LayoutKind.Sequential"/> gives (56 bytes: fFlags at 32, the BOOL at 36).
    /// The strings are passed as pointers: <see cref="From"/> must be double-NUL terminated.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ShFileOpStruct
    {
        public IntPtr Hwnd;
        public uint Func;
        public IntPtr From;
        public IntPtr To;
        public ushort Flags;
        public int AnyOperationsAborted;
        public IntPtr NameMappings;
        public IntPtr ProgressTitle;
    }

    [LibraryImport("shell32.dll", EntryPoint = "SHFileOperationW")]
    public static partial int SHFileOperation(ref ShFileOpStruct fileOp);

    // ---- Хранилище свойств окна (shellapi.h, propsys.h, propkey.h): System.AppUserModel.ID задаёт группу на
    // панели задач. IPropertyStore вызывается через vtable: 0..2 IUnknown, 5 GetValue, 6 SetValue, 7 Commit.

    public static readonly Guid IID_IPropertyStore = new("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99");
    public static readonly PropertyKey PKEY_AppUserModel_ID = new(new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), 5);
    public const ushort VT_LPWSTR = 31;

    [StructLayout(LayoutKind.Sequential)]
    public readonly struct PropertyKey(Guid formatId, uint propertyId)
    {
        public readonly Guid FormatId = formatId;
        public readonly uint PropertyId = propertyId;
    }

    /// <summary>PROPVARIANT: тип в первых двух байтах, значение с 8-го. 24 байта — размер на x64; на x86 он 16,
    /// лишний хвост безвреден.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 24)]
    public struct PropVariant
    {
        [FieldOffset(0)] public ushort Type;
        [FieldOffset(8)] public IntPtr Pointer;
    }

    [LibraryImport("shell32.dll")]
    public static partial int SHGetPropertyStoreForWindow(IntPtr hwnd, in Guid iid, out IntPtr store);

    [LibraryImport("ole32.dll")]
    public static partial int PropVariantClear(ref PropVariant value);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool IsWindow(IntPtr hwnd);
}
