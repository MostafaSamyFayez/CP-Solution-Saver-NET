using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace CPSaver.Core;

/// <summary>One saved solution file in the solutions repo, as read from its header.</summary>
public sealed class SavedSolution
{
    /// <summary>Path inside the repo with forward slashes, e.g. "Codeforces/4A_Watermelon.cpp".</summary>
    public string RelPath { get; init; } = "";
    public string Name { get; init; } = "";
    public string Link { get; init; } = "";
    public string Key { get; init; } = "";
    public string Platform { get; init; } = "";
    public string Id { get; init; } = "";
    public string Difficulty { get; init; } = "";
    public string Level { get; init; } = "";
    public bool Starred { get; init; }
    /// <summary>#1 is the first problem solved; the same problem in two languages shares a number.</summary>
    public int Number { get; set; }
    public List<string> Topics { get; init; } = new();
    public string DateSolved { get; init; } = "";
    public string Notes { get; init; } = "";
    public string Language { get; init; } = "";
    public string Ext { get; init; } = "";
    public string FullPath { get; init; } = "";

    /// <summary>The problem's identity: its key, or its path when it has no link.</summary>
    public string ProblemIdentity => Key.Length > 0 ? Key : "path:" + RelPath.ToLowerInvariant();
}

/// <summary>Reads the solutions repo: every solution file's header (with a cache of unchanged files).</summary>
public static class SolutionRepo
{
    private sealed record CacheEntry(string Stamp, SavedSolution Item);
    private static readonly ConcurrentDictionary<string, CacheEntry> Cache = new(StringComparer.OrdinalIgnoreCase);

    private static readonly Regex SkipDirs = new(@"[\\/](\.git|Index)[\\/]", RegexOptions.IgnoreCase);

    /// <summary>All solution files in the repo (skips .git and Index), numbered.</summary>
    public static List<SavedSolution> GetAll(string repoPath)
    {
        var root = Path.GetFullPath(repoPath).TrimEnd('\\', '/');
        var list = new List<SavedSolution>();
        if (!Directory.Exists(root)) return list;
        IEnumerable<string> files;
        try { files = Directory.EnumerateFiles(root, "*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = 0 }); }
        catch { return list; }
        foreach (var path in files)
        {
            if (!Languages.IsSource(path) || SkipDirs.IsMatch(path.Substring(root.Length))) continue;
            FileInfo fi;
            try { fi = new FileInfo(path); } catch { continue; }
            var rel = path.Substring(root.Length).TrimStart('\\', '/').Replace('\\', '/');
            var stamp = $"{fi.LastWriteTimeUtc.Ticks}|{fi.Length}|{root}";
            if (Cache.TryGetValue(path, out var c) && c.Stamp == stamp) { list.Add(c.Item); continue; }
            string text;
            try { text = File.ReadAllText(path); } catch { continue; }
            var item = Read(text, rel, fi);
            Cache[path] = new CacheEntry(stamp, item);
            list.Add(item);
        }
        SetNumbers(list);
        return list;
    }

    private static SavedSolution Read(string text, string rel, FileInfo file)
    {
        var f = Header.Parse(text).Fields;
        var link = f.Get(Header.Link);
        var name = f.Get(Header.Name);
        if (name.Length == 0) name = Path.GetFileNameWithoutExtension(file.Name);
        var plat = f.Get(Header.Platform);
        if (plat.Length == 0) plat = rel.Split('/')[0];
        if (!rel.Contains('/')) plat = Platforms.Detect(link).Platform;
        var diff = f.Get(Header.Difficulty);
        var lvlText = f.Get(Header.Level);
        if (diff.Length == 0 && Levels.RatingOf(lvlText) > 0) diff = lvlText;
        var lang = Languages.Of(file.Extension);
        return new SavedSolution
        {
            RelPath = rel,
            Name = name,
            Link = link,
            Key = Platforms.ProblemKey(link),
            Platform = plat,
            Id = f.Get(Header.Id),
            Difficulty = diff,
            Level = Levels.Of(diff, lvlText),
            Starred = Levels.IsTruthy(f.Get(Header.Starred)),
            Topics = MetadataFetcher.MergeTopics(new[] { f.Get(Header.Topics) }),
            DateSolved = f.ContainsKey(Header.DateSolved) ? f.Get(Header.DateSolved) : file.LastWriteTime.ToString("yyyy-MM-dd"),   // no date in the header: the file date (a guess, so no time)
            Notes = f.Get(Header.Notes),
            Language = lang.Name,
            Ext = file.Extension.ToLowerInvariant(),
            FullPath = file.FullName,
        };
    }

    /// <summary>
    /// Numbers problems in the order they were first solved (#1 = first). The same problem in two
    /// languages shares one number. Ties (same date and time) go by path.
    /// </summary>
    public static void SetNumbers(IList<SavedSolution> solutions)
    {
        var first = new Dictionary<string, string>();
        foreach (var s in solutions)
        {
            var k = s.ProblemIdentity;
            var v = $"{SolveDate.SortText(s.DateSolved)}|{s.RelPath}";
            if (!first.TryGetValue(k, out var cur) || string.CompareOrdinal(v, cur) < 0) first[k] = v;
        }
        var order = new Dictionary<string, int>();
        int i = 0;
        foreach (var k in first.Keys.OrderBy(k => first[k], StringComparer.OrdinalIgnoreCase).ThenBy(k => k, StringComparer.Ordinal)) order[k] = ++i;
        foreach (var s in solutions) s.Number = order[s.ProblemIdentity];
    }

    /// <summary>Header numbers: total problems, solution files, problems in the last 7 days.</summary>
    public static (int Files, int Problems, int ThisWeek) Stats(string repoPath)
    {
        var all = GetAll(repoPath);
        var weekAgo = DateTime.Now.AddDays(-7).ToString("yyyy-MM-dd");
        var week = all.Where(s => string.CompareOrdinal(SolveDate.Day(s.DateSolved), weekAgo) >= 0).Select(s => s.ProblemIdentity).Distinct().Count();
        var problems = all.Select(s => s.ProblemIdentity).Distinct().Count();
        return (all.Count, problems, week);
    }

    /// <summary>Every saved solution of the same problem (same problem link), in any language.</summary>
    public static List<SavedSolution> SolvedBefore(string repoPath, string link)
    {
        var key = Platforms.ProblemKey(link);
        if (key.Length == 0) return new();
        return GetAll(repoPath).Where(s => s.Key == key).ToList();
    }

    /// <summary>Every topic used in the repo (lower case), most used first: for the topic picker and filters.</summary>
    public static List<(string Topic, int Count)> AllTopics(string repoPath) =>
        GetAll(repoPath).SelectMany(s => s.Topics.Select(t => t.ToLowerInvariant()).Distinct())
            .GroupBy(t => t).Select(g => (g.Key, g.Count()))
            .OrderByDescending(x => x.Item2).ThenBy(x => x.Key, StringComparer.Ordinal).ToList();

    private static readonly Regex VersionSuffix = new(@"_v\d+\.\w+$");

    /// <summary>
    /// The saved file to update for this problem: same problem link and same language (the link
    /// identifies the problem, so a renamed problem or another spelling of the link still finds it).
    /// Falls back to the same path. Returns the repo-relative path or null.
    /// </summary>
    public static string? FindExisting(string repoPath, SolutionInfo info)
    {
        var lang = Languages.Of(info.Ext.Length > 0 ? info.Ext : ".cpp");
        var same = SolvedBefore(repoPath, info.Link).Where(s => s.Language == lang.Name).OrderBy(s => s.RelPath, StringComparer.OrdinalIgnoreCase).ToList();
        if (same.Count > 0)
        {
            var exact = same.FirstOrDefault(s => s.RelPath == info.RelPath);
            if (exact is not null) return exact.RelPath;
            var notV = same.FirstOrDefault(s => !VersionSuffix.IsMatch(s.RelPath));
            if (notV is not null) return notV.RelPath;
            return same[0].RelPath;
        }
        if (info.RelPath.Length > 0 && File.Exists(Path.Combine(repoPath, info.RelPath))) return info.RelPath;
        return null;
    }
}
