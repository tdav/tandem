using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Layout;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Tandem.App.Commands;
using Tandem.App.ViewModels;
using Tandem.App.ViewModels.Dialogs;
using Tandem.App.ViewModels.Net;
using Tandem.App.ViewModels.Settings;
using Tandem.App.ViewModels.Tools;
using Tandem.App.Views.Dialogs;
using Tandem.App.Views.Net;
using Tandem.App.Views.Search;
using Tandem.App.Views.Settings;
using Tandem.App.Views.Tools;
using Tandem.Core.Settings;
using Tandem.Core.Vfs;

namespace Tandem.App.Tests.Views;

/// <summary>Set TANDEM_RENDER_DIR to save the actual form frames alongside the layout checks.</summary>
[Collection(LanguageCollection.Name)]
public sealed class SwissFormLayoutTests : LanguageTestBase
{
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Russian_forms_keep_actions_and_input_visible(bool dark)
    {
        await using var app = await TestApp.StartAsync(state: AppState.Default(TestApp.Home) with { Language = "ru" });
        var mode = dark ? ThemeVariant.Dark : ThemeVariant.Light;
        Assert.True(await app.Main.Commands.ExecuteAsync(CommandIds.SearchFiles));
        var search = Assert.Single(app.Windows.Open.OfType<SearchWindow>());
        search.RequestedThemeVariant = mode;
        search.Search.NameMasks = "*.txt;*.md";
        await search.Search.StartAsync();
        search.Search.MaxSizeText = "123456";
        search.Search.ModifiedFrom = new DateTime(2025, 12, 20);
        search.Search.ModifiedTo = new DateTime(2026, 12, 20);
        foreach (var compact in new[] { false, true })
        {
            if (compact) ResizeToMinimum(search);
            Layout(search);
            var encoding = search.FindControl<ComboBox>("EncodingBox")!;
            Assert.False(encoding.IsEffectivelyEnabled);
            Assert.InRange(Right(encoding, search), 1, search.ClientSize.Width);
            var actions = new[] { "ShowInPanelButton", "StopButton", "StartButton" }
                .Select(name => search.FindControl<Button>(name)!).ToArray();
            Assert.True(Right(actions[0], search) < Left(actions[1], search));
            Assert.True(Right(actions[1], search) < Left(actions[2], search));
            Assert.True(Right(actions[2], search) <= search.ClientSize.Width);
            Assert.True(search.FindControl<ListBox>("ResultsList")!.Bounds.Height > 32);
            Save(search, compact ? "search-compact" : "search-wide");
        }
        search.Search.SearchContent = true;
        search.Search.ContentText = "договор";
        search.FindControl<CalendarDatePicker>("ModifiedToBox")!.BringIntoView();
        Layout(search);
        Save(search, "search-dates");
        search.Close();

        var settings = new SettingsWindow(new SettingsViewModel(app.Main.Settings), app.Dialogs)
        {
            RequestedThemeVariant = mode,
        };
        settings.Show();
        try
        {
            var tabs = settings.FindControl<TabControl>("Tabs")!;
            settings.Settings.AddButton();
            settings.Settings.AddFileColor();
            foreach (var compact in new[] { false, true })
            {
                if (compact) ResizeToMinimum(settings);
                for (var index = 0; index < tabs.ItemCount; index++)
                {
                    tabs.SelectedIndex = index;
                    Layout(settings);
                    Assert.All(tabs.Items.OfType<TabItem>(), tab =>
                        Assert.InRange(Right(tab, settings), 1, settings.ClientSize.Width));
                    var ok = settings.FindControl<Button>("Ok")!;
                    Assert.True(Right(ok, settings) <= settings.ClientSize.Width);
                    foreach (var number in settings.GetVisualDescendants().OfType<NumericUpDown>().Where(n => n.IsEffectivelyVisible))
                    {
                        var bottom = number.TranslatePoint(new Point(0, number.Bounds.Height), ok)!.Value.Y;
                        Assert.True(bottom <= 0, $"Numeric field on tab {index} extends into the action row.");
                        Assert.InRange(Right(number, settings), 1, settings.ClientSize.Width);
                    }
                    Save(settings, $"settings-{index}-{(compact ? "compact" : "wide")}");
                }
            }
        }
        finally { settings.Close(); }
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Russian_dialog_actions_fit_and_the_default_is_preserved(bool dark)
    {
        await using var app = await TestApp.StartAsync(state: AppState.Default(TestApp.Home) with { Language = "ru" });
        var mode = dark ? ThemeVariant.Dark : ThemeVariant.Light;
        var copy = new CopyMoveDialog(new CopyMoveDialogViewModel(new(false, 1,
            "Согласованный проект договора за декабрь 2026 года.pdf", "/home/docs/")) { VerifyContent = true });
        var entry = app.Left.Rows.First(row => row.Entry?.Kind == EntryKind.File).Entry!;
        var conflict = new ConflictDialog(new ConflictDialogViewModel(entry, entry), (_, _, _) => Task.CompletedTask);
        var delete = new ConfirmDeleteDialog(new ConfirmDeleteDialogViewModel(1, "Ежемесячный отчёт.xlsx", permanent: true));
        using var model = new MultiRenameViewModel([entry], new Dictionary<VfsPath, IReadOnlySet<string>>(), TimeZoneInfo.Utc)
        {
            CounterDigits = 128,
        };
        var rename = new MultiRenameWindow { DataContext = model };
        ResizeToMinimum(rename);
        var properties = new PropertiesViewModel(entry, app.Fs, app.Metadata);
        await properties.LoadAsync();
        var connection = new ConnectionEditDialog(new ConnectionEditViewModel());
        foreach (var window in new Window[] { copy, conflict, delete, rename, new PropertiesDialog(properties), connection })
        {
            window.RequestedThemeVariant = mode;
            window.Show();
            try
            {
                Layout(window);
                Save(window, window.GetType().Name);
                var buttons = window.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible).ToArray();
                Assert.All(buttons, button => Assert.InRange(Right(button, window), 1, window.ClientSize.Width));
                if (window == delete)
                {
                    Assert.True(Assert.Single(buttons, b => b.Name == "Cancel").IsDefault);
                    Assert.Contains("danger", Assert.Single(buttons, b => b.Name == "Delete").Classes);
                }
            }
            finally { window.Close(); }
        }
    }

    [AvaloniaFact]
    public async Task Compact_tool_windows_keep_controls_inside_the_client_area()
    {
        await using var app = await TestApp.StartAsync(state: AppState.Default(TestApp.Home) with { Language = "ru" });
        app.Left.CursorIndex = app.Left.Rows.ToList().FindIndex(row => row.Name == "notes.txt");
        foreach (var id in new[] { CommandIds.FileView, CommandIds.FileEdit })
        {
            Assert.True(await app.Main.Commands.ExecuteAsync(id));
            CheckWindow(Assert.Single(app.Windows.Open));
        }

        app.Left.SelectWhere(entry => entry.Name is "notes.txt" or "README.md");
        Assert.True(await app.Main.Commands.ExecuteAsync(CommandIds.ToolsCompareFiles));
        var compare = Assert.Single(app.ToolWindows.Open);
        await Assert.IsType<FileCompareViewModel>(compare.DataContext).WhenReadyAsync();
        CheckWindow(compare);

        await app.Right.NavigateToAsync(VfsPath.Local("/other"));
        Assert.True(await app.Main.Commands.ExecuteAsync(CommandIds.ToolsSyncDirs));
        var sync = Assert.Single(app.ToolWindows.Open);
        await Assert.IsType<SyncViewModel>(sync.DataContext).CompareAsync();
        CheckWindow(sync);

        static void CheckWindow(Window window)
        {
            try
            {
                foreach (var compact in new[] { false, true })
                {
                    if (compact) ResizeToMinimum(window);
                    window.RequestedThemeVariant = compact ? ThemeVariant.Dark : ThemeVariant.Light;
                    Layout(window);
                    Save(window, window.GetType().Name);
                    foreach (var box in window.GetVisualDescendants().OfType<ComboBox>().Where(c => c.IsEffectivelyVisible))
                        Assert.InRange(Right(box, window), 1, window.ClientSize.Width);
                }
            }
            finally { window.Close(); }
        }
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Controls_share_indicator_gaps_and_keep_text_inside_fields(bool dark)
    {
        const string label = "Показывать скрытые файлы и папки во всех открытых вкладках";
        var check = new CheckBox { Content = label, IsChecked = true };
        var radio = new RadioButton { Content = "Файловая панель", IsChecked = true };
        var toggle = new ToggleSwitch { OnContent = "Включено", OffContent = "Отключено", IsChecked = true };
        var inactive = new ToggleSwitch { OnContent = "Включено", OffContent = "Отключено", IsEnabled = false };
        var number = new NumericUpDown { Value = 1234, Width = 116, HorizontalAlignment = HorizontalAlignment.Left };
        var single = new TextBox { Text = "Документы" };
        var multi = new TextBox { Text = "Проекты\nАрхив", AcceptsReturn = true, Height = 76 };
        var window = new Window
        {
            Width = 380, Height = 420,
            RequestedThemeVariant = dark ? ThemeVariant.Dark : ThemeVariant.Light,
            Content = new StackPanel
            {
                Spacing = 8, Margin = new Thickness(16),
                Children = { check, radio, toggle, inactive, number, single, multi }
            }
        };
        window.Show();
        try
        {
            single.Focus();
            Layout(window);
            Save(window, "controls");
            foreach (var control in new Control[] { check, radio, toggle, inactive })
            {
                var visuals = control.GetVisualDescendants().OfType<Control>().ToArray();
                var indicator = visuals.OfType<Border>().Single(c => c.Name is "Indicator" or "OuterBorder");
                var caption = visuals.OfType<ContentPresenter>().Single(c => c.Opacity > 0 && c.Content is string);
                Assert.Equal(8, Left(caption, window) - Right(indicator, window));
                Assert.True(Right(caption, window) <= window.Width - 16);
                if (control is RadioButton) Assert.Equal(new CornerRadius(8), indicator.CornerRadius);
            }
            Assert.Equal(VerticalAlignment.Center, single.VerticalContentAlignment);
            Assert.Equal(VerticalAlignment.Top, multi.VerticalContentAlignment);
            var field = number.GetVisualDescendants().OfType<TextBox>().Single();
            Assert.Equal("1234", field.Text);
            Assert.Equal(VerticalAlignment.Center, field.VerticalContentAlignment);
            var text = field.GetVisualDescendants().OfType<TextPresenter>().Single();
            Assert.True(text.Bounds.Width >= text.DesiredSize.Width);
            Assert.True(text.Bounds.Height >= text.DesiredSize.Height);
        }
        finally { window.Close(); }
    }

    private static void ResizeToMinimum(Window window)
    {
        window.Width = window.MinWidth;
        window.Height = window.MinHeight;
    }

    private static double Left(Control control, Window window) => control.TranslatePoint(default, window)!.Value.X;
    private static double Right(Control control, Window window) => Left(control, window) + control.Bounds.Width;

    private static void Layout(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }

    private static void Save(Window window, string name)
    {
        if (Environment.GetEnvironmentVariable("TANDEM_RENDER_DIR") is not { Length: > 0 } directory) return;
        Directory.CreateDirectory(directory);
        using var frame = window.CaptureRenderedFrame();
        Assert.NotNull(frame);
        var mode = window.ActualThemeVariant == ThemeVariant.Dark ? "dark" : "light";
        frame.Save(Path.Combine(directory, $"{name}-{mode}.png"), PngBitmapEncoderOptions.Default);
    }
}
