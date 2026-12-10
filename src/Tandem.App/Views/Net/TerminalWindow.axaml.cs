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
        // Windows: своя кнопка на панели задач, не в группе главного окна, и свой значок.
        Opened += (_, _) =>
        {
            if (!OperatingSystem.IsWindows()) return;
            if (TryGetPlatformHandle() is { } handle) WinTaskbar.SetAppId(handle.Handle, WinTaskbar.ConsoleAppId);
            Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://Tandem.App/Assets/Console.ico")));
        };
        Activated += (_, _) => ConsoleView.FocusTerminal();
    }
}
