namespace CPSaver.Core;

/// <summary>A programming language: display name, file extension and header style.</summary>
/// <param name="Style">"block" for /* ... */ headers, "python" for """ ... """ headers.</param>
public sealed record LanguageInfo(string Name, string Ext, string Style);

public static class Languages
{
    /// <summary>Extensions of files that count as solutions.</summary>
    public static readonly string[] SourceExtensions = { ".cpp", ".cc", ".cxx", ".c", ".py", ".java", ".js", ".cs", ".kt", ".go", ".rs" };

    /// <summary>Language info from a file name, a path or an extension (".cpp").</summary>
    public static LanguageInfo Of(string? pathOrExt)
    {
        var s = pathOrExt ?? "";
        string ext = System.Text.RegularExpressions.Regex.IsMatch(s, @"^\.\w+$") ? s : Path.GetExtension(s);
        ext = (ext ?? "").ToLowerInvariant();
        return ext switch
        {
            ".cpp" => new("C++", ".cpp", "block"),
            ".cc" => new("C++", ".cc", "block"),
            ".cxx" => new("C++", ".cxx", "block"),
            ".c" => new("C", ".c", "block"),
            ".py" => new("Python", ".py", "python"),
            ".java" => new("Java", ".java", "block"),
            ".js" => new("JavaScript", ".js", "block"),
            ".cs" => new("C#", ".cs", "block"),
            ".kt" => new("Kotlin", ".kt", "block"),
            ".go" => new("Go", ".go", "block"),
            ".rs" => new("Rust", ".rs", "block"),
            "" => new("C++", ".cpp", "block"),
            _ => new(ext.TrimStart('.').ToUpperInvariant(), ext, "block"),
        };
    }

    public static bool IsSource(string path) =>
        SourceExtensions.Contains(Path.GetExtension(path).ToLowerInvariant());
}
