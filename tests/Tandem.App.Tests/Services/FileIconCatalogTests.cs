using System.Xml.Linq;
using Avalonia.Headless.XUnit;
using Avalonia.Platform;
using Tandem.App.Services;

namespace Tandem.App.Tests.Services;

public sealed class FileIconCatalogTests
{
    [AvaloniaFact]
    public void All_file_icons_exist_as_valid_svg_resources_in_light_and_dark_themes()
    {
        Assert.Equal(20, FileIconCatalog.GeneralKinds.Count);
        Assert.True(FileIconCatalog.ProgrammingKinds.Count >= 11);

        foreach (var kind in FileIconCatalog.AllKinds)
        {
            foreach (var isDark in new[] { false, true })
            {
                var uri = FileIconCatalog.GetResourceUri(kind, isDark);
                Assert.True(AssetLoader.Exists(uri), $"Не найден ресурс иконки: {uri}");

                using var stream = AssetLoader.Open(uri);
                var doc = XDocument.Load(stream);
                var root = doc.Root;
                Assert.NotNull(root);
                Assert.Equal("svg", root.Name.LocalName);
                Assert.Equal("0 0 16 16", root.Attribute("viewBox")?.Value);
                Assert.DoesNotContain(root.Descendants(), e => e.Name.LocalName == "text");
            }
        }
    }

    [Theory]
    [InlineData("Docs", true, "folder")]
    [InlineData("notes.txt", false, "txt")]
    [InlineData("report.pdf", false, "pdf")]
    [InlineData("spec.docx", false, "doc")]
    [InlineData("budget.xlsx", false, "xls")]
    [InlineData("deck.pptx", false, "ppt")]
    [InlineData("data.csv", false, "csv")]
    [InlineData("README.md", false, "md")]
    [InlineData("photo.png", false, "image")]
    [InlineData("logo.svg", false, "svg")]
    [InlineData("track.mp3", false, "audio")]
    [InlineData("clip.mp4", false, "video")]
    [InlineData("backup.zip", false, "archive")]
    [InlineData("setup.exe", false, "exe")]
    [InlineData("ubuntu.iso", false, "iso")]
    [InlineData("Inter.woff2", false, "font")]
    [InlineData("cache.sqlite", false, "db")]
    [InlineData("app.toml", false, "config")]
    [InlineData("server.log", false, "log")]
    [InlineData("Program.cs", false, "csharp")]
    [InlineData("index.js", false, "js")]
    [InlineData("app.tsx", false, "ts")]
    [InlineData("train.py", false, "python")]
    [InlineData("index.html", false, "html")]
    [InlineData("theme.scss", false, "css")]
    [InlineData("design.json", false, "json")]
    [InlineData("Strings.resx", false, "xml")]
    [InlineData("ci.yaml", false, "yaml")]
    [InlineData("schema.sql", false, "sql")]
    [InlineData("deploy.ps1", false, "shell")]
    [InlineData("engine.cpp", false, "cpp")]
    [InlineData("Main.java", false, "java")]
    [InlineData("lib.rs", false, "rust")]
    [InlineData("main.go", false, "go")]
    [InlineData(".gitignore", false, "git")]
    [InlineData("Dockerfile", false, "docker")]
    [InlineData("script.rb", false, "code")]
    [InlineData("unknown.xyz", false, "file")]
    [InlineData("Makefile", false, "file")]
    public void ResolveKind_maps_filenames_and_extensions_to_expected_icon(
        string fileName,
        bool isDirectory,
        string expectedKind)
    {
        Assert.Equal(expectedKind, FileIconCatalog.ResolveKind(fileName, isDirectory));
    }

    [Fact]
    public void GetResourceUri_falls_back_to_file_for_unknown_kind()
    {
        Assert.Equal(
            new Uri("avares://Tandem.App/Assets/FileIcons/light/file.svg"),
            FileIconCatalog.GetResourceUri("nonexistent", isDark: false));
        Assert.Equal(
            new Uri("avares://Tandem.App/Assets/FileIcons/dark/file.svg"),
            FileIconCatalog.GetResourceUri("nonexistent", isDark: true));
    }
}
