using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;

namespace Tandem.Preview;

internal static class Program
{
    // Run from the checkout root. A separate output directory is useful for a non-destructive check.
    public static void Main(string[] args)
    {
        var root = Path.GetFullPath("docs/mockups/tandem");
        var output = args.Length == 0 ? root : Path.GetFullPath(args.Single());
        AppBuilder.Configure<Application>()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
            .UseSkia().UseHarfBuzz().WithInterFont().SetupWithoutStarting();
        var app = Application.Current!;
        app.Styles.Add(new FluentTheme());

        foreach (var pair in new[] { "swiss-blue", "nordic-teal", "carbon-copper" })
        {
            var json = File.ReadAllText(Path.Combine(root, pair, "DESIGN.json"));
            Directory.CreateDirectory(Path.Combine(output, pair));
            foreach (var mode in new[] { "light", "dark" })
            {
                app.RequestedThemeVariant = mode == "light" ? ThemeVariant.Light : ThemeVariant.Dark;
                var design = new Design(json, pair, mode);
                foreach (var (size, w, h) in new[] { ("wide", 1200, 750), ("compact", 640, 400) })
                {
                    var path = Path.Combine(output, pair, $"{mode}-{size}.png");
                    var preview = new PreviewScene(design, w, h);
                    var window = new Window
                    {
                        Width = w,
                        Height = h,
                        WindowDecorations = WindowDecorations.None,
                        Content = preview,
                        Background = design["workspace"]
                    };
                    window.Show();
                    Dispatcher.UIThread.RunJobs();
                    window.UpdateLayout();
                    preview.CheckLayout();
                    using var bitmap = new RenderTargetBitmap(new PixelSize(w, h), new Vector(96, 96));
                    bitmap.Render(preview);
                    bitmap.Save(path, PngBitmapEncoderOptions.Default);
                    window.Close();
                    Console.WriteLine($"{w}×{h}  {path}");
                }
            }
        }
    }
}
