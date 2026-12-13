using CommunityToolkit.Mvvm.ComponentModel;
using Tandem.App.Resources;
using Tandem.App.Services;
using Tandem.Core.Listing;
using Tandem.Core.Tools;
using Tandem.Core.Vfs;

namespace Tandem.App.ViewModels;

/// <summary>
/// One row of a panel: a directory entry, or the ".." link to the parent folder. Rows are built off the UI thread in
/// bulk, so the display texts are formatted on first read and remembered, not in the constructor.
/// </summary>
public sealed partial class EntryRowViewModel : ObservableObject
{
    private const string ParentLinkName = "..";

    private string? _name;
    private string? _extension;
    private string? _sizeText;
    private string? _dateText;
    private string? _modeText;
    private string? _foldedName;
    private string? _locationText;
    private readonly Func<VfsPath, string>? _displayPathOf;
    private bool _isSelected;
    private bool _isCut;
    private InlineRenameViewModel? _rename;

    public EntryRowViewModel(FileEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        Entry = entry;
    }

    /// <summary>A row for an entry that lies outside the folder shown; <paramref name="displayPathOf"/> gives its
    /// folder as the user reads it, when <see cref="LocationText"/> is first read (on the UI thread).</summary>
    public EntryRowViewModel(FileEntry entry, Func<VfsPath, string> displayPathOf) : this(entry)
    {
        ArgumentNullException.ThrowIfNull(displayPathOf);
        _displayPathOf = displayPathOf;
    }

    private EntryRowViewModel()
    {
        IsParentLink = true;
        _name = ParentLinkName;
        _extension = "";
        _sizeText = "";
        _dateText = "";
        _modeText = "";
    }

    /// <summary>A row for the ".." link.</summary>
    public static EntryRowViewModel CreateParentLink() => new();

    /// <summary>The entry; null for the ".." row.</summary>
    public FileEntry? Entry { get; }

    public bool IsParentLink { get; }

    /// <summary>A directory, a link to a directory, or "..": opening the row changes the folder.</summary>
    public bool IsDirectoryLike => IsParentLink || Entry!.IsDirectoryLike;

    /// <summary>The row shows the hidden icon: the provider reports the entry hidden (a dot-name, the macOS UF_HIDDEN
    /// flag, the Windows Hidden attribute), or the name starts with "." (".git", ".vs", ".gitignore") even without
    /// the Windows Hidden attribute. Only the look: whether the panel lists the entry stays the provider's call.
    /// Never true for "..".</summary>
    public bool IsHidden => !IsParentLink && (Entry!.IsHidden || IsDotName(Entry.Name));

    private static bool IsDotName(string name) => name.Length > 1 && name[0] == '.' && name != "..";

    /// <summary>The full name, extension included; a link shows its own name.</summary>
    public string Name => _name ??= Entry!.Name;

    public string Extension => _extension ??= Entry!.Extension;

    /// <summary>The name less "." and <see cref="Extension"/>, for the views that show the extension separately;
    /// the whole name when there is no extension (folders, "..", ".profile").</summary>
    public string NameWithoutExtension => Extension.Length == 0 ? Name : Name[..^(Extension.Length + 1)];

    public string Suffix => Extension.Length == 0 ? "" : "." + Extension;

    /// <summary>The type of glyph drawn beside a file. Like the other display properties, only evaluated for
    /// visible rows. A literal filename without an extension is still a file.</summary>
    public string IconKind => IsParentLink ? "parent" : IsDirectoryLike ? "folder" : Extension.ToLowerInvariant() switch
    {
        "pdf" => "pdf",
        "png" or "jpg" or "jpeg" or "webp" or "gif" or "svg" or "fig" or "tif" or "tiff" or "ico" or "heic" or "bmp" => "image",
        "mov" or "avi" or "webm" or "mp4" or "m4v" or "mkv" => "video",
        "mp3" or "flac" or "wav" or "m4a" or "ogg" or "aac" => "audio",
        "doc" or "docx" or "md" or "odt" or "rtf" or "pages" => "doc",
        "zip" or "tar" or "bz2" or "gz" or "tgz" or "7z" or "rar" or "xz" => "archive",
        "xls" or "xlsx" or "csv" or "tsv" or "ods" or "numbers" => "sheet",
        "html" or "json" or "cs" or "xml" or "axaml" or "css" or "js" or "ts" or "py" or "rs" or "sh" or "yml" or "yaml" => "code",
        _ => "file"
    };

    /// <summary>"" for an entry of the folder shown; for one that lies elsewhere (<see cref="IsForeign"/>, e.g. a
    /// search result), its folder as the user reads it.</summary>
    public string LocationText => _locationText ??= _displayPathOf is { } displayPathOf
        ? displayPathOf(Entry!.Path.Parent ?? Entry.Path)
        : "";

    /// <summary>The entry does not lie in the folder the panel shows: its path's parent is another folder.</summary>
    public bool IsForeign => _displayPathOf is not null;

    /// <summary>The size for files; the word "Folder" for folders and links to folders; empty for "..".</summary>
    public string SizeText => IsSizing ? Loc.Get("FolderSize_Computing") : FolderSize is { } size
        ? size.Unreadable > 0 ? Loc.Format("FolderSize_AtLeast", SizeFormatter.Format(size.Bytes))
            : SizeFormatter.Format(size.Bytes)
        : _sizeText ??= IsDirectoryLike ? Loc.Get("Panel_Folder") : SizeFormatter.Format(Entry!.Size);

    public FolderSize? FolderSize { get; private set; }
    public bool IsSizing { get; private set; }

    internal void ApplyFolderSize(FolderSize? size, bool sizing)
    {
        if (FolderSize == size && IsSizing == sizing) return;
        if (FolderSize != size)
        {
            FolderSize = size;
            OnPropertyChanged(nameof(FolderSize));
        }
        if (IsSizing != sizing)
        {
            IsSizing = sizing;
            OnPropertyChanged(nameof(IsSizing));
        }
        OnPropertyChanged(nameof(SizeText));
    }

    /// <summary>The modification time as short date and time in the current language; empty for "..".</summary>
    public string DateText => _dateText ??= Entry!.Modified.ToLocalTime().ToString("g", Loc.Culture);

    // Abbreviate the year in the list and retain the full local time in the tooltip.
    public string ListDate => Entry?.Modified.ToLocalTime().ToString(
        Loc.Language == "ru" ? "dd.MM.yy  HH:mm" : "MM/dd/yy  HH:mm", Loc.Culture) ?? "";
    public string CompactDate => Entry?.Modified.ToLocalTime().ToString(
        Loc.Language == "ru" ? "dd.MM.yy" : "MM/dd/yy", Loc.Culture) ?? "";

    /// <summary>The permissions as nine characters, e.g. "rwxr-xr-x"; empty when the entry has no mode.</summary>
    public string ModeText => _modeText ??= Entry!.Mode is { } mode ? FormatMode(mode) : "";

    /// <summary>Whether the row is marked. The ".." row refuses to be marked: setting true leaves it false. A change
    /// made here (e.g. by the view's binding) is reported to the panel listing the row, which keeps its totals.</summary>
    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (SetSelectedSilently(value)) SelectionChanged?.Invoke(this);
        }
    }

    /// <summary>Элемент вырезан в буфер (Ctrl+X) и ещё не вставлен: строка показывается приглушённо. Задаёт панель
    /// (<see cref="PanelViewModel.SetCutPaths"/>).</summary>
    public bool IsCut
    {
        get => _isCut;
        internal set => SetProperty(ref _isCut, value);
    }

    /// <summary>The inline name editor open on this row (Shift+F6); null when the row shows its name.</summary>
    public InlineRenameViewModel? Rename
    {
        get => _rename;
        internal set
        {
            if (SetProperty(ref _rename, value)) OnPropertyChanged(nameof(IsRenaming));
        }
    }

    public bool IsRenaming => _rename is not null;

    /// <summary>The panel whose rows include this one hears every change made through <see cref="IsSelected"/>;
    /// null while the row is not shown. UI thread only.</summary>
    internal Action<EntryRowViewModel>? SelectionChanged { get; set; }

    /// <summary>Changes the mark without reporting to the panel, for the panel's own bulk changes; still raises
    /// <see cref="ObservableObject.PropertyChanged"/> for the view. True when the mark changed.</summary>
    internal bool SetSelectedSilently(bool value)
    {
        if (value && IsParentLink)
        {
            OnPropertyChanged(nameof(IsSelected)); // a binding that pushed true reads false back
            return false;
        }
        if (_isSelected == value) return false;
        _isSelected = value;
        OnPropertyChanged(nameof(IsSelected));
        return true;
    }

    /// <summary>The bytes the row adds to a selection's size: the size of a file, 0 for anything directory-like.</summary>
    internal long SelectableBytes => IsDirectoryLike ? FolderSize?.Bytes ?? 0 : Entry!.Size;

    /// <summary><see cref="Name"/> folded as the sorter folds it, for matching typed text.</summary>
    internal string FoldedName => _foldedName ??= EntrySorter.Fold(Name);

    private static string FormatMode(UnixFileMode mode) => string.Create(9, mode, static (chars, m) =>
    {
        chars[0] = Has(m, UnixFileMode.UserRead) ? 'r' : '-';
        chars[1] = Has(m, UnixFileMode.UserWrite) ? 'w' : '-';
        chars[2] = Execute(m, UnixFileMode.UserExecute, UnixFileMode.SetUser, 's');
        chars[3] = Has(m, UnixFileMode.GroupRead) ? 'r' : '-';
        chars[4] = Has(m, UnixFileMode.GroupWrite) ? 'w' : '-';
        chars[5] = Execute(m, UnixFileMode.GroupExecute, UnixFileMode.SetGroup, 's');
        chars[6] = Has(m, UnixFileMode.OtherRead) ? 'r' : '-';
        chars[7] = Has(m, UnixFileMode.OtherWrite) ? 'w' : '-';
        chars[8] = Execute(m, UnixFileMode.OtherExecute, UnixFileMode.StickyBit, 't');
    });

    private static bool Has(UnixFileMode mode, UnixFileMode bit) => (mode & bit) != 0;

    // As ls shows it: the special bit replaces the execute character, lower case when execute is also set.
    private static char Execute(UnixFileMode mode, UnixFileMode execute, UnixFileMode special, char specialChar) =>
        (Has(mode, execute), Has(mode, special)) switch
        {
            (true, true) => specialChar,
            (false, true) => char.ToUpperInvariant(specialChar),
            (true, false) => 'x',
            _ => '-',
        };
}
