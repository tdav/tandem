using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Tandem.App.Services;
using Tandem.App.Views;
using Tandem.Core.Listing;
using Tandem.Core.Settings;
using Tandem.Core.Themes;
using Tandem.Core.Vfs;
using Tandem.Core.Vfs.InMemory;

namespace Tandem.App.Tests.Views;

[Collection(LanguageCollection.Name)]
public class SwissBlueWindowTests : LanguageTestBase, IDisposable
{
    void IDisposable.Dispose()
    {
        Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
        Dispose();
    }

    [AvaloniaFact]
    public async Task Both_modes_keep_the_command_row_and_shortcuts_legible_when_resizing_the_open_window()
    {
        const string projects = "/Users/alex/Работа/Проекты";
        const string archive = "/Volumes/Studio SSD/Архив/2026";
        var fs = new InMemoryFileSystem(VfsPath.LocalProviderId);
        TabState Tab(string path, bool pinned = false)
        {
            fs.AddDirectory(path);
            return new(VfsPath.LocalProviderId, path, SortColumn.Name, false, pinned);
        }
        var state = AppState.Default(TestApp.Home) with
        {
            Language = "ru",
            Left = new([Tab("/Users/alex/Документы", true), Tab(projects), Tab("/Users/alex/Загрузки")], 1),
            Right = new([Tab("/Volumes/Studio SSD/Архив", true), Tab(archive), Tab("/Volumes/Studio SSD/Медиа")], 1)
        };
        var modified = new DateTimeOffset(2026, 12, 12, 16, 24, 0, TimeSpan.Zero);
        foreach (var folder in new[] { "Дизайн-система", "Исходники", "Макеты", "Референсы" })
        {
            var path = projects + "/" + folder;
            fs.AddDirectory(path);
            await fs.SetModifiedAsync(VfsPath.Local(path), modified, default);
            modified = modified.AddHours(-19);
        }
        foreach (var file in new[] { "Брендбук.pdf", "Визитки.png", "Демонстрация.mov", "Иконки.zip", "Итоги встречи.md",
                     "Концепция оформления главной страницы.fig", "Логотип.svg", "Описание проекта.docx",
                     "Палитра.json", "План работ.xlsx", "Презентация.pdf", "Прототип.html" })
        {
            fs.AddFile(projects + "/" + file, new byte[file.Length * 1024], modified);
            modified = modified.AddHours(-8);
        }
        for (var i = 1; i <= 16; i++) fs.AddFile($"{projects}/Шрифт {i:00}.ttf");
        var months = new[] { "Январь", "Февраль", "Март", "Апрель", "Май", "Июнь", "Июль", "Август",
            "Сентябрь", "Октябрь", "Ноябрь", "Декабрь" };
        for (var i = 0; i < months.Length; i++)
        {
            var path = $"{archive}/{i + 1:00} · {months[i]}";
            fs.AddDirectory(path);
            await fs.SetModifiedAsync(VfsPath.Local(path), modified.AddMonths(i - 11), default);
        }
        foreach (var file in new[] { "Годовой отчёт.pdf", "Каталог.xlsx", "Обложка.jpg", "Описание архива.txt" })
            fs.AddFile(archive + "/" + file, new byte[file.Length * 2048], modified);
        for (var i = 1; i <= 8; i++) fs.AddFile($"{archive}/Сводка {i:00}.txt");

        await using var app = await TestApp.StartAsync(fs, state);
        Assert.Equal(BuiltInThemes.SwissBlueId, ThemeService.Current.Id);
        const long gb = 1L << 30;
        await app.Volumes.ChangeAsync([new("Macintosh HD", "/", 1024 * gb, 268 * gb, false),
            new("Studio SSD", "/Volumes/Studio SSD", 2048 * gb, 641 * gb, true)]);
        await TestApp.WaitUntil(() => app.Main.Volumes.Count == 2);
        app.Left.CursorIndex = 3;
        app.Right.CursorIndex = 4;
        app.Left.Rows.Single(r => r.Name == "Брендбук.pdf").IsSelected = true;
        app.Left.Rows.Single(r => r.Name == "Визитки.png").IsSelected = true;
        var window = app.Window;
        foreach (var mode in new[] { ThemeChoice.Light, ThemeChoice.Dark })
        foreach (var compact in new[] { false, true })
        {
            app.Main.SetTheme(mode);
            window.Width = compact ? 640 : 1200;
            window.Height = compact ? 400 : 750;
            app.Pump();
            var field = window.GetVisualDescendants().OfType<TextBox>().Single(b => b.Name == "CommandLineBox");
            var actions = window.GetVisualDescendants().OfType<Button>().Where(b => b.Classes.Contains("action")).ToArray();
            if (Environment.GetEnvironmentVariable("TANDEM_RENDER_DIR") is { Length: > 0 } folder)
            {
                Directory.CreateDirectory(folder);
                using var image = new RenderTargetBitmap(PixelSize.FromSize(window.ClientSize, 1), new Vector(96, 96));
                image.Render(window);
                image.Save(Path.Combine(folder, $"main-{(compact ? "compact" : "wide")}-{mode.ToString().ToLowerInvariant()}.png"),
                    PngBitmapEncoderOptions.Default);
            }
            if (OperatingSystem.IsMacOS())
            {
                Assert.True(window.ExtendClientAreaToDecorationsHint);
                Assert.Equal(compact ? 28 : 36, window.ExtendClientAreaTitleBarHeightHint);
                Assert.Equal(compact ? 28 : 36, window.FindControl<Border>("TitleStrip")!.Bounds.Height);
            }
            Assert.Equal(compact, window.Classes.Contains("compact"));
            Assert.Equal(compact ? 26 : 32, field.Bounds.Height);
            var lists = window.GetVisualDescendants().OfType<PanelListBox>().Where(l => l.IsEffectivelyVisible).ToArray();
            Assert.Equal(2, lists.Length);
            foreach (var list in lists)
            {
                var viewport = list.GetVisualDescendants().OfType<ScrollViewer>().First();
                Assert.Equal(0, viewport.Bounds.Height % (compact ? 23 : 26));
            }
            Assert.Equal(6, actions.Length);
            Assert.All(actions, b =>
            {
                Assert.Equal(compact ? 27 : 34, b.Bounds.Height);
                Assert.False(b.Focusable);
            });
        }
    }
}
