using CPSaver.Core;
using static CPSaver.Tests.T;

namespace CPSaver.Tests;

/// <summary>Tests for what version 3 adds: code colouring, topic list, update schedule.</summary>
public static class ExtraTests
{
    private static Dictionary<string, string> KindOf(string code, string language)
    {
        var d = new Dictionary<string, string>();
        foreach (var t in CodeTokenizer.Tokenize(code, language)) d.TryAdd(code.Substring(t.Start, t.Length), t.Kind);
        return d;
    }

    private static string Show(Dictionary<string, string> d) => string.Join(", ", d.Select(k => k.Key + "=" + k.Value));

    public static void RunAll(string tmp)
    {
        Run("17 Code colouring", () =>
        {
            var cpp = """
                #include <bits/stdc++.h>
                using namespace std;
                // note {x}
                int main() {
                    long long n = 0x1F; string s = "a\"b{}"; char c = '\n';
                    /* multi
                       line */ cout << solve(n) << endl;
                }

                """;
            var tok = CodeTokenizer.Tokenize(cpp, "C++");
            var k = KindOf(cpp, "C++");
            Check("pieces are in order and inside the text", tok.Zip(tok.Skip(1)).All(p => p.First.Start + p.First.Length <= p.Second.Start) && tok.All(t => t.Start + t.Length <= cpp.Length));
            Check("C++: #include, header, keyword, type, number",
                k.GetValueOrDefault("#include") == "preproc" && k.GetValueOrDefault("<bits/stdc++.h>") == "string" && k.GetValueOrDefault("using") == "keyword"
                && k.GetValueOrDefault("int") == "type" && k.GetValueOrDefault("0x1F") == "number", Show(k));
            Check("C++: strings, char, comments",
                k.GetValueOrDefault("\"a\\\"b{}\"") == "string" && k.GetValueOrDefault("'\\n'") == "string" && k.GetValueOrDefault("// note {x}") == "comment"
                && k.Keys.Any(x => x.StartsWith("/* multi") && k[x] == "comment"), Show(k));
            Check("C++: library name and function call", k.GetValueOrDefault("cout") == "builtin" && k.GetValueOrDefault("solve") == "function" && k.GetValueOrDefault("main") == "function", Show(k));

            var py = string.Join("\n",
                "import sys",
                "@cache",
                "def f(x):  # hi",
                "    s = " + new string('\'', 3) + "a\nb" + new string('\'', 3) + " + f\"{x}\"",
                "    return None if x > 1.5e3 else [int(v) for v in input().split()]",
                "");
            var p = KindOf(py, "Python");
            Check("Python: def, comment, triple-quoted and f-strings, decorator, None, number",
                p.GetValueOrDefault("def") == "keyword" && p.GetValueOrDefault("# hi") == "comment"
                && p.GetValueOrDefault(new string('\'', 3) + "a\nb" + new string('\'', 3)) == "string" && p.GetValueOrDefault("f\"{x}\"") == "string"
                && p.GetValueOrDefault("@cache") == "preproc" && p.GetValueOrDefault("None") == "keyword" && p.GetValueOrDefault("1.5e3") == "number", Show(p));
            var jt = CodeTokenizer.Tokenize("String a; string b;", "Java");
            Check("word lists are case-sensitive (Java String is a type, string is not)", jt.Count == 1 && jt[0].Kind == "type");
            var crlf = KindOf("int a; // c\r\nint b;\r\n# x\r\n", "C++");
            Check("CRLF files: a // comment stops before the line break", crlf.ContainsKey("// c"), Show(crlf));
            Check("empty code is fine", CodeTokenizer.Tokenize("", "Go").Count == 0);
            Check("unknown language uses the C++ rules", CodeTokenizer.Tokenize("int x; // c", "Pascal").Count == 2);
        });

        Run("18 Topics, update schedule, version", () =>
        {
            var topics = SolutionRepo.AllTopics(Path.Combine(tmp, "solutions"));
            Check("topics listed, most used first", topics.Count > 0 && topics.Zip(topics.Skip(1)).All(x => x.First.Count >= x.Second.Count),
                string.Join(", ", topics.Select(t => t.Topic + " " + t.Count)));
            var c = new AppConfig { AutoUpdateCheck = true, LastUpdateCheck = "" };
            var now = new DateTime(2026, 11, 23, 20, 0, 0);
            Check("update check due: never checked", AppInfo.UpdateCheckDue(c, now));
            c.LastUpdateCheck = "2026-11-23 10:00";
            Check("update check due: 10 hours ago -> not yet", !AppInfo.UpdateCheckDue(c, now));
            c.LastUpdateCheck = "2026-11-23 07:00";
            Check("update check due: 13 hours ago -> yes", AppInfo.UpdateCheckDue(c, now));
            c.AutoUpdateCheck = false;
            Check("update check off -> never automatic", !AppInfo.UpdateCheckDue(c, now));
            Check("version is set", System.Text.RegularExpressions.Regex.IsMatch(AppInfo.Version, @"^\d+\.\d+\.\d+"), AppInfo.Version);
        });
    }
}
