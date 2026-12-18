using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Tandem.App.ViewModels;
using Tandem.Core.Vfs;
using Tandem.Core.Vfs.Local;

namespace Tandem.App.Tests.Views;

[Collection(LanguageCollection.Name)]
public sealed class VolumeBarNavigationTests : LanguageTestBase
{
    private static Button FindButton(Control root, string name) =>
        root.GetVisualDescendants().OfType<Button>().Single(b => b.Name == name);

    [AvaloniaFact]
    public async Task Volume_bar_has_separate_root_and_up_buttons_that_navigate_correctly()
    {
        var fs = TestApp.DefaultFileSystem();
        fs.AddDirectory("/home/docs/level1/level2/level3");
        await using var app = await TestApp.StartAsync(fs);
        await app.Left.NavigateToAsync(VfsPath.Local("/home/docs/level1/level2/level3"));
        app.Pump();

        var view = app.PanelView(PanelSide.Left);
        var rootButton = FindButton(view, "GoRootButton");
        var upButton = FindButton(view, "GoUpButton");

        Assert.True(rootButton.IsEffectivelyVisible);
        Assert.True(upButton.IsEffectivelyVisible);
        Assert.Equal("/", rootButton.Content);
        Assert.Equal("..", upButton.Content);
        Assert.False(rootButton.Focusable);
        Assert.False(upButton.Focusable);

        // Кнопки раздельные и стоят рядом слева направо: «/», затем «..».
        var rootLeft = rootButton.TranslatePoint(default, view)!.Value.X;
        var rootRight = rootLeft + rootButton.Bounds.Width;
        var upLeft = upButton.TranslatePoint(default, view)!.Value.X;
        Assert.True(upLeft > rootRight, $"Ожидался зазор между '/' ({rootRight}) и '..' ({upLeft})");

        Assert.True(app.Main.Left.CanGoRoot);
        Assert.True(app.Main.Left.CanGoUp);

        // Нажатие «..» поднимает ровно на один уровень вверх.
        app.Click(upButton);
        await TestApp.WaitUntil(() => app.Left.CurrentPath == VfsPath.Local("/home/docs/level1/level2"));
        Assert.Equal("level3", app.Left.CursorRow?.Name);

        // Нажатие «/» поднимает сразу в самый верхний корень.
        app.Click(rootButton);
        await TestApp.WaitUntil(() => app.Left.CurrentPath == VfsPath.Local("/"));
        Assert.False(app.Main.Left.CanGoRoot);
        Assert.False(app.Main.Left.CanGoUp);
        Assert.Empty(app.Failures);
    }

    [Theory]
    [InlineData("/C:/Program Files/Tandem", LocalPathStyle.Windows, "/C:")]
    [InlineData("/C:", LocalPathStyle.Windows, "/C:")]
    [InlineData("/UNC/server/share/folder/sub", LocalPathStyle.Windows, "/UNC/server/share")]
    [InlineData("/UNC/server/share", LocalPathStyle.Windows, "/UNC/server/share")]
    [InlineData("/home/docs/sub", LocalPathStyle.Windows, "/")]
    [InlineData("/", LocalPathStyle.Windows, "/")]
    [InlineData("/Users/alex/Projects/tandem", LocalPathStyle.Unix, "/")]
    [InlineData("/", LocalPathStyle.Unix, "/")]
    public void VolumeRootOf_returns_expected_root_path(string vfsPath, LocalPathStyle style, string expectedRoot)
    {
        Assert.Equal(expectedRoot, LocalPath.VolumeRootOf(vfsPath, style));
    }
}
