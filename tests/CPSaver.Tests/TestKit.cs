using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace CPSaver.Tests;

/// <summary>A tiny test runner: sections of named checks, a summary, exit code 1 on failure.</summary>
public static class T
{
    public static int Pass, Fail;
    public static readonly List<string> Failures = new();
    private static string _section = "";

    public static void Section(string name)
    {
        _section = name;
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"\n[{name}]");
        Console.ResetColor();
    }

    public static void Check(string name, bool ok, string detail = "")
    {
        if (ok)
        {
            Pass++;
            Console.ForegroundColor = ConsoleColor.Green; Console.Write("  PASS  "); Console.ResetColor(); Console.WriteLine(name);
        }
        else
        {
            Fail++;
            Failures.Add($"{_section} / {name}" + (detail.Length > 0 ? "  -- " + detail : ""));
            Console.ForegroundColor = ConsoleColor.Red; Console.Write("  FAIL  "); Console.ResetColor(); Console.WriteLine(name + (detail.Length > 0 ? "  -- " + detail : ""));
        }
    }

    public static void Equal<TV>(string name, TV expected, TV actual)
    {
        var ok = EqualityComparer<TV>.Default.Equals(expected, actual);
        Check(name, ok, ok ? "" : $"expected [{Show(expected)}] got [{Show(actual)}]");
    }

    /// <summary>Compares two texts and shows the first difference.</summary>
    public static void SameText(string name, string expected, string actual)
    {
        if (expected == actual) { Check(name, true); return; }
        int i = 0;
        while (i < expected.Length && i < actual.Length && expected[i] == actual[i]) i++;
        string Around(string s) => Show(s.Substring(Math.Max(0, i - 40), Math.Min(s.Length - Math.Max(0, i - 40), 100)));
        Check(name, false, $"first difference at {i}:\n      expected: {Around(expected)}\n      actual:   {Around(actual)}");
    }

    private static string Show(object? o) => (o?.ToString() ?? "null").Replace("\r", "\\r").Replace("\n", "\\n");

    public static void Throws(string name, Action a, Func<Exception, bool>? match = null)
    {
        try { a(); Check(name, false, "no exception"); }
        catch (Exception ex) { Check(name, match?.Invoke(ex) ?? true, ex.Message); }
    }

    /// <summary>Runs a section, counting an unexpected exception as a failure.</summary>
    public static void Run(string name, Action body)
    {
        Section(name);
        var sw = Stopwatch.StartNew();
        try { body(); }
        catch (Exception ex) { Check("section ran without an exception", false, ex.ToString()); }
    }

    /// <summary>Runs git for test setup and returns its output.</summary>
    public static string Git(string dir, params string[] args) => CPSaver.Core.Git.Run(dir, args).Output;

    public static string FixturePath(params string[] parts) =>
        Path.Combine(new[] { AppContext.BaseDirectory, "Fixtures" }.Concat(parts).ToArray());
}
