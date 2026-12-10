using Avalonia.Headless.XUnit;
using Tandem.App.Commands;
using Tandem.App.Resources;
using Tandem.App.Services;
using Tandem.App.Tests.Integration;
using Tandem.App.Tests.Views;
using Tandem.App.ViewModels;
using Tandem.Core.Settings;
using Tandem.Core.Vfs;
using Tandem.Core.Vfs.InMemory;
using Tandem.Net.Tests.Remote;

namespace Tandem.App.Tests.ViewModels;

/// <summary>Файлы через буфер (Ctrl+C / Ctrl+X / Ctrl+V) с буфером в памяти вместо системного. Обе панели стоят в
/// /home (.., docs, src, README.md, notes.txt, report.pdf); правая, где нужно, переходит в /dst.</summary>
[Collection(LanguageCollection.Name)]
public class ClipboardCommandsTests : LanguageTestBase
{
    private static async Task<(TestApp App, MemoryFileClipboard Clipboard)> StartAsync(InMemoryFileSystem? fs = null,
        AppState? state = null, IReadOnlyList<IFileSystemProvider>? extraProviders = null)
    {
        var clipboard = new MemoryFileClipboard();
        if (fs is null)
        {
            fs = TestApp.DefaultFileSystem();
            fs.AddDirectory("/dst");
        }
        var app = await TestApp.StartAsync(fs, state: state, show: false, extraProviders: extraProviders,
            configureServices: (services, _) => services with { FileClipboard = clipboard });
        return (app, clipboard);
    }

    private static void Cursor(PanelViewModel panel, string name)
    {
        var index = panel.Rows.ToList().FindIndex(r => r.Name == name);
        Assert.True(index >= 0, $"no row {name}");
        panel.CursorIndex = index;
    }

    private static EntryRowViewModel Row(PanelViewModel panel, string name) => panel.Rows.Single(r => r.Name == name);

    private static async Task<bool> Run(TestApp app, string id)
    {
        var ran = await app.Main.Commands.ExecuteAsync(id);
        await app.Main.Files.WhenIdleAsync();
        return ran;
    }

    /// <summary>Правая панель в /dst становится активной: вставка идёт в её папку.</summary>
    private static async Task ToRightDst(TestApp app)
    {
        await app.Right.NavigateToAsync(VfsPath.Local("/dst"));
        app.Main.Workspace.ActiveSide = PanelSide.Right;
    }

    [AvaloniaFact]
    public async Task Copy_SelectedItems_PutsTheirPaths_CutFalse()
    {
        var (app, clipboard) = await StartAsync();
        await using var _ = app;
        app.Left.SelectWhere(e => e.Name is "docs" or "notes.txt");
        Cursor(app.Left, "README.md");

        Assert.True(await Run(app, CommandIds.FileClipboardCopy));

        Assert.Equal(new ClipboardFiles(["/home/docs", "/home/notes.txt"], false), clipboard.Content,
            ClipboardFilesComparer.Instance);
    }

    [AvaloniaFact]
    public async Task Cut_CursorItem_PutsItsPath_CutTrue()
    {
        var (app, clipboard) = await StartAsync();
        await using var _ = app;
        Cursor(app.Left, "notes.txt");

        Assert.True(await Run(app, CommandIds.FileClipboardCut));

        Assert.Equal(new ClipboardFiles(["/home/notes.txt"], true), clipboard.Content, ClipboardFilesComparer.Instance);
    }

    [AvaloniaFact]
    public async Task Copy_CursorOnParentLink_IsDisabled()
    {
        var (app, clipboard) = await StartAsync();
        await using var _ = app;
        Cursor(app.Left, "..");

        Assert.False(app.Main.Commands.CanExecute(CommandIds.FileClipboardCopy));
        Assert.False(app.Main.Commands.CanExecute(CommandIds.FileClipboardCut));
        Assert.False(await Run(app, CommandIds.FileClipboardCopy));
        Assert.Null(clipboard.Content);
    }

    [AvaloniaFact]
    public async Task Copy_InArchiveOrServerPanel_IsDisabled()
    {
        var server = new FakeRemoteServer();
        server.AddFile("/www/index.html", "<p>");
        await using var remote = ServerScenarioTests.Provider(server);
        // Не локальный провайдер в памяти стоит за архив: у обоих пути не на локальном диске.
        var archive = new InMemoryFileSystem("mem-archive");
        archive.AddFile("/inside.txt", "x");
        var (app, clipboard) = await StartAsync(extraProviders: [remote, archive]);
        await using var _ = app;

        await app.Left.NavigateToAsync(remote.Root with { Path = "/www" });
        Cursor(app.Left, "index.html");
        Assert.False(app.Main.Commands.CanExecute(CommandIds.FileClipboardCopy));
        Assert.False(app.Main.Commands.CanExecute(CommandIds.FileClipboardCut));

        await app.Left.NavigateToAsync(new VfsPath("mem-archive", "/"));
        Cursor(app.Left, "inside.txt");
        Assert.False(app.Main.Commands.CanExecute(CommandIds.FileClipboardCopy));
        Assert.False(app.Main.Commands.CanExecute(CommandIds.FileClipboardCut));
        Assert.Null(clipboard.Content);
    }

    [AvaloniaFact]
    public async Task Cut_MarksRowsAsCut()
    {
        var (app, _) = await StartAsync();
        await using var __ = app;
        app.Left.SelectWhere(e => e.Name is "docs" or "notes.txt");

        await Run(app, CommandIds.FileClipboardCut);

        Assert.True(Row(app.Left, "docs").IsCut);
        Assert.True(Row(app.Left, "notes.txt").IsCut);
        Assert.False(Row(app.Left, "README.md").IsCut);
        // Правая панель показывает ту же папку: её строки тоже приглушены.
        Assert.True(Row(app.Right, "notes.txt").IsCut);
        // Перечитанная папка сохраняет приглушение.
        await app.Left.RefreshAsync();
        Assert.True(Row(app.Left, "notes.txt").IsCut);
    }

    [AvaloniaFact]
    public async Task Copy_AfterCut_ClearsCutMarks()
    {
        var (app, clipboard) = await StartAsync();
        await using var _ = app;
        Cursor(app.Left, "notes.txt");
        await Run(app, CommandIds.FileClipboardCut);
        Cursor(app.Left, "README.md");

        await Run(app, CommandIds.FileClipboardCopy);

        Assert.False(Row(app.Left, "notes.txt").IsCut);
        Assert.False(Row(app.Right, "notes.txt").IsCut);
        Assert.False(clipboard.Content!.Cut);
    }

    [AvaloniaFact]
    public async Task Paste_CopiedFiles_StartsCopyOperation_ToCurrentFolder_WithoutCopyDialog()
    {
        var (app, _) = await StartAsync();
        await using var __ = app;
        app.Left.SelectWhere(e => e.Name is "docs" or "notes.txt");
        await Run(app, CommandIds.FileClipboardCopy);
        await ToRightDst(app);

        Assert.True(await Run(app, CommandIds.FileClipboardPaste));

        Assert.Empty(app.Dialogs.CopyMoveRequests);
        Assert.Equal("notes", app.Fs.ReadAllText("/dst/notes.txt"));
        Assert.True(app.Fs.Exists("/dst/docs"));
        Assert.True(app.Fs.Exists("/home/notes.txt"));
        Assert.Contains(app.Right.Rows, r => r.Name == "notes.txt");
        Assert.Empty(app.Failures);
    }

    [AvaloniaFact]
    public async Task Paste_CutFiles_StartsMoveOperation_ThenClearsClipboard()
    {
        var (app, clipboard) = await StartAsync();
        await using var _ = app;
        Cursor(app.Left, "notes.txt");
        await Run(app, CommandIds.FileClipboardCut);
        await ToRightDst(app);

        Assert.True(await Run(app, CommandIds.FileClipboardPaste));

        Assert.Empty(app.Dialogs.CopyMoveRequests);
        Assert.Equal("notes", app.Fs.ReadAllText("/dst/notes.txt"));
        Assert.False(app.Fs.Exists("/home/notes.txt"));
        Assert.Null(clipboard.Content);
        Assert.DoesNotContain(app.Left.Rows, r => r.IsCut);
    }

    [AvaloniaFact]
    public async Task Paste_CutFiles_IntoSameFolder_DoesNothing()
    {
        var (app, clipboard) = await StartAsync();
        await using var _ = app;
        Cursor(app.Left, "notes.txt");
        await Run(app, CommandIds.FileClipboardCut);
        var before = app.Left.Rows.Select(r => r.Name).ToArray();

        await Run(app, CommandIds.FileClipboardPaste);

        Assert.Equal(before, app.Left.Rows.Select(r => r.Name).ToArray());
        Assert.True(app.Fs.Exists("/home/notes.txt"));
        Assert.True(clipboard.Content!.Cut);
        Assert.Empty(app.Dialogs.Unscripted);
    }

    [AvaloniaFact]
    public async Task Paste_CopiedFile_IntoSameFolder_CreatesCopyName()
    {
        var fs = TestApp.DefaultFileSystem();
        fs.AddFile(TestApp.Home + "/a.txt", "a");
        var (app, _) = await StartAsync(fs, AppState.Default(TestApp.Home) with { Language = "ru" });
        await using var __ = app;
        Cursor(app.Left, "a.txt");
        await Run(app, CommandIds.FileClipboardCopy);

        await Run(app, CommandIds.FileClipboardPaste);
        Assert.Equal("a", app.Fs.ReadAllText("/home/a — копия.txt"));

        await Run(app, CommandIds.FileClipboardPaste);
        Assert.Equal("a", app.Fs.ReadAllText("/home/a — копия (2).txt"));
        Assert.Empty(app.Dialogs.ConflictRequests);
        Assert.Empty(app.Failures);
    }

    [AvaloniaFact]
    public async Task Paste_IntoServerPanel_Works()
    {
        var server = new FakeRemoteServer();
        server.AddFile("/www/index.html", "<p>");
        await using var remote = ServerScenarioTests.Provider(server);
        var (app, _) = await StartAsync(extraProviders: [remote]);
        await using var __ = app;
        Cursor(app.Left, "notes.txt");
        await Run(app, CommandIds.FileClipboardCopy);
        await app.Right.NavigateToAsync(remote.Root with { Path = "/www" });
        app.Main.Workspace.ActiveSide = PanelSide.Right;

        Assert.True(await Run(app, CommandIds.FileClipboardPaste));

        Assert.Equal("notes", server.ReadAllText("/www/notes.txt"));
        Assert.Empty(app.Failures);
    }

    [AvaloniaFact]
    public async Task Paste_NoFilesInClipboard_DoesNothing()
    {
        var (app, clipboard) = await StartAsync();
        await using var _ = app;
        await ToRightDst(app);
        clipboard.Content = null; // текст или картинка: файлов нет

        await Run(app, CommandIds.FileClipboardPaste);

        Assert.Equal([".."], app.Right.Rows.Select(r => r.Name).ToArray());
        Assert.Null(app.Right.Notice);
        Assert.Empty(app.Failures);
        Assert.Empty(app.Dialogs.Unscripted);
    }

    [AvaloniaFact]
    public async Task Copy_WhenClipboardRefuses_ShowsNotice_NoException()
    {
        var (app, clipboard) = await StartAsync();
        await using var _ = app;
        clipboard.Unavailable = true;
        Cursor(app.Left, "notes.txt");

        await Run(app, CommandIds.FileClipboardCut);

        Assert.Equal(Loc.Get("FileClipboard_Failed"), app.Left.Notice);
        Assert.False(Row(app.Left, "notes.txt").IsCut);
        Assert.Empty(app.Failures);
    }

    [AvaloniaFact]
    public async Task Paste_WhenClipboardUnavailable_DoesNothing()
    {
        var (app, clipboard) = await StartAsync();
        await using var _ = app;
        await ToRightDst(app);
        clipboard.Content = new ClipboardFiles(["/home/notes.txt"], Cut: false);
        clipboard.Unavailable = true;

        await Run(app, CommandIds.FileClipboardPaste);

        Assert.Equal([".."], app.Right.Rows.Select(r => r.Name).ToArray());
        Assert.Null(app.Right.Notice);
        Assert.Empty(app.Failures);
    }

    [AvaloniaFact]
    public async Task Paste_PathsThatNoLongerExist_ShowsNotice_NoException()
    {
        var (app, clipboard) = await StartAsync();
        await using var _ = app;
        await ToRightDst(app);
        clipboard.Content = new ClipboardFiles(["/home/gone.txt", "/nowhere/else"], Cut: true);

        await Run(app, CommandIds.FileClipboardPaste);

        Assert.Equal("The files on the clipboard no longer exist", app.Right.Notice);
        Assert.Equal([".."], app.Right.Rows.Select(r => r.Name).ToArray());
        Assert.Empty(app.Failures);
        Assert.Empty(app.Dialogs.Messages);
    }

    [AvaloniaFact]
    public async Task Paste_FolderIntoItself_IsRefused()
    {
        var (app, _) = await StartAsync();
        await using var __ = app;
        Cursor(app.Left, "docs");
        await Run(app, CommandIds.FileClipboardCopy);
        await app.Left.NavigateToAsync(VfsPath.Local("/home/docs"));

        await Run(app, CommandIds.FileClipboardPaste);

        Assert.False(app.Fs.Exists("/home/docs/docs"));
        Assert.Equal([".."], app.Left.Rows.Select(r => r.Name).ToArray());
        // Отказ до операции: операция сама отказала бы сообщением.
        Assert.Empty(app.Dialogs.Messages);
        Assert.Empty(app.Failures);
    }

    [AvaloniaFact]
    public async Task Paste_FolderIntoItsSubfolder_IsRefused()
    {
        var fs = TestApp.DefaultFileSystem();
        fs.AddDirectory(TestApp.Home + "/docs/sub");
        var (app, _) = await StartAsync(fs);
        await using var __ = app;
        Cursor(app.Left, "docs");
        await Run(app, CommandIds.FileClipboardCut);
        await app.Left.NavigateToAsync(VfsPath.Local("/home/docs/sub"));

        await Run(app, CommandIds.FileClipboardPaste);

        Assert.False(app.Fs.Exists("/home/docs/sub/docs"));
        Assert.True(app.Fs.Exists("/home/docs/sub"));
        Assert.Empty(app.Dialogs.Messages);
        Assert.Empty(app.Failures);
    }
}

/// <summary>Разбор метки «Preferred DropEffect»: вырезано — только перенос без копирования.</summary>
public class DropEffectTests
{
    [Theory]
    [InlineData(new byte[] { 2, 0, 0, 0 }, true)]
    [InlineData(new byte[] { 5, 0, 0, 0 }, false)]
    [InlineData(new byte[] { 1, 0, 0, 0 }, false)]
    [InlineData(new byte[] { 3, 0, 0, 0 }, false)]
    [InlineData(new byte[] { 7, 0, 0, 0 }, false)]
    [InlineData(new byte[] { 6, 0, 0, 0 }, true)] // перенос|ссылка, без копии
    [InlineData(new byte[] { 2, 0 }, false)] // короче 4 байт
    [InlineData(new byte[0], false)]
    public void IsCutEffect_ReadsMoveWithoutCopy(byte[] value, bool expected) =>
        Assert.Equal(expected, WindowFileClipboard.IsCutEffect(value));
}

/// <summary>Буфер для файлов в памяти: держит последнее, что в него положили.</summary>
internal sealed class MemoryFileClipboard : IFileClipboard
{
    public ClipboardFiles? Content { get; set; }

    /// <summary>Буфер занят другой программой: кладёт — отказ, отдаёт — ничего.</summary>
    public bool Unavailable { get; set; }

    public Task<bool> SetFilesAsync(IReadOnlyList<string> localPaths, bool cut)
    {
        if (Unavailable) return Task.FromResult(false);
        Content = new ClipboardFiles(localPaths.ToArray(), cut);
        return Task.FromResult(true);
    }

    public Task<ClipboardFiles?> GetFilesAsync() => Task.FromResult(Unavailable ? null : Content);

    public Task ClearAsync()
    {
        Content = null;
        return Task.CompletedTask;
    }
}

/// <summary>Сравнивает содержимое буфера по путям, а не по ссылке на список.</summary>
internal sealed class ClipboardFilesComparer : IEqualityComparer<ClipboardFiles?>
{
    public static readonly ClipboardFilesComparer Instance = new();

    public bool Equals(ClipboardFiles? x, ClipboardFiles? y) =>
        x is null || y is null ? x is null && y is null : x.Cut == y.Cut && x.Paths.SequenceEqual(y.Paths);

    public int GetHashCode(ClipboardFiles? obj) => obj?.Cut.GetHashCode() ?? 0;
}
