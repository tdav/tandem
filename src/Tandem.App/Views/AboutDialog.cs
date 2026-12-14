using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Tandem.App.Resources;
using Tandem.App.Services;

namespace Tandem.App.Views;

/// <summary>"About Tandem": the application's name, its version and an OK button. Modal to the main window.</summary>
public sealed class AboutDialog : Window
{
    public AboutDialog()
    {
        Title = Loc.Get("About_Title");
        SizeToContent = SizeToContent.WidthAndHeight;
        CanResize = false;
        CanMinimize = false;
        CanMaximize = false;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var ok = new Button
        {
            Name = "OK",
            Content = Loc.Get("Button_OK"),
            IsDefault = true,
            IsCancel = true,
            MinWidth = 90,
            HorizontalAlignment = HorizontalAlignment.Right,
            HorizontalContentAlignment = HorizontalAlignment.Center,
        };
        ok.Click += (_, _) => Close();
        Opened += (_, _) => ok.Focus();
        var title = new TextBlock { Text = "Tandem", FontSize = 24, FontWeight = FontWeight.SemiBold };
        title.Bind(TextBlock.ForegroundProperty, title.GetResourceObservable("Tandem.Link"));
        Content = new StackPanel
        {
            Margin = new Thickness(24, 20),
            Spacing = 8,
            MinWidth = 300,
            Children =
            {
                title,
                new SelectableTextBlock { Name = "Version", Text = Loc.Format("About_Version", AppVersion.Current) },
                new TextBlock { Text = Loc.Get("About_Description"), Classes = { "secondary" } },
                new TextBlock { Text = "© 2026 davron · MIT License", Classes = { "secondary" } },
                new Border { Height = 8 },
                ok,
            },
        };
    }

    /// <summary>Shows the window modal to <paramref name="owner"/> when it is shown; completes when it is closed.</summary>
    public static Task ShowAsync(Window? owner)
    {
        var dialog = new AboutDialog();
        if (owner is { IsVisible: true }) return ModalGate.ShowDialogAsync(dialog, owner);
        var closed = new TaskCompletionSource();
        dialog.Closed += (_, _) => closed.TrySetResult();
        dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        dialog.Show();
        return closed.Task;
    }
}
