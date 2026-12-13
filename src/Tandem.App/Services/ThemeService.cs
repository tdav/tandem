using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Tandem.Core.Themes;

namespace Tandem.App.Services;

/// <summary>
/// Puts a <see cref="ThemeDefinition"/> on screen: its colour tokens into the app's light and dark theme
/// dictionaries (as <c>Tandem.Color.*</c> colours, <c>Tandem.*</c> brushes, the views' own keys and Fluent's control
/// brushes), the Fluent palette, its font families, text styles and sizes. Which variant shows (light, dark, the
/// system's) stays <see cref="App.ApplyTheme"/>'s choice. Views refer to the resources with DynamicResource, so a
/// theme applied while windows are open changes them at once.
/// </summary>
public static class ThemeService
{
    /// <summary>The theme on screen; Swiss Blue until another is applied.</summary>
    public static ThemeDefinition Current { get; private set; } = BuiltInThemes.SwissBlue;

    /// <summary>Raised after a theme has been applied.</summary>
    public static event EventHandler? Applied;

    /// <summary>Applies <paramref name="theme"/> to <see cref="Avalonia.Application.Current"/>.</summary>
    public static void Apply(ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        if (Application.Current is { } app)
        {
            // A theme file may set only some tokens; the rest are the built-in theme's.
            var complete = theme.WithFallback(BuiltInThemes.Stone);
            var resources = app.Resources;
            WriteColors(resources, ThemeVariant.Light, complete, dark: false);
            WriteColors(resources, ThemeVariant.Dark, complete, dark: true);
            WritePalette(app, ThemeVariant.Light, complete, dark: false);
            WritePalette(app, ThemeVariant.Dark, complete, dark: true);
            WriteFonts(resources, complete);
            WriteSizes(resources, complete);
        }

        Current = theme;
        Applied?.Invoke(null, EventArgs.Empty);
    }

    private static readonly (string Role, string Fallback)[] ExtraRoles =
    [
        ("path", "accent"), ("on-path", "on-accent"), ("button", "bar"), ("keycap", "surface"),
        ("workspace", "surface-raised"), ("marked-bg", "surface"), ("track", "line"), ("link", "ink"),
        ("doc", "file"), ("archive", "file"), ("image", "file"), ("code", "file"), ("media", "file"),
        ("success", "ink"), ("warning", "ink")
    ];

    private static void WriteColors(IResourceDictionary resources, ThemeVariant variant, ThemeDefinition theme,
        bool dark)
    {
        if (!resources.ThemeDictionaries.TryGetValue(variant, out var provider) ||
            provider is not IResourceDictionary target)
        {
            var created = new ResourceDictionary();
            resources.ThemeDictionaries[variant] = created;
            target = created;
        }

        var colors = new Dictionary<string, Color>(StringComparer.Ordinal);
        foreach (var (token, value) in theme.Colors)
            colors[token] = Color.Parse(dark ? value.Dark : value.Light);

        // External palettes predate the Swiss components. Recompute their aliases every time so
        // switching away from Swiss never leaves a stale surface or light-only foreground.
        foreach (var (role, fallback) in ExtraRoles)
            colors.TryAdd(role, colors[fallback]);
        colors.TryAdd("marked", Color.Parse(dark ? "#FF9BAB" : "#A2002C"));
        colors.TryAdd("danger", Color.Parse(dark ? "#FFADB3" : "#A21224"));
        colors.TryAdd("hidden", Color.Parse(dark ? "#C9A7DD" : "#774A8F"));
        colors.TryAdd("shadow", Colors.Transparent);
        target["Tandem.ButtonShadow"] = new BoxShadows(new BoxShadow { OffsetY = 1, Blur = 3, Color = colors["shadow"] });

        // Each entry gets a new object, so every DynamicResource on the key is told it changed.
        foreach (var (token, color) in colors)
        {
            var name = ThemeResourceMap.Pascal(token);
            target["Tandem.Color." + name] = color;
            target["Tandem." + name] = new SolidColorBrush(color);
        }

        foreach (var (key, token) in ThemeResourceMap.Semantic.Concat(ThemeResourceMap.FluentBrushes))
            if (colors.TryGetValue(token, out var color))
                target[key] = new SolidColorBrush(color);

        foreach (var (key, token) in ThemeResourceMap.FluentColors)
            if (colors.TryGetValue(token, out var color))
                target[key] = color;

        var transparent = new SolidColorBrush(dark ? Color.FromArgb(0, 0, 0, 0) : Color.FromArgb(0, 255, 255, 255));
        var box = Geometry.Parse(ThemeResourceMap.IconBox);
        foreach (var (key, token, geometry) in ThemeResourceMap.Icons)
        {
            if (!colors.TryGetValue(token, out var color)) continue;
            var group = new DrawingGroup();
            group.Children.Add(new GeometryDrawing { Brush = transparent, Geometry = box });
            group.Children.Add(new GeometryDrawing { Brush = new SolidColorBrush(color), Geometry = Geometry.Parse(geometry) });
            target[key] = new DrawingImage(group);
        }
    }

    /// <summary>Fluent's own palette: its accent is the input colour (focus, not the navigation accent), the window
    /// background the surface, the main text the ink.</summary>
    private static void WritePalette(Application app, ThemeVariant variant, ThemeDefinition theme, bool dark)
    {
        if (app.Styles.OfType<FluentTheme>().FirstOrDefault() is not { } fluent) return;
        if (!fluent.Palettes.TryGetValue(variant, out var palette))
        {
            palette = new ColorPaletteResources();
            fluent.Palettes[variant] = palette;
        }

        Color? Token(string name) => theme.Colors.TryGetValue(name, out var value)
            ? Color.Parse(dark ? value.Dark : value.Light)
            : null;

        if (Token("focus") is { } accent) palette.Accent = accent;
        if (Token("surface") is { } region) palette.RegionColor = region;
        if (Token("ink") is { } baseHigh) palette.BaseHigh = baseHigh;
    }

    private static void WriteFonts(IResourceDictionary resources, ThemeDefinition theme)
    {
        var ui = FontFamilyOf(theme, "ui");
        var mono = FontFamilyOf(theme, "mono");
        resources["Tandem.Font.Ui"] = ui;
        resources["Tandem.Font.Mono"] = mono;
        resources["ContentControlThemeFontFamily"] = ui;
        var body = theme.Id == BuiltInThemes.SwissBlueId ? "dialog-text" : "data";
        resources["ControlContentThemeFontSize"] = theme.TextStyles[body].FontSize;

        foreach (var (name, style) in theme.TextStyles)
        {
            var pascal = ThemeResourceMap.Pascal(name);
            resources["Tandem.FontSize." + pascal] = style.FontSize;
            resources["Tandem.LineHeight." + pascal] = style.LineHeight;
            resources["Tandem.FontWeight." + pascal] = (FontWeight)style.FontWeight;
        }
    }

    private static void WriteSizes(IResourceDictionary resources, ThemeDefinition theme)
    {
        // Layout tokens introduced by Swiss Blue have no Stone equivalent.
        var sizes = theme.WithFallback(BuiltInThemes.SwissBlue).Sizes;
        resources["Tandem.IndicatorMargin"] = new Thickness(sizes["indicator-gap"], 0, 0, 0);
        resources["Tandem.FocusThickness"] = new Thickness(sizes["focus-width"]);
        resources["Tandem.InputPadding"] = new Thickness(sizes["input-x"], sizes["input-y"]);
        resources["Tandem.SwitchMargin"] = new Thickness(sizes["switch-width"] + sizes["indicator-gap"], 0, 0, 0);
        // Fluent's native toggle animates over a 40 DIP track.
        resources["Tandem.SwitchKnobOffset"] = new Thickness(sizes["switch-width"] - 40, 0, 0, 0);
        foreach (var (name, value) in sizes)
        {
            var pascal = ThemeResourceMap.Pascal(name);
            resources["Tandem.Size." + pascal] = value;
            if (name.StartsWith("radius-", StringComparison.Ordinal))
                resources["Tandem.CornerRadius." + pascal] = new CornerRadius(value);
        }

        if (theme.Sizes.TryGetValue("radius-control", out var control))
            resources["ControlCornerRadius"] = new CornerRadius(control);
        if (theme.Sizes.TryGetValue("radius-window", out var window))
            resources["OverlayCornerRadius"] = new CornerRadius(window);
    }

    /// <summary>The font of a family token: its CSS-like list without quotes, in order, with the generic names
    /// replaced by concrete families (<see cref="ThemeResourceMap.GenericFamilies"/>).</summary>
    internal static FontFamily FontFamilyOf(ThemeDefinition theme, string familyToken)
    {
        theme.FontFamilies.TryGetValue(familyToken, out var list);
        var names = FontFamilyList(list);
        return names.Split(',')[0] == "Inter" ? new FontFamily("fonts:Inter#Inter") : new FontFamily(names);
    }

    /// <summary>A CSS-like family list as Avalonia's comma-separated one; the platform's default font when nothing
    /// remains.</summary>
    internal static string FontFamilyList(string? cssList)
    {
        var names = new List<string>();
        foreach (var raw in (cssList ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var name = raw.Trim('"', '\'').Trim();
            if (name.Length == 0) continue;
            var expanded = ThemeResourceMap.GenericFamilies.TryGetValue(name, out var concrete) ? concrete : [name];
            foreach (var family in expanded)
                if (!names.Contains(family, StringComparer.OrdinalIgnoreCase))
                    names.Add(family);
        }

        return names.Count == 0 ? FontFamily.DefaultFontFamilyName : string.Join(", ", names);
    }
}
