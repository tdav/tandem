using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Tandem.Core.Platform;
using Tandem.Platform.Windows.Interop;
using Tandem.Core.Settings;

namespace Tandem.Platform.Windows;

/// <summary>
/// Hands items to the Windows shell with <see cref="Process.Start(ProcessStartInfo)"/>: the default application
/// through ShellExecute, Notepad as the text editor, Explorer to reveal an item, Windows Terminal (<c>wt.exe -d</c>)
/// (when chosen and on the PATH), <c>cmd.exe</c> (when chosen) or else PowerShell (<c>pwsh.exe</c> when on the PATH, otherwise <c>powershell.exe</c>) to open a terminal. ShellExecute gives its verdict when it is
/// called, so a launch that fails (no application, an item that is gone) throws an <see cref="IOException"/> at once
/// and a launch that returns has succeeded. There is no list of applications for an item (<see cref="GetAppsFor"/>
/// is empty) and no Full Disk Access to grant.
/// </summary>
public sealed class WinShellIntegration : IShellIntegration
{
    private readonly Action<ProcessStartInfo> _start;
    private readonly Func<string, string?> _findOnPath;

    public WinShellIntegration() : this(StartProcess, FindOnPath) { }

    /// <summary>For tests: another way to start a process, and to find an executable on the PATH.</summary>
    internal WinShellIntegration(Action<ProcessStartInfo> start, Func<string, string?> findOnPath)
    {
        _start = start ?? throw new ArgumentNullException(nameof(start));
        _findOnPath = findOnPath ?? throw new ArgumentNullException(nameof(findOnPath));
    }

    public Task OpenDefault(string path)
    {
        WinPath.RequireAbsolute(path, nameof(path));
        return Launch(new ProcessStartInfo(path) { UseShellExecute = true });
    }

    public Task OpenInTextEditor(string path)
    {
        WinPath.RequireAbsolute(path, nameof(path));
        return Launch(new ProcessStartInfo("notepad.exe") { ArgumentList = { path }, UseShellExecute = true });
    }

    public IReadOnlyList<AppInfo> GetAppsFor(string path)
    {
        WinPath.RequireAbsolute(path, nameof(path));
        return [];
    }

    public Task OpenWith(string path, AppInfo app)
    {
        WinPath.RequireAbsolute(path, nameof(path));
        ArgumentNullException.ThrowIfNull(app);
        WinPath.RequireAbsolute(app.BundlePath, nameof(app));
        return Launch(new ProcessStartInfo(app.BundlePath) { ArgumentList = { path }, UseShellExecute = true });
    }

    public Task RevealInFinder(string path)
    {
        WinPath.RequireAbsolute(path, nameof(path));
        // Explorer reads its own command line, not argv: the switch and the quoted path are one argument.
        return Launch(new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"") { UseShellExecute = true });
    }

    public Task OpenTerminal(string directory, TerminalChoice terminal)
    {
        WinPath.RequireAbsolute(directory, nameof(directory));
        // Shell-executed, so a console program gets a console window of its own.
        if (terminal == TerminalChoice.WindowsTerminal && _findOnPath("wt.exe") is { } wt)
            return Launch(new ProcessStartInfo(wt) { ArgumentList = { "-d", directory }, UseShellExecute = true });
        if (terminal == TerminalChoice.Cmd)
            return Launch(new ProcessStartInfo("cmd.exe") { WorkingDirectory = directory, UseShellExecute = true });
        // The default (and Windows Terminal when it is not installed): PowerShell 7 if present, else Windows PowerShell.
        var powerShell = _findOnPath("pwsh.exe") ?? "powershell.exe";
        return Launch(new ProcessStartInfo(powerShell) { WorkingDirectory = directory, UseShellExecute = true });
    }

    public Task OpenFullDiskAccessSettings() => Task.CompletedTask;

    public bool HasSystemMenu => true;

    /// <summary>Меню Проводника (IContextMenu папки-родителя) у указателя мыши, над активным окном потока. Берутся
    /// элементы той же папки, что и первый: оболочка строит одно меню только для соседей. С Shift — расширенные
    /// команды, как в Проводнике. Подменю «Отправить», «Открыть с помощью» рисует само меню: сообщения окна-владельца
    /// на время показа уходят ему (IContextMenu2/3).</summary>
    public unsafe void ShowSystemMenu(IReadOnlyList<string> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        if (paths.Count == 0) return;
        foreach (var path in paths) WinPath.RequireAbsolute(path, nameof(paths));
        var parent = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(paths[0]));
        var siblings = paths.Where(p => Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(p)) == parent).ToArray();

        var pidls = new List<IntPtr>();
        IntPtr folder = 0, menu = 0, menu2 = 0, menu3 = 0, hmenu = 0;
        var hwnd = ShellMenu.GetActiveWindow();
        var subclassed = false;
        try
        {
            foreach (var path in siblings)
            {
                Check(ShellMenu.SHParseDisplayName(path, 0, out var pidl, 0, out _));
                pidls.Add(pidl);
            }
            Check(ShellMenu.SHBindToParent(pidls[0], ShellMenu.IID_IShellFolder, out folder, out _));
            var children = pidls.Select(ShellMenu.ILFindLastID).ToArray();
            Check(ShellMenu.GetUIObjectOf(folder, hwnd, children, ShellMenu.IID_IContextMenu, out menu));
            ShellMenu.QueryInterface(menu, ShellMenu.IID_IContextMenu2, out menu2);
            ShellMenu.QueryInterface(menu, ShellMenu.IID_IContextMenu3, out menu3);

            hmenu = ShellMenu.CreatePopupMenu();
            var extended = ShellMenu.GetKeyState(ShellMenu.VK_SHIFT) < 0 ? ShellMenu.CMF_EXTENDEDVERBS : 0;
            Check(ShellMenu.QueryContextMenu(menu, hmenu, 0, ShellMenu.FirstCommand, ShellMenu.LastCommand,
                ShellMenu.CMF_NORMAL | ShellMenu.CMF_EXPLORE | extended));

            // Окну-владельцу на время показа: сообщения подменю — тому интерфейсу меню, что их понимает.
            var handler = menu3 != 0 ? menu3 : menu2;
            if (hwnd != 0 && handler != 0)
                subclassed = ShellMenu.SetWindowSubclass(hwnd, &MenuOwnerProc, (UIntPtr)(menu3 != 0 ? 3u : 2u),
                    (UIntPtr)(nuint)handler);

            ShellMenu.GetCursorPos(out var point);
            var command = ShellMenu.TrackPopupMenuEx(hmenu, ShellMenu.TPM_RETURNCMD | ShellMenu.TPM_RIGHTBUTTON,
                point.X, point.Y, hwnd, 0);
            if (command < ShellMenu.FirstCommand) return;

            var verb = (IntPtr)(command - ShellMenu.FirstCommand); // MAKEINTRESOURCE: номер, а не строка
            var directory = Marshal.StringToHGlobalUni(parent);
            try
            {
                var info = new ShellMenu.InvokeCommandInfoEx
                {
                    Size = (uint)sizeof(ShellMenu.InvokeCommandInfoEx),
                    Mask = ShellMenu.CMIC_MASK_UNICODE | ShellMenu.CMIC_MASK_PTINVOKE,
                    Hwnd = hwnd,
                    Verb = verb,
                    VerbW = verb,
                    DirectoryW = directory,
                    Show = ShellMenu.SW_SHOWNORMAL,
                    Invoke = point,
                };
                Check(ShellMenu.InvokeCommand(menu, ref info));
            }
            finally
            {
                Marshal.FreeHGlobal(directory);
            }
        }
        finally
        {
            if (subclassed)
            {
                ShellMenu.RemoveWindowSubclass(hwnd, &MenuOwnerProc, (UIntPtr)2u);
                ShellMenu.RemoveWindowSubclass(hwnd, &MenuOwnerProc, (UIntPtr)3u);
            }
            if (hmenu != 0) ShellMenu.DestroyMenu(hmenu);
            ShellMenu.Release(menu3);
            ShellMenu.Release(menu2);
            ShellMenu.Release(menu);
            ShellMenu.Release(folder);
            foreach (var pidl in pidls) Marshal.FreeCoTaskMem(pidl);
        }

        static void Check(int hr)
        {
            // Отмена пользователем (ERROR_CANCELLED) — не ошибка: меню просто ничего не сделало.
            if (hr < 0 && hr != unchecked((int)0x800704C7)) throw new IOException(Marshal.GetExceptionForHR(hr)!.Message);
        }
    }

    /// <summary>Подкласс окна-владельца на время меню: отрисовку и раскрытие подменю отдаёт IContextMenu2/3
    /// (<paramref name="refData"/>; <paramref name="id"/> — какой из них), остальное — окну.</summary>
    [UnmanagedCallersOnly(CallConvs = [typeof(System.Runtime.CompilerServices.CallConvStdcall)])]
    private static IntPtr MenuOwnerProc(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam, UIntPtr id,
        UIntPtr refData)
    {
        if (message is ShellMenu.WM_INITMENUPOPUP or ShellMenu.WM_DRAWITEM or ShellMenu.WM_MEASUREITEM
            or ShellMenu.WM_MENUCHAR)
        {
            var handler = (IntPtr)(nint)(nuint)refData;
            if ((nuint)id == 3)
            {
                if (ShellMenu.HandleMenuMsg2(handler, message, wParam, lParam, out var result) >= 0) return result;
            }
            else if (ShellMenu.HandleMenuMsg(handler, message, wParam, lParam) >= 0)
            {
                return message == ShellMenu.WM_INITMENUPOPUP ? 0 : 1;
            }
        }
        return ShellMenu.DefSubclassProc(hwnd, message, wParam, lParam);
    }

    /// <exception cref="IOException">The program could not be started (its message is the system's).</exception>
    private Task Launch(ProcessStartInfo info)
    {
        try
        {
            _start(info);
        }
        catch (Win32Exception e)
        {
            throw new IOException(e.Message, e);
        }
        return Task.CompletedTask;
    }

    private static void StartProcess(ProcessStartInfo info) => Process.Start(info)?.Dispose();

    /// <summary>The full path of <paramref name="fileName"/> in a directory on the PATH (an app execution alias
    /// such as <c>wt.exe</c> in WindowsApps counts), or null.</summary>
    private static string? FindOnPath(string fileName)
    {
        foreach (var directory in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator,
                     StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            try
            {
                var candidate = Path.Combine(Environment.ExpandEnvironmentVariables(directory.Trim('"')), fileName);
                if (Path.IsPathFullyQualified(candidate) && File.Exists(candidate)) return candidate;
            }
            catch (ArgumentException)
            {
                // A malformed PATH entry.
            }
        }
        return null;
    }
}
