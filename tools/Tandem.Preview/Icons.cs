using Avalonia.Controls;
using Avalonia.Media;
using Tandem.App.Views;

namespace Tandem.Preview;

internal static class Icons
{
    public static Control Make(string name, IBrush color, double size = 16, bool filled = false) =>
        new SwissIcon { Kind = name, Width = size, Height = size, Foreground = color, Filled = filled };
}
