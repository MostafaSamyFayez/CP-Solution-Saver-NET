using System.Reflection;
using System.Text.RegularExpressions;

namespace CPSaver.Core;

/// <summary>A code template file: "&lt;Language&gt; - &lt;name&gt;.&lt;ext&gt;" in the templates folder.</summary>
public sealed record TemplateFile(string Name, string Path, string Language, string Ext);

/// <summary>
/// Code templates (one folder, %APPDATA%\CPSolutionSaver\templates). Built-in templates are written
/// when missing; your edits are never overwritten.
/// </summary>
public static class Templates
{
    private const string ResourcePrefix = "CPSaver.Core.Templates.";

    /// <summary>Built-in templates: file name -> code (without the header).</summary>
    public static IReadOnlyList<(string FileName, string Code)> BuiltIn()
    {
        var asm = typeof(Templates).Assembly;
        var list = new List<(string, string)>();
        foreach (var res in asm.GetManifestResourceNames().Where(n => n.StartsWith(ResourcePrefix, StringComparison.Ordinal)).OrderBy(n => n, StringComparer.Ordinal))
        {
            using var s = asm.GetManifestResourceStream(res)!;
            using var r = new StreamReader(s);
            list.Add((res[ResourcePrefix.Length..], r.ReadToEnd()));
        }
        return list;
    }

    /// <summary>Writes the built-in templates that are missing. Returns the folder.</summary>
    public static string EnsureBuiltIns()
    {
        var dir = AppPaths.TemplateDir;
        Directory.CreateDirectory(dir);
        foreach (var (name, code) in BuiltIn())
        {
            var path = System.IO.Path.Combine(dir, name);
            if (File.Exists(path)) continue;
            var lang = Languages.Of(name);
            var hdr = Header.Format(EmptyHeaderFields(), "\n", lang.Style);
            var text = (hdr + "\n\n" + Regex.Replace(code, @"\r?\n", "\n").TrimEnd() + "\n").Replace("\n", "\r\n");
            TextFile.Write(path, text);
        }
        // a template customized in 2.0/2.1 (template.cpp) is kept as "C++ - My template.cpp"
        var legacy = AppPaths.LegacyTemplate;
        var mine = System.IO.Path.Combine(dir, "C++ - My template.cpp");
        if (File.Exists(legacy) && !File.Exists(mine))
        {
            var old = Regex.Replace(TextFile.Read(legacy), @"\s+", "");
            var orig = Regex.Replace(LegacyTemplate, @"\s+", "");
            if (old.Length > 0 && old != orig) File.Copy(legacy, mine);
        }
        return dir;
    }

    /// <summary>The empty header put at the top of a template.</summary>
    public static HeaderFields EmptyHeaderFields() => new()
    {
        [Header.Name] = "", [Header.Link] = "", [Header.Difficulty] = "", [Header.Topics] = "", [Header.Notes] = "",
    };

    /// <summary>Templates for a language (by extension); all templates when no extension. "Basic" first, then by name.</summary>
    public static List<TemplateFile> List(string? extension = null)
    {
        var dir = EnsureBuiltIns();
        var want = string.IsNullOrEmpty(extension) ? null : Languages.Of(extension).Name;
        return Directory.EnumerateFiles(dir)
            .Select(p => { var l = Languages.Of(p); return new TemplateFile(System.IO.Path.GetFileNameWithoutExtension(p), p, l.Name, System.IO.Path.GetExtension(p).ToLowerInvariant()); })
            .Where(t => want is null || t.Language == want)
            .OrderBy(t => t.Name.EndsWith(" - Basic", StringComparison.Ordinal) ? 0 : 1)
            .ThenBy(t => t.Name, StringComparer.Create(System.Globalization.CultureInfo.InvariantCulture, true))
            .ToList();
    }

    /// <summary>The template "Reset after saving" uses for this language: the choice in Settings, else "&lt;Language&gt; - Basic".</summary>
    public static string? DefaultPathFor(AppConfig cfg, string extension)
    {
        var lang = Languages.Of(extension);
        var all = List(extension);
        cfg.DefaultTemplates.TryGetValue(lang.Name, out var chosen);
        var t = all.FirstOrDefault(x => x.Name == chosen) ?? all.FirstOrDefault();
        return t?.Path;
    }

    /// <summary>Writes a template into the practice file (the language's default template when none is given).</summary>
    public static void ResetPracticeFile(string practicePath, AppConfig? cfg = null, string? templatePath = null)
    {
        if (templatePath is null && cfg is not null) templatePath = DefaultPathFor(cfg, System.IO.Path.GetExtension(practicePath));
        if (templatePath is null) throw new InvalidOperationException($"No template found for {System.IO.Path.GetExtension(practicePath)} files.");
        if (!File.Exists(templatePath)) TextFile.Write(templatePath, Regex.Replace(LegacyTemplate, @"\r?\n", "\r\n"));
        TextFile.Write(practicePath, TextFile.Read(templatePath));
    }

    /// <summary>Adds any missing header fields (Difficulty, Topics, ...) to a file's header without touching the code.</summary>
    public static bool AddHeaderFields(string path)
    {
        var code = TextFile.Read(path);
        var h = Header.Parse(code);
        var style = Languages.Of(path).Style;
        string updated;
        if (h.HasHeader)
        {
            var f = new HeaderFields(h.Fields);
            foreach (var k in new[] { Header.Name, Header.Link, Header.Difficulty, Header.Topics, Header.Notes }) if (!f.ContainsKey(k)) f[k] = "";
            updated = h.Prefix + Header.Format(f, h.Newline, style) + h.Newline + h.Body;
        }
        else
        {
            updated = Header.Format(EmptyHeaderFields(), h.Newline, style) + h.Newline + h.Newline + code;
        }
        if (updated == code) return false;
        TextFile.Write(path, updated);
        return true;
    }

    /// <summary>A safe template file name for a language and a name: "C++ - My template.cpp".</summary>
    public static string FileNameFor(string languageName, string name, string ext)
    {
        var clean = Regex.Replace(name.Trim(), "[\\\\/:*?\"<>|]", "");
        return $"{languageName} - {clean}{ext}";
    }

    /// <summary>The template of version 2.0 (template.cpp), used to recognize an unchanged copy.</summary>
    public const string LegacyTemplate = """
        /*
         * Problem Name:
         * Problem Link:
         * Difficulty:
         * Topics:
         * Notes:
         */

        #include <iostream>
        #include <vector>
        #include <string>
        #include <algorithm>

        using namespace std;

        int main() {
            ios_base::sync_with_stdio(false);
            cin.tie(nullptr);

            return 0;
        }
        """;
}
