using System.Text.Json;
using CPSaver.Core;
using static CPSaver.Tests.T;

namespace CPSaver.Tests;

/// <summary>
/// Compares the C# core with outputs recorded from the PowerShell version (tools/make-parity-fixtures.ps1),
/// so existing solution repos keep the same headers, file names and index files.
/// </summary>
public static class ParityTests
{
    private static JsonElement Load(string name) =>
        JsonDocument.Parse(File.ReadAllText(FixturePath("parity", name))).RootElement;

    private static string S(JsonElement e, string p) => e.GetProperty(p).ValueKind == JsonValueKind.Null ? "" : e.GetProperty(p).GetString() ?? "";
    private static string Today => DateTime.Now.ToString("yyyy-MM-dd");
    // 3.1 writes the time too ("2026-12-02 14:33"); 2.x wrote only the date
    private static string Norm(string s) => System.Text.RegularExpressions.Regex.Replace(s, System.Text.RegularExpressions.Regex.Escape(Today) + @"( \d\d:\d\d)?", "TODAY");
    private static string Lf(string s) => s.Replace("\r\n", "\n");

    public static void RunAll(string tmp)
    {
        Run("Parity: headers and saved files", () =>
        {
            foreach (var c in Load("headers.json").EnumerateArray())
            {
                var name = S(c, "Name");
                var code = S(c, "Code");
                var h = Header.Parse(code);
                Equal($"{name}: has header", c.GetProperty("HasHeader").GetBoolean(), h.HasHeader);
                Equal($"{name}: style", S(c, "Style"), h.Style);
                Equal($"{name}: prefix", S(c, "Prefix"), h.Prefix);
                SameText($"{name}: body", S(c, "Body"), h.Body);
                var expFields = c.GetProperty("Fields").EnumerateArray().Select(f => $"{f[0].GetString()}={f[1].GetString()}").ToList();
                var gotFields = h.Fields.Select(kv => $"{kv.Key}={kv.Value}").ToList();
                SameText($"{name}: fields", string.Join(" | ", expFields), string.Join(" | ", gotFields));
                var info = SolutionInfo.FromCode(code, S(c, "Ext"));
                var ei = c.GetProperty("Info");
                var expInfo = string.Join(" | ", new[] { "Name", "Link", "Platform", "Id", "Difficulty", "Level", "Notes", "DateSolved", "Key", "FileBase", "RelPath", "Language", "Style" }.Select(k => $"{k}={S(ei, k)}"))
                    + $" | Starred={ei.GetProperty("Starred").GetBoolean()} | StarredSet={ei.GetProperty("StarredSet").GetBoolean()} | LevelSet={ei.GetProperty("LevelSet").GetBoolean()} | DateAuto={ei.GetProperty("DateAuto").GetBoolean()}"
                    + " | Topics=" + string.Join(",", ei.GetProperty("Topics").EnumerateArray().Select(t => t.GetString()));
                var gotInfo = $"Name={info.Name} | Link={info.Link} | Platform={info.Platform} | Id={info.Id} | Difficulty={info.Difficulty} | Level={info.Level} | Notes={info.Notes} | DateSolved={Norm(info.DateSolved)} | Key={info.Key} | FileBase={info.FileBase} | RelPath={info.RelPath} | Language={info.Language} | Style={info.Style}"
                    + $" | Starred={info.Starred} | StarredSet={info.StarredSet} | LevelSet={info.LevelSet} | DateAuto={info.DateAuto}"
                    + " | Topics=" + string.Join(",", info.Topics);
                SameText($"{name}: solution info", expInfo, gotInfo);
                // a file without line breaks gets the system's line ending (as in 2.x): compare the text only
                if (code.Contains('\n')) SameText($"{name}: saved file text", S(c, "FileText"), Norm(info.ToFileText()));
                else SameText($"{name}: saved file text", Lf(S(c, "FileText")), Lf(Norm(info.ToFileText())));
            }
        });

        Run("Parity: platforms, problem keys, levels, file names", () =>
        {
            foreach (var p in Load("platforms.json").EnumerateArray())
            {
                var u = S(p, "Url");
                var d = Platforms.Detect(u);
                SameText($"'{u}'", $"{S(p, "Platform")} {S(p, "Id")} {S(p, "Slug")} {S(p, "ContestId")} {S(p, "Index")} {S(p, "Key")}",
                    $"{d.Platform} {d.Id} {d.Slug} {d.ContestId} {d.Index} {Platforms.ProblemKey(u)}");
            }
            foreach (var l in Load("levels.json").EnumerateArray())
            {
                var d = S(l, "Difficulty");
                SameText($"level of '{d}'", $"{S(l, "Level")} {l.GetProperty("Rating").GetInt32()} {S(l, "SortKey")}",
                    $"{Levels.Of(d)} {Levels.RatingOf(d)} {Levels.SortKey(d)}");
            }
            foreach (var s in Load("safenames.json").EnumerateArray())
                Equal($"safe file name of '{S(s, "Text")}'", S(s, "Safe"), SolutionInfo.SafeFileName(S(s, "Text")));
        });

        Run("Parity: README and Index files", () =>
        {
            var repo = Path.Combine(tmp, "parity-repo");
            CopyDir(FixturePath("parity", "repo-input"), repo);
            File.SetLastWriteTime(Path.Combine(repo, "Other", "Some Problem.cpp"), new DateTime(2026, 1, 15, 12, 0, 0));
            Levels.MediumFrom = 1200; Levels.HardFrom = 1800;
            var changed = Indexes.Update(repo);
            Equal("changed files listed", 4, changed.Length);
            foreach (var f in Indexes.Files)
                // index files use the system's line ending (StringBuilder.AppendLine, as in 2.x): compare the text, not CRLF vs LF
                SameText(f, Lf(Norm(File.ReadAllText(FixturePath("parity", "expected", f)))), Lf(Norm(File.ReadAllText(Path.Combine(repo, f)))));
            var sols = SolutionRepo.GetAll(repo).OrderBy(s => s.RelPath, StringComparer.Ordinal).ToList();
            var exp = Load("solutions.json").EnumerateArray().OrderBy(e => S(e, "RelPath"), StringComparer.Ordinal).ToList();
            Equal("same number of solution files", exp.Count, sols.Count);
            SameText("numbers, levels, platforms, names, dates, stars",
                string.Join("\n", exp.Select(e => $"{S(e, "RelPath")} #{e.GetProperty("Number").GetInt32()} {S(e, "Level")} {S(e, "Platform")} {S(e, "Name")} {S(e, "DateSolved")} {e.GetProperty("Starred").GetBoolean()}")),
                string.Join("\n", sols.Select(s => $"{s.RelPath} #{s.Number} {s.Level} {s.Platform} {s.Name} {s.DateSolved} {s.Starred}")));
            var rd = ReportData.Build(repo, new DateTime(2026, 3, 2));
            var er = Load("report.json");
            SameText("report numbers",
                string.Join(" ", new[] { "Total", "Files", "Week", "Month", "ActiveDays", "CurrentStreak", "LongestStreak" }.Select(k => $"{k}={er.GetProperty(k).GetInt32()}")),
                $"Total={rd.Total} Files={rd.Files} Week={rd.Week} Month={rd.Month} ActiveDays={rd.ActiveDays} CurrentStreak={rd.CurrentStreak} LongestStreak={rd.LongestStreak}");
        });
    }

    public static void CopyDir(string from, string to)
    {
        foreach (var dir in Directory.GetDirectories(from, "*", SearchOption.AllDirectories))
            Directory.CreateDirectory(Path.Combine(to, Path.GetRelativePath(from, dir)));
        Directory.CreateDirectory(to);
        foreach (var file in Directory.GetFiles(from, "*", SearchOption.AllDirectories))
            File.Copy(file, Path.Combine(to, Path.GetRelativePath(from, file)), true);
    }
}
