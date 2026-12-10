using Avalonia.Headless.XUnit;
using Tandem.App.Commands;
using Tandem.App.Tests.Views;
using Tandem.Core.Vfs;

namespace Tandem.App.Tests.ViewModels;

[Collection(LanguageCollection.Name)]
public sealed class FolderSizeTests : LanguageTestBase
{
    [AvaloniaFact]
    public async Task Computed_sizes_are_selected_bytes_and_survive_refresh_until_navigation()
    {
        var fs = TestApp.DefaultFileSystem();
        fs.AddFile("/home/docs/a", "abcdefg");
        fs.AddFile("/home/src/a", "abc");
        await using var app = await TestApp.StartAsync(fs, show: false);
        var path = VfsPath.Local(TestApp.Home);
        await app.Left.NavigateToAsync(path, "docs");
        app.Left.CursorRow!.IsSelected = true;
        Assert.True(await app.Main.Commands.ExecuteAsync(CommandIds.ToolsFolderSize));
        Assert.Equal(7, app.Left.CursorRow!.FolderSize!.Bytes);
        Assert.Equal(7, app.Left.SelectedBytes);
        Assert.True(await app.Main.Commands.ExecuteAsync(CommandIds.ToolsFolderSizeAll));

        await app.Left.RefreshAsync();
        Assert.Equal(7, app.Left.CursorRow!.FolderSize!.Bytes);
        Assert.Equal(3, app.Left.Rows.Single(row => row.Name == "src").FolderSize!.Bytes);
        Assert.Null(app.Left.Rows.Single(row => row.Name == "notes.txt").FolderSize);
        await app.Left.NavigateToAsync(VfsPath.Local("/other"));
        Assert.False(app.Main.Commands.CanExecute(CommandIds.ToolsFolderSizeAll));
        await app.Left.NavigateToAsync(path, "docs");
        Assert.Null(app.Left.CursorRow!.FolderSize);
    }

    private static async Task<TestApp> StartOnHomeAsync(string cursorName)
    {
        var fs = TestApp.DefaultFileSystem();
        fs.AddFile("/home/docs/a", "abcdefg");
        var app = await TestApp.StartAsync(fs, show: false);
        await app.Left.NavigateToAsync(VfsPath.Local(TestApp.Home), cursorName);
        return app;
    }

    private static async Task WaitSizingAsync(TestApp app)
    {
        for (var i = 0; i < 500 && app.Left.IsSizing; i++) await Task.Delay(10);
        Assert.False(app.Left.IsSizing);
    }

    [AvaloniaFact]
    public async Task ToggleSelect_OnFolder_ComputesItsSize()
    {
        await using var app = await StartOnHomeAsync("docs");
        app.Left.ToggleSelectAndMoveDown();
        await WaitSizingAsync(app);
        Assert.Equal(7, app.Left.Rows.Single(row => row.Name == "docs").FolderSize!.Bytes);
    }

    [AvaloniaFact]
    public async Task ToggleSelect_OnSecondFolder_WhileFirstIsSizing_ComputesBoth()
    {
        var fs = TestApp.DefaultFileSystem();
        fs.AddFile("/home/docs/a", "abcdefg");
        fs.AddFile("/home/src/a", "abc");
        await using var app = await TestApp.StartAsync(fs, show: false);
        await app.Left.NavigateToAsync(VfsPath.Local(TestApp.Home), "docs");
        app.Left.ToggleSelectAndMoveDown();
        // Расчёт первой папки уходит в Task.Run, поэтому IsSizing сохраняется до возврата в поток UI.
        Assert.True(app.Left.IsSizing);
        Assert.Equal("src", app.Left.CursorRow!.Name);
        app.Left.ToggleSelectAndMoveDown();
        await WaitSizingAsync(app);
        Assert.Equal(7, app.Left.Rows.Single(row => row.Name == "docs").FolderSize!.Bytes);
        Assert.Equal(3, app.Left.Rows.Single(row => row.Name == "src").FolderSize!.Bytes);
    }

    [AvaloniaFact]
    public async Task ToggleSelect_OnFile_ComputesNothing()
    {
        await using var app = await StartOnHomeAsync("notes.txt");
        app.Left.ToggleSelectAndMoveDown();
        Assert.False(app.Left.IsSizing);
        Assert.All(app.Left.Rows, row => Assert.Null(row.FolderSize));
    }

    [AvaloniaFact]
    public async Task ToggleSelect_OnParentLink_ComputesNothing()
    {
        await using var app = await StartOnHomeAsync("docs");
        await app.Left.NavigateToAsync(VfsPath.Local(TestApp.Home + "/docs"));
        Assert.True(app.Left.CursorRow!.IsParentLink);
        app.Left.ToggleSelectAndMoveDown();
        Assert.False(app.Left.IsSizing);
        Assert.All(app.Left.Rows, row => Assert.Null(row.FolderSize));
    }

    [AvaloniaFact]
    public async Task ToggleSelect_OnFolderWithKnownSize_DoesNotRecompute()
    {
        await using var app = await StartOnHomeAsync("docs");
        await app.Left.ComputeFolderSizeAsync(app.Left.Rows.ToList().FindIndex(row => row.Name == "docs"));
        var known = app.Left.CursorRow!.FolderSize;
        Assert.NotNull(known);
        app.Left.ToggleSelectAndMoveDown();
        Assert.False(app.Left.IsSizing);
        Assert.Same(known, app.Left.Rows.Single(row => row.Name == "docs").FolderSize);
    }

    [AvaloniaFact]
    public async Task ToggleSelect_Unselecting_DoesNotCompute()
    {
        await using var app = await StartOnHomeAsync("docs");
        app.Left.CursorRow!.IsSelected = true;
        app.Left.ToggleSelectAndMoveDown();
        Assert.False(app.Left.IsSizing);
        Assert.Null(app.Left.Rows.Single(row => row.Name == "docs").FolderSize);
    }
}
