namespace Tandem.App.Services;

/// <summary>
/// Каталог встроенных SVG-иконок типов файлов (светлая и тёмная темы Swiss Blue), скомпилированных в ресурсы
/// сборки (<c>avares://Tandem.App/Assets/FileIcons/{light|dark}/{kind}.svg</c>).
/// </summary>
public static class FileIconCatalog
{
    private const string BaseUri = "avares://Tandem.App/Assets/FileIcons/";

    /// <summary>Топ-20 общих типов файлов.</summary>
    public static readonly IReadOnlyList<string> GeneralKinds =
    [
        "folder", "file", "txt", "pdf", "doc", "xls", "ppt", "csv", "md", "image",
        "svg", "audio", "video", "archive", "exe", "iso", "font", "db", "config", "log",
    ];

    /// <summary>Общая иконка кода и набор форматов программирования (Топ-10 и ключевые dev-файлы).</summary>
    public static readonly IReadOnlyList<string> ProgrammingKinds =
    [
        "code", "csharp", "js", "ts", "python", "html", "css", "json", "xml", "yaml",
        "sql", "shell", "cpp", "java", "rust", "go", "git", "docker",
    ];

    /// <summary>Все доступные ключи иконок в ресурсах.</summary>
    public static readonly IReadOnlyList<string> AllKinds =
        GeneralKinds.Concat(ProgrammingKinds).ToArray();

    private static readonly HashSet<string> KnownKinds =
        new(AllKinds, StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<string, string> ExactFileNames =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["dockerfile"] = "docker",
            [".dockerignore"] = "docker",
            ["docker-compose.yml"] = "docker",
            ["docker-compose.yaml"] = "docker",
            ["compose.yml"] = "docker",
            ["compose.yaml"] = "docker",
            [".gitignore"] = "git",
            [".gitattributes"] = "git",
            [".gitmodules"] = "git",
            [".editorconfig"] = "config",
            [".env"] = "config",
        };

    private static readonly Dictionary<string, string> ExtensionMap =
        new(StringComparer.OrdinalIgnoreCase)
        {
            // Общие типы (Топ-20)
            ["txt"] = "txt",
            ["rtf"] = "txt",
            ["pdf"] = "pdf",
            ["doc"] = "doc",
            ["docx"] = "doc",
            ["odt"] = "doc",
            ["pages"] = "doc",
            ["xls"] = "xls",
            ["xlsx"] = "xls",
            ["ods"] = "xls",
            ["numbers"] = "xls",
            ["ppt"] = "ppt",
            ["pptx"] = "ppt",
            ["odp"] = "ppt",
            ["key"] = "ppt",
            ["csv"] = "csv",
            ["tsv"] = "csv",
            ["md"] = "md",
            ["markdown"] = "md",
            ["png"] = "image",
            ["jpg"] = "image",
            ["jpeg"] = "image",
            ["webp"] = "image",
            ["gif"] = "image",
            ["bmp"] = "image",
            ["heic"] = "image",
            ["ico"] = "image",
            ["tif"] = "image",
            ["tiff"] = "image",
            ["svg"] = "svg",
            ["ai"] = "svg",
            ["eps"] = "svg",
            ["fig"] = "svg",
            ["mp3"] = "audio",
            ["wav"] = "audio",
            ["flac"] = "audio",
            ["ogg"] = "audio",
            ["aac"] = "audio",
            ["m4a"] = "audio",
            ["mp4"] = "video",
            ["mkv"] = "video",
            ["mov"] = "video",
            ["avi"] = "video",
            ["webm"] = "video",
            ["m4v"] = "video",
            ["zip"] = "archive",
            ["7z"] = "archive",
            ["rar"] = "archive",
            ["tar"] = "archive",
            ["gz"] = "archive",
            ["bz2"] = "archive",
            ["xz"] = "archive",
            ["tgz"] = "archive",
            ["exe"] = "exe",
            ["msi"] = "exe",
            ["app"] = "exe",
            ["dmg"] = "exe",
            ["dll"] = "exe",
            ["deb"] = "exe",
            ["apk"] = "exe",
            ["iso"] = "iso",
            ["img"] = "iso",
            ["vhd"] = "iso",
            ["ttf"] = "font",
            ["otf"] = "font",
            ["woff"] = "font",
            ["woff2"] = "font",
            ["db"] = "db",
            ["sqlite"] = "db",
            ["sqlite3"] = "db",
            ["mdb"] = "db",
            ["accdb"] = "db",
            ["ini"] = "config",
            ["cfg"] = "config",
            ["conf"] = "config",
            ["toml"] = "config",
            ["env"] = "config",
            ["properties"] = "config",
            ["log"] = "log",

            // Программирование (общий код + Топ-10 и dev-форматы)
            ["cs"] = "csharp",
            ["csproj"] = "csharp",
            ["sln"] = "csharp",
            ["slnx"] = "csharp",
            ["axaml"] = "csharp",
            ["js"] = "js",
            ["jsx"] = "js",
            ["mjs"] = "js",
            ["cjs"] = "js",
            ["ts"] = "ts",
            ["tsx"] = "ts",
            ["mts"] = "ts",
            ["py"] = "python",
            ["pyw"] = "python",
            ["ipynb"] = "python",
            ["html"] = "html",
            ["htm"] = "html",
            ["css"] = "css",
            ["scss"] = "css",
            ["sass"] = "css",
            ["less"] = "css",
            ["json"] = "json",
            ["jsonc"] = "json",
            ["json5"] = "json",
            ["xml"] = "xml",
            ["xaml"] = "xml",
            ["resx"] = "xml",
            ["plist"] = "xml",
            ["xsd"] = "xml",
            ["yml"] = "yaml",
            ["yaml"] = "yaml",
            ["sql"] = "sql",
            ["sh"] = "shell",
            ["bash"] = "shell",
            ["zsh"] = "shell",
            ["ps1"] = "shell",
            ["bat"] = "shell",
            ["cmd"] = "shell",
            ["c"] = "cpp",
            ["h"] = "cpp",
            ["cpp"] = "cpp",
            ["hpp"] = "cpp",
            ["cc"] = "cpp",
            ["java"] = "java",
            ["kt"] = "java",
            ["kts"] = "java",
            ["jar"] = "java",
            ["rs"] = "rust",
            ["go"] = "go",
            ["php"] = "code",
            ["rb"] = "code",
            ["swift"] = "code",
            ["lua"] = "code",
            ["dart"] = "code",
            ["r"] = "code",
            ["scala"] = "code",
        };

    /// <summary>Определяет ключ иконки по имени файла (или признаку директории).</summary>
    public static string ResolveKind(string fileName, bool isDirectory = false)
    {
        if (isDirectory) return "folder";
        if (string.IsNullOrWhiteSpace(fileName)) return "file";

        var trimmed = fileName.Trim();
        if (ExactFileNames.TryGetValue(trimmed, out var exactKind))
            return exactKind;

        var dotIndex = trimmed.LastIndexOf('.');
        if (dotIndex <= 0 || dotIndex == trimmed.Length - 1)
            return "file";

        var ext = trimmed[(dotIndex + 1)..];
        return ExtensionMap.TryGetValue(ext, out var kind) ? kind : "file";
    }

    /// <summary>Возвращает URI встроенного Avalonia-ресурса для указанного ключа и темы.</summary>
    public static Uri GetResourceUri(string kind, bool isDark)
    {
        var normalized = !string.IsNullOrWhiteSpace(kind) && KnownKinds.Contains(kind)
            ? kind.ToLowerInvariant()
            : "file";
        var theme = isDark ? "dark" : "light";
        return new Uri($"{BaseUri}{theme}/{normalized}.svg");
    }

    /// <summary>Возвращает URI встроенного Avalonia-ресурса сразу по имени файла и теме.</summary>
    public static Uri GetResourceUriForFile(string fileName, bool isDirectory, bool isDark) =>
        GetResourceUri(ResolveKind(fileName, isDirectory), isDark);
}
