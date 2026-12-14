using Avalonia.Headless.XUnit;
using Tandem.App.Commands;
using Tandem.App.Resources;
using Tandem.App.ViewModels.Tools;
using Tandem.App.Views.Tools;
using Tandem.Core.Tools.Compare;
using Tandem.Core.Vfs;

namespace Tandem.App.Tests.Views;

[Collection(LanguageCollection.Name)]
public sealed class StageThreeCompareTests : LanguageTestBase
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [AvaloniaFact]
    public async Task Compare_directories_marks_both_sides_and_clears_marks_when_equal()
    {
        await using var app = await TestApp.StartAsync();
        await app.Right.NavigateToAsync(VfsPath.Local("/other"));
        Assert.True(await app.Main.Commands.ExecuteAsync(CommandIds.ToolsCompareDirs));
        Assert.Equal(5, app.Left.SelectedCount);
        Assert.Equal(1, app.Right.SelectedCount);
        Assert.Equal(Loc.Format("CompareDirs_Marked", 5, 1), app.Left.Notice);

        await app.Right.NavigateToAsync(VfsPath.Local(TestApp.Home));
        Assert.True(await app.Main.Commands.ExecuteAsync(CommandIds.ToolsCompareDirs));
        Assert.Equal(0, app.Left.SelectedCount);
        Assert.Equal(0, app.Right.SelectedCount);
        Assert.Equal(Loc.Get("CompareDirs_Equal"), app.Left.Notice);
    }

    [AvaloniaFact]
    public async Task Compare_files_opens_a_window_and_shows_mode_changes()
    {
        await using var app = await TestApp.StartAsync();
        app.Left.SelectWhere(entry => entry.Name is "notes.txt" or "README.md");
        Assert.True(await app.Main.Commands.ExecuteAsync(CommandIds.ToolsCompareFiles));
        var window = Assert.IsType<FileCompareWindow>(Assert.Single(app.ToolWindows.Open));
        var model = Assert.IsType<FileCompareViewModel>(window.DataContext);
        await model.WhenReadyAsync();
        Assert.Equal(DiffKind.Changed, Assert.Single(model.Rows).Kind);

        model.Mode = CompareMode.Binary;
        await model.WhenReadyAsync();
        Assert.NotEmpty(model.Ranges);
        Assert.Contains("6E", model.Ranges[0].LeftHex + model.Ranges[0].RightHex);
        window.Close();
    }
}
