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
        Run("19 Date and time solved", () =>
        {
            Check("parse date + time", SolveDate.Parse("2026-12-02 14:33") == new DateTime(2026, 12, 2, 14, 33, 0));
            Check("parse date only (older files) = midnight", SolveDate.Parse("2026-12-02") == new DateTime(2026, 12, 2));
            Check("parse a typed 12-hour time", SolveDate.Parse("2026-12-02 2:33 PM") == new DateTime(2026, 12, 2, 14, 33, 0));
            Check("parse with seconds / T", SolveDate.Parse("2026-12-02 14:33:59") is not null && SolveDate.Parse("2026-12-02T14:33") is not null);
            Check("not a date", SolveDate.Parse("yesterday") is null && SolveDate.SortValue("yesterday") == 0 && SolveDate.Day("x") == "");
            Equal("day of a timed date", "2026-12-02", SolveDate.Day("2026-12-02 14:33"));
            var mixed = new[] { "2026-12-02 14:33", "2026-12-01", "2026-12-02 09:05", "2026-12-02", "2025-01-31 23:59" };
            SameText("sorting mixes old and new dates in time order",
                "2025-01-31 23:59, 2026-12-01, 2026-12-02, 2026-12-02 09:05, 2026-12-02 14:33",
                string.Join(", ", mixed.OrderBy(SolveDate.SortValue)));
            Check("sort text sorts like the value", mixed.OrderBy(SolveDate.SortText, StringComparer.Ordinal).SequenceEqual(mixed.OrderBy(SolveDate.SortValue)));

            Equal("click Solved (sorted by #): newest first", "DateSort DESC", BrowserSort.Next("Num DESC", "DateSort"));
            Equal("click Solved again: oldest first", "DateSort ASC", BrowserSort.Next("DateSort DESC", "DateSort"));
            Equal("and again: newest first", "DateSort DESC", BrowserSort.Next("DateSort ASC", "DateSort"));
            Equal("click # while sorted by Solved", "Num DESC", BrowserSort.Next("DateSort ASC", "Number"));
            Equal("click # again", "Num ASC", BrowserSort.Next("Num DESC", "Number"));
            Equal("click Name: A-Z, then Z-A", "Name DESC", BrowserSort.Next(BrowserSort.Next("Num DESC", "Name"), "Name"));
            Equal("no remembered sort", "DateSort DESC", BrowserSort.Next("", "DateSort"));

            var info = SolutionInfo.FromCode("/*\n * Problem Link: https://codeforces.com/problemset/problem/71/A\n */\nint main(){}\n", ".cpp");
            Check("a new save gets the date and the time", info.DateAuto && System.Text.RegularExpressions.Regex.IsMatch(info.DateSolved, @"^\d{4}-\d\d-\d\d \d\d:\d\d$"), info.DateSolved);

            // numbering and the analytics follow the time inside a day
            var repo = Path.Combine(tmp, "timed");
            Directory.CreateDirectory(repo);
            CPSaver.Core.Git.Run(repo, "init", "-q", "-b", "main");
            CPSaver.Core.Git.Run(repo, "config", "user.name", "T"); CPSaver.Core.Git.Run(repo, "config", "user.email", "t@example.com");
            void Put(string link, string date)
            {
                var code = $"/*\n * Problem Name: P{link.GetHashCode() & 0xffff}\n * Problem Link: {link}\n * Date Solved: {date}\n */\nint main(){{}}\n";
                var r = Saver.Save(SolutionInfo.FromCode(code, ".cpp"), repo, new SaveOptions { Push = false, UpdateIndexes = true });
                Check("saved " + link, r.Success, r.Error);
            }
            Put("https://codeforces.com/problemset/problem/4/A", "2026-12-02 18:00");
            Put("https://codeforces.com/problemset/problem/1/A", "2026-12-02 08:30");
            Put("https://codeforces.com/problemset/problem/71/A", "2026-12-02");
            Put("https://codeforces.com/problemset/problem/231/A", "2026-12-01 23:00");
            var all = SolutionRepo.GetAll(repo);
            SameText("numbers follow date and time (#1 = first)",
                "231A #1, 71A #2, 1A #3, 4A #4",
                string.Join(", ", all.OrderBy(s => s.Number).Select(s => $"{s.Id} #{s.Number}")));
            var rd = ReportData.Build(repo, new DateTime(2026, 12, 2));
            Check("analytics count timed dates per day", rd.Problems.Count(p => p.Date == new DateTime(2026, 12, 2)) == 3 && rd.CurrentStreak == 2,
                $"{rd.Problems.Count(p => p.Date == new DateTime(2026, 12, 2))} today, streak {rd.CurrentStreak}");

            // saving the same problem again keeps the first date and time
            var again = SolutionInfo.FromCode("/*\n * Problem Name: Watermelon\n * Problem Link: https://codeforces.com/problemset/problem/4/A\n */\nint main(){ return 0; }\n", ".cpp");
            Saver.Save(again, repo, new SaveOptions { Push = false, UpdateIndexes = true });
            Equal("re-save keeps the first date and time", "2026-12-02 18:00",
                SolutionRepo.GetAll(repo).First(s => s.Id == "4A").DateSolved);
            var readme = File.ReadAllText(Path.Combine(repo, "README.md"));
            Check("README lists the time", readme.Contains("2026-12-02 18:00"));
        });
    }
}
