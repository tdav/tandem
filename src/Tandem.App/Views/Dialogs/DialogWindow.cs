using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Tandem.App.Resources;

namespace Tandem.App.Views.Dialogs;

/// <summary>
/// The frame every file-command dialog shares: a fixed-size window centred on its owner, a column of content and a
/// row of buttons on the right, the cancel button left of the main action. Enter presses the default button and Esc the cancel button (Avalonia's
/// <see cref="Button.IsDefault"/> and <see cref="Button.IsCancel"/>); the default button has the focus when the
/// dialog opens, unless a text field asks for it. All logic lives in the dialog's view model.
/// </summary>
public abstract class DialogWindow : Window
{
    private Control? _initialFocus;

    protected DialogWindow(string title)
    {
        Title = title;
        SizeToContent = SizeToContent.WidthAndHeight;
        CanResize = false;
        CanMinimize = false;
        CanMaximize = false;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Opened += (_, _) => _initialFocus?.Focus();
    }

    /// <summary>The body above the buttons; <paramref name="initialFocus"/> gets the focus when the dialog opens.</summary>
    protected void SetContent(Control initialFocus, IEnumerable<Control> body, params Button[] buttons) =>
        SetContent(initialFocus, body, null, buttons);

    /// <summary>То же, что <see cref="SetContent(Control, IEnumerable{Control}, Button[])"/>, и
    /// <paramref name="footerStart"/> у левого края ряда кнопок.</summary>
    protected void SetContent(Control initialFocus, IEnumerable<Control> body, Control? footerStart, Button[] buttons)
    {
        _initialFocus = initialFocus;
        var panel = new StackPanel { Spacing = 12, Margin = new Thickness(20), MinWidth = 380, MaxWidth = 560 };
        foreach (var control in body) panel.Children.Add(control);
        var row = new WrapPanel
        {
            ItemSpacing = 8,
            LineSpacing = 8,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        // «Отмена», переданная последней, встаёт в начало ряда: основное действие (Сохранить, ОК) — крайнее справа,
        // «Отмена» — слева от него. Где «Отмена» уже в середине ряда, порядок оставлен как задан.
        if (buttons.Length > 1 && buttons[^1].IsCancel) buttons = [buttons[^1], .. buttons[..^1]];
        foreach (var button in buttons) row.Children.Add(button);
        var footer = new DockPanel { Margin = new Thickness(0, 4, 0, 0) };
        if (footerStart is not null)
        {
            footerStart.Margin = new Thickness(0, 0, 16, 0);
            footerStart.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(footerStart, Dock.Left);
            footer.Children.Add(footerStart);
        }
        footer.Children.Add(row);
        panel.Children.Add(footer);
        Content = panel;
    }

    protected static Button MakeButton(string text, bool isDefault = false, bool isCancel = false, string? name = null,
        bool danger = false)
    {
        var button = new Button
        {
            Content = text,
            IsDefault = isDefault,
            IsCancel = isCancel,
            MinWidth = 90,
            HorizontalContentAlignment = HorizontalAlignment.Center,
        };
        if (name is not null) button.Name = name;
        if (danger) button.Classes.Add("danger");
        return button;
    }

    protected static Button CancelButton(bool isDefault = false) =>
        MakeButton(Loc.Get("Button_Cancel"), isDefault: isDefault, isCancel: true, name: "Cancel");

    protected static TextBlock Text(string? text, bool secondary = false, string? name = null)
    {
        var block = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, MaxWidth = 560 };
        if (secondary) block.Classes.Add("secondary");
        if (name is not null) block.Name = name;
        return block;
    }

    /// <summary>A line in the error colour, hidden while <paramref name="text"/> is empty.</summary>
    protected static TextBlock ErrorText(string name)
    {
        var block = Text(null, name: name);
        block.IsVisible = false;
        block.Bind(TextBlock.ForegroundProperty, block.GetResourceObservable("Tandem.ErrorForeground"));
        return block;
    }

    protected static void ShowError(TextBlock block, string? error)
    {
        block.Text = error;
        block.IsVisible = !string.IsNullOrEmpty(error);
    }
}
