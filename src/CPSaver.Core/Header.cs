using System.Text.RegularExpressions;

namespace CPSaver.Core;

/// <summary>The fields of a problem header, in order, with case-insensitive keys.</summary>
public sealed class HeaderFields : OrderedDictionary<string, string>
{
    public HeaderFields() : base(StringComparer.OrdinalIgnoreCase) { }

    public HeaderFields(IEnumerable<KeyValuePair<string, string>> items) : this()
    {
        foreach (var kv in items) this[kv.Key] = kv.Value;
    }

    /// <summary>The value of a field, or "" when it is missing.</summary>
    public string Get(string key) => TryGetValue(key, out var v) ? v ?? "" : "";
}

/// <summary>Result of parsing the header at the top of a source file.</summary>
public sealed class ParsedHeader
{
    public HeaderFields Fields { get; init; } = new();
    public bool HasHeader { get; init; }
    /// <summary>The code after the header (the whole text when there is no header).</summary>
    public string Body { get; init; } = "";
    public string Newline { get; init; } = "\n";
    /// <summary>A "#!..." line before the header, kept as it is.</summary>
    public string Prefix { get; init; } = "";
    /// <summary>"block" (/* */), "docstring" (""" """) or "line" (// or # lines); "" without a header.</summary>
    public string Style { get; init; } = "";
}

/// <summary>
/// The problem header:
/// <code>
/// /*
///  * Problem Name: Watermelon
///  * Problem Link: https://codeforces.com/problemset/problem/4/A
///  * Platform: Codeforces          (optional, detected from the link)
///  * Difficulty: 800               (optional, looked up for Codeforces/LeetCode)
///  * Topics: math, brute force     (optional, comma separated)
///  * Notes: anything
///  */
/// </code>
/// Python files use a """ ... """ docstring; consecutive // or # comment lines are read too.
/// </summary>
public static class Header
{
    public const string Name = "Problem Name", Link = "Problem Link", Platform = "Platform", Id = "Problem ID",
        Difficulty = "Difficulty", Level = "Level", Topics = "Topics", DateSolved = "Date Solved", Starred = "Starred", Notes = "Notes";

    /// <summary>The order fields are written in. Other fields follow in their own order.</summary>
    public static readonly string[] Order = { Name, Link, Platform, Id, Difficulty, Level, Topics, DateSolved, Starred, Notes };

    /// <summary>Fields written even when empty (so the user sees where to type).</summary>
    private static readonly string[] AlwaysShown = { Name, Link, Topics, Difficulty, Level, Notes };

    private static readonly Dictionary<string, string> Canonical = new(StringComparer.Ordinal)
    {
        ["problem name"] = Name, ["name"] = Name, ["title"] = Name,
        ["problem link"] = Link, ["link"] = Link, ["url"] = Link, ["problem url"] = Link,
        ["platform"] = Platform, ["judge"] = Platform, ["site"] = Platform,
        ["problem id"] = Id, ["id"] = Id,
        ["difficulty"] = Difficulty, ["rating"] = Difficulty,
        ["level"] = Level,
        ["starred"] = Starred, ["star"] = Starred, ["favorite"] = Starred, ["favourite"] = Starred,
        ["topics"] = Topics, ["topic"] = Topics, ["tags"] = Topics, ["tag"] = Topics,
        ["date solved"] = DateSolved, ["date"] = DateSolved, ["solved"] = DateSolved,
        ["notes"] = Notes, ["note"] = Notes, ["comments"] = Notes,
    };

    /// <summary>The standard name of a header key ("tags" -> "Topics"), or null for other keys.</summary>
    public static string? CanonicalKey(string key)
    {
        var k = Regex.Replace(key.Trim(), @"\s+", " ").ToLowerInvariant();
        return Canonical.TryGetValue(k, out var c) ? c : null;
    }

    public static bool IsStandard(string key) => Order.Contains(key, StringComparer.OrdinalIgnoreCase);

    private static readonly Regex ShebangRx = new(@"^(#![^\r\n]*\r?\n)");
    private static readonly Regex BlockRx = new(@"^\s*/\*(.*?)\*/[ \t]*\r?\n?", RegexOptions.Singleline);
    private static readonly Regex DocstringRx = new("^\\s*(\"\"\"|''')(.*?)\\1[ \\t]*\\r?\\n?", RegexOptions.Singleline);
    // // lines, or # lines that are not C preprocessor directives (#include, #define, ...)
    private static readonly Regex LineCommentsRx = new(@"^(?:[ \t]*(?://|#(?!\s*(?:include|define|pragma|ifn?def|if|endif|else|elif|undef|import|error|line)\b))[^\r\n]*(?:\r?\n|$))+");
    private static readonly Regex KeyLineRx = new(@"^\s*([A-Za-z][A-Za-z ]{0,29}?)\s*:\s?(.*)$");
    private static readonly Regex NewlineRx = new(@"\r?\n");

    /// <summary>Parses the problem header at the top of a source file.</summary>
    public static ParsedHeader Parse(string? code)
    {
        code ??= "";
        var nl = TextFile.NewlineOf(code);
        var none = new ParsedHeader { HasHeader = false, Body = code, Newline = nl };
        var text = code.TrimStart('﻿');
        var prefix = "";
        var pm = ShebangRx.Match(text);
        if (pm.Success) { prefix = pm.Groups[1].Value; text = text[pm.Length..]; }

        string style = ""; string[]? inner = null; int consumed = 0;
        var m = BlockRx.Match(text);
        if (m.Success)
        {
            style = "block"; consumed = m.Length;
            inner = NewlineRx.Split(m.Groups[1].Value).Select(l => Regex.Replace(l, @"^\s*\*?[ \t]?", "")).ToArray();
        }
        if (style == "")
        {
            m = DocstringRx.Match(text);
            if (m.Success)
            {
                style = "docstring"; consumed = m.Length;
                inner = NewlineRx.Split(m.Groups[2].Value).Select(l => Regex.Replace(l, @"^\s*[#*]?[ \t]?", "")).ToArray();
            }
        }
        if (style == "")
        {
            m = LineCommentsRx.Match(text);
            if (m.Success && m.Length > 0)
            {
                style = "line"; consumed = m.Length;
                inner = NewlineRx.Split(m.Value).Select(l => Regex.Replace(l, @"^\s*(//+|#+)[ \t]?", "")).ToArray();
            }
        }
        if (style == "" || inner is null) return none;

        var (fields, sawKnown) = ParseLines(inner, nl);
        if (!sawKnown) return none;   // a normal comment, not our header
        return new ParsedHeader { Fields = fields, HasHeader = true, Body = text[consumed..], Newline = nl, Prefix = prefix, Style = style };
    }

    /// <summary>Parses "Key: value" lines (comment markers already removed).</summary>
    internal static (HeaderFields Fields, bool SawKnown) ParseLines(IEnumerable<string> lines, string newline)
    {
        var fields = new HeaderFields();
        string? lastKey = null;
        bool sawKnown = false;
        foreach (var line in lines)
        {
            if (line.Trim().Length == 0) continue;
            var km = KeyLineRx.Match(line);
            if (km.Success && !Regex.IsMatch(km.Groups[1].Value, "^(https?|ftp)$", RegexOptions.IgnoreCase))
            {
                var canon = CanonicalKey(km.Groups[1].Value);
                var key = canon ?? km.Groups[1].Value.Trim();
                if (canon is not null) sawKnown = true;
                // a "Key:" that is really a continuation (e.g. "Idea: ...") after Notes stays in Notes
                if (canon is null && lastKey == Notes)
                {
                    fields[Notes] = (fields.Get(Notes) + newline + line.Trim()).Trim();
                    continue;
                }
                fields[key] = km.Groups[2].Value.Trim();
                lastKey = key;
            }
            else if (lastKey is not null)
            {
                fields[lastKey] = (fields.Get(lastKey) + newline + line.Trim()).Trim();
            }
        }
        return (fields, sawKnown);
    }

    /// <summary>Writes a header. style "python" gives """ ... """, anything else /* ... */.</summary>
    public static string Format(HeaderFields fields, string newline = "\r\n", string style = "block")
    {
        bool py = style is "python" or "docstring";
        var lines = new List<string> { py ? "\"\"\"" : "/*" };
        var lead = py ? "" : " * ";
        var cont = py ? "    " : " *   ";
        var keys = Order.Where(fields.ContainsKey).ToList();
        keys.AddRange(fields.Keys.Where(k => !Order.Contains(k, StringComparer.OrdinalIgnoreCase)));
        foreach (var k in keys)
        {
            var v = fields.Get(k);
            if (v.Length == 0 && !AlwaysShown.Contains(k, StringComparer.OrdinalIgnoreCase)) continue;
            var parts = NewlineRx.Split(v);
            lines.Add($"{lead}{k}: {parts[0]}".TrimEnd());
            for (int i = 1; i < parts.Length; i++) lines.Add((cont + parts[i]).TrimEnd());
        }
        lines.Add(py ? "\"\"\"" : " */");
        return string.Join(newline, lines);
    }

    private static readonly Regex LeadingBlankLines = new(@"^(\s*\r?\n)+");

    /// <summary>Removes blank lines at the start of the code.</summary>
    public static string TrimLeadingBlankLines(string body) => LeadingBlankLines.Replace(body, "", 1);
}
