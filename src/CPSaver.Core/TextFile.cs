using System.Text;

namespace CPSaver.Core;

/// <summary>Reads and writes text files as UTF-8 without BOM, keeping the text's own line endings.</summary>
public static class TextFile
{
    public static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

    public static string Read(string path) => File.ReadAllText(path);

    public static void Write(string path, string text)
    {
        var full = Path.GetFullPath(path);
        var dir = Path.GetDirectoryName(full);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        File.WriteAllText(full, text, Utf8NoBom);
    }

    /// <summary>The line ending the text uses: CRLF, LF, or the system's when there is none.</summary>
    public static string NewlineOf(string? text)
    {
        if (string.IsNullOrEmpty(text)) return Environment.NewLine;
        if (text.Contains("\r\n")) return "\r\n";
        if (text.Contains('\n')) return "\n";
        return Environment.NewLine;
    }
}
