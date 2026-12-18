namespace Tandem.Core.Vfs.Local;

/// <summary>How the running system spells local paths.</summary>
public enum LocalPathStyle
{
    /// <summary>macOS: the OS path is the VFS path itself.</summary>
    Unix,

    /// <summary>Windows: a drive is the first VFS segment (<c>C:\a</c> is <c>/C:/a</c>), a share is
    /// <c>/UNC/server/share/...</c>, and the VFS root <c>/</c> is the list of drives, with no OS path of its
    /// own.</summary>
    Windows,
}

/// <summary>Converts between OS path strings and the '/'-rooted paths of the local provider's
/// <see cref="VfsPath"/>. On <see cref="LocalPathStyle.Unix"/> both directions are the identity.</summary>
public static class LocalPath
{
    /// <summary>The first segment of a UNC path in VFS form: <c>/UNC/server/share</c>.</summary>
    public const string UncSegment = "UNC";

    /// <summary>The style of the running system.</summary>
    public static LocalPathStyle Current { get; } =
        OperatingSystem.IsWindows() ? LocalPathStyle.Windows : LocalPathStyle.Unix;

    /// <summary>The VFS form of an absolute OS path (not yet normalized: <see cref="VfsPath"/> does that). A string
    /// that already starts with '/' is taken as VFS form; on Windows only its drive letter is upper-cased.</summary>
    /// <exception cref="ArgumentException">A relative or drive-relative (<c>C:foo</c>) Windows path.</exception>
    public static string FromOs(string os, LocalPathStyle style)
    {
        ArgumentNullException.ThrowIfNull(os);
        if (style == LocalPathStyle.Unix) return os;

        if (os.StartsWith('/')) return UpperDrive(os);
        if (os.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase)) os = @"\\" + os[8..];
        else if (os.StartsWith(@"\\?\", StringComparison.Ordinal) || os.StartsWith(@"\\.\", StringComparison.Ordinal))
            os = os[4..];

        if (os.StartsWith(@"\\", StringComparison.Ordinal))
            return "/" + UncSegment + "/" + os[2..].Replace('\\', '/');
        if (os.Length >= 2 && char.IsAsciiLetter(os[0]) && os[1] == ':' && (os.Length == 2 || os[2] is '\\' or '/'))
            return "/" + char.ToUpperInvariant(os[0]) + ":" + os[2..].Replace('\\', '/');
        throw new ArgumentException($"Path must be absolute: '{os}'.", nameof(os));
    }

    /// <summary>The OS path of a normalized local VFS path. <c>/C:</c> is <c>C:\</c> (with the backslash: a bare
    /// <c>C:</c> means the current directory of drive C).</summary>
    /// <exception cref="VfsException">On Windows: the root <c>/</c>, an incomplete share (<c>/UNC/server</c>) or a
    /// first segment that is not a drive. None of them is a place on disk.</exception>
    public static string ToOs(string vfs, LocalPathStyle style) =>
        TryToOs(vfs, style) ?? throw new VfsException($"'{vfs}' has no Windows path.");

    /// <summary>As <see cref="ToOs"/>, but null where it throws.</summary>
    public static string? TryToOs(string vfs, LocalPathStyle style)
    {
        ArgumentNullException.ThrowIfNull(vfs);
        if (style == LocalPathStyle.Unix) return vfs;

        var segments = vfs.Split('/', StringSplitOptions.RemoveEmptyEntries);
        // A name holding '\\' or ':' (legal on a Unix server or in a Unix file name) would become a separator or an
        // alternate stream on Windows: "..\\..\\x" would climb out of the folder. Such a path has no Windows form.
        if (segments.Length >= 1 && IsDriveSegment(segments[0]))
            return segments.Skip(1).Any(HoldsSeparator) ? null
                : segments.Length == 1 ? segments[0] + @"\" : string.Join('\\', segments);
        if (segments.Length >= 3 && segments[0] == UncSegment)
            return segments.Skip(1).Any(HoldsSeparator) ? null : @"\\" + string.Join('\\', segments[1..]);
        return null;
    }

    /// <summary>The OS path of a local <paramref name="path"/> on the running system, for the system's services
    /// (trash, shell, copy, processes). A path with no Windows form — the drive list "/", or the made-up paths of a
    /// test double standing in for the disk — is passed on as it is; the disk itself (the local provider) refuses
    /// such paths.</summary>
    /// <exception cref="ArgumentException">The path belongs to another provider.</exception>
    public static string ToOsPath(this VfsPath path)
    {
        if (!string.Equals(path.ProviderId, VfsPath.LocalProviderId, StringComparison.Ordinal))
            throw new ArgumentException($"Path '{path}' is not a local path.", nameof(path));
        if (TryToOs(path.Path, Current) is { } os) return os;
        var first = path.Path.Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        if (first is not null && (IsDriveSegment(first) || first == UncSegment))
            throw new VfsException($"'{path.Path}' has no Windows path."); // a name with '\\' or ':' on a real drive
        return path.Path;
    }

    /// <summary>The path as the user reads it: the OS form; a path without one (on Windows the drive list "/",
    /// which typed back leads to it) as it is.</summary>
    public static string Display(string vfs, LocalPathStyle style) => TryToOs(vfs, style) ?? vfs;

    /// <summary>A local path as the user reads it on the running system
    /// (<see cref="Display(string, LocalPathStyle)"/>); any other provider's path as it is. For hosted providers
    /// (archives) prefer <see cref="ProviderRegistry.DisplayPath"/>, which names the host too.</summary>
    public static string Display(this VfsPath path) =>
        path.ProviderId == VfsPath.LocalProviderId ? Display(path.Path, Current) : path.Path;

    /// <summary>A path the user typed, made absolute when it is absolute or starts with the home folder: "~",
    /// "~/x" (on Windows also "~\x"), an absolute OS path or a '/'-rooted VFS path. Null for a relative path
    /// (including "~other" and, on Windows, a drive-relative "C:x"). The result is OS or VFS form, which
    /// <see cref="VfsPath"/> accepts for the local provider.</summary>
    public static string? ExpandTyped(string text, string homeDirectory, LocalPathStyle style)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(homeDirectory);
        var windows = style == LocalPathStyle.Windows;
        if (text == "~") return windows ? homeDirectory : homeDirectory.TrimEnd('/') is { Length: > 0 } h ? h : "/";
        if (text.StartsWith("~/", StringComparison.Ordinal) || (windows && text.StartsWith(@"~\", StringComparison.Ordinal)))
        {
            var home = homeDirectory.TrimEnd('/', windows ? '\\' : '/');
            return windows ? home + "\\" + text[2..].Replace('/', '\\') : home + "/" + text[2..];
        }
        if (text.StartsWith('/')) return text;
        if (!windows) return null;
        if (text.StartsWith(@"\\", StringComparison.Ordinal)) return text;
        return text.Length >= 2 && char.IsAsciiLetter(text[0]) && text[1] == ':' &&
               (text.Length == 2 || text[2] is '\\' or '/')
            ? text
            : null;
    }

    /// <summary>A relative path the user typed, with '/' separators (on Windows '\' is a separator too).</summary>
    public static string RelativeToVfs(string text, LocalPathStyle style) =>
        style == LocalPathStyle.Windows ? text.Replace('\\', '/') : text;

    /// <summary>True when typed text ends with a separator ("put it in this folder").</summary>
    public static bool EndsWithSeparator(string text, LocalPathStyle style) =>
        text.EndsWith('/') || (style == LocalPathStyle.Windows && text.EndsWith('\\'));

    /// <summary>Where a link in <paramref name="parent"/> (a VFS path) leads: an absolute target as it is (on Windows
    /// a drive or share path, which <see cref="VfsPath"/> converts for the local provider), a relative one joined to
    /// the parent with '/' (on Windows '\\' separators become '/'). The result is not normalized yet.</summary>
    public static string JoinLinkTarget(string parent, string target, LocalPathStyle style)
    {
        ArgumentNullException.ThrowIfNull(parent);
        ArgumentNullException.ThrowIfNull(target);
        if (target.StartsWith('/')) return target;
        if (style == LocalPathStyle.Windows)
        {
            if (ExpandTyped(target, "", style) is { } absolute && !target.StartsWith('~')) return absolute;
            target = target.Replace('\\', '/');
        }
        return parent + "/" + target;
    }

    private static readonly HashSet<string> ReservedWindowsNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    /// <summary>True when Windows can hold <paramref name="name"/> as a file name: none of <c>\ / : * ? " &lt; &gt; |</c>
    /// or a control character, not a device name (CON, NUL, COM1 … with or without an extension), and no trailing dot
    /// or space (Windows drops them silently).</summary>
    public static bool IsWindowsName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (name.Length == 0 || name.EndsWith('.') || name.EndsWith(' ')) return false;
        foreach (var c in name)
            if (c < ' ' || c is '\\' or '/' or ':' or '*' or '?' or '"' or '<' or '>' or '|') return false;
        var dot = name.IndexOf('.');
        return !ReservedWindowsNames.Contains(dot < 0 ? name : name[..dot]);
    }

    private static bool HoldsSeparator(string segment) => segment.Contains('\\') || segment.Contains(':');

    /// <summary>True for a path that is a whole volume or more, never one item on it: the root "/" (on Windows the
    /// drive list), on Windows also a drive (<c>/C:</c>) and a share or server (<c>/UNC/srv/share</c>). Such a path
    /// is never deleted, moved or renamed.</summary>
    public static bool IsVolumeRoot(string vfs, LocalPathStyle style)
    {
        ArgumentNullException.ThrowIfNull(vfs);
        if (vfs == "/") return true;
        if (style != LocalPathStyle.Windows) return false;
        var segments = vfs.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return (segments.Length == 1 && IsDriveSegment(segments[0])) ||
               (segments.Length is >= 1 and <= 3 && segments[0] == UncSegment);
    }

    /// <summary>True for a local path that is a whole volume on the running system (see
    /// <see cref="IsVolumeRoot(string, LocalPathStyle)"/>); false for any other provider's path.</summary>
    public static bool IsVolumeRoot(VfsPath path) =>
        path.ProviderId == VfsPath.LocalProviderId && IsVolumeRoot(path.Path, Current);

    /// <summary>Корень тома для локального VFS-пути: на Windows — диск (<c>/C:</c>) или сетевая шара
    /// (<c>/UNC/server/share</c>), в остальных случаях (Unix и тестовые пути) — <c>/</c>.</summary>
    public static string VolumeRootOf(string vfs, LocalPathStyle style)
    {
        ArgumentNullException.ThrowIfNull(vfs);
        if (style != LocalPathStyle.Windows) return "/";
        var segments = vfs.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length >= 1 && IsDriveSegment(segments[0]))
            return "/" + segments[0];
        if (segments.Length >= 3 && segments[0] == UncSegment)
            return "/" + UncSegment + "/" + segments[1] + "/" + segments[2];
        return "/";
    }

    /// <summary>Корень тома для пути в текущей ОС.</summary>
    public static VfsPath VolumeRootOf(VfsPath path) =>
        path.ProviderId == VfsPath.LocalProviderId
            ? path with { Path = VolumeRootOf(path.Path, Current) }
            : path with { Path = "/" };

    /// <summary>True for a VFS path that is exactly a drive (<c>/C:</c>).</summary>
    public static bool IsDriveRoot(string vfs) =>
        vfs.Length == 3 && vfs[0] == '/' && IsDriveSegment(vfs[1..]);

    /// <summary>True for a drive segment such as <c>C:</c>.</summary>
    public static bool IsDriveSegment(string segment) =>
        segment.Length == 2 && char.IsAsciiLetter(segment[0]) && segment[1] == ':';

    private static string UpperDrive(string vfs) =>
        vfs.Length >= 3 && IsDriveSegment(vfs.Substring(1, 2)) && (vfs.Length == 3 || vfs[3] == '/')
            ? "/" + char.ToUpperInvariant(vfs[1]) + vfs[2..]
            : vfs;
}
