using Tandem.App.Input;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform;
using Tandem.App.ViewModels.Net;
using Tandem.Platform.Windows;

namespace Tandem.App.Views.Net;

public sealed partial class TerminalWindow : Window
{
    public TerminalWindow()
    {
        InitializeComponent();
        ConsoleView.EnableKeepOnTop(this);
    }

    public TerminalWindow(TerminalViewModel model) : this()
    {
        DataContext = model;
        AddHandler(KeyDownEvent, (_, e) =>
        {
            if ((e.Key == Key.W && e.KeyModifiers == (PlatformKeys.IsWindows ? KeyModifiers.Control | KeyModifiers.Shift : KeyModifiers.Meta)) ||
                (e.Key == Key.Escape && model.State == TerminalState.Connecting))
            {
                e.Handled = true;
                Close();
            }
        }, RoutingStrategies.Tunnel);
        Opened += (_, _) => ConsoleView.FocusTerminal();
        // Windows: свой значок и своя кнопка на панели задач, не в группе главного окна. Значок — до показа, чтобы
        // не мигал значок Tandem. AppID снимается в Closed: Avalonia поднимает его синхронно из WM_DESTROY, HWND ещё
        // жив; сюда приходят все пути закрытия (и закрытие без Closing), а отменённое закрытие сюда не доходит.
        // В Closed PlatformImpl уже null, поэтому HWND запоминается в Opened.
        if (OperatingSystem.IsWindows())
            Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://Tandem.App/Assets/Console.ico")));
        var hwnd = IntPtr.Zero;
        Opened += (_, _) =>
        {
            if (!OperatingSystem.IsWindows() || TryGetPlatformHandle() is not { } handle) return;
            hwnd = handle.Handle;
            WinTaskbar.SetAppId(hwnd, WinTaskbar.ConsoleAppId);
        };
        Closed += (_, _) =>
        {
            if (OperatingSystem.IsWindows()) WinTaskbar.ClearAppId(hwnd);
        };
        Activated += (_, _) => ConsoleView.FocusTerminal();
    }
}
