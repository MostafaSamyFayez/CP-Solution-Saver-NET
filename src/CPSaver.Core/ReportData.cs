using System.Globalization;

namespace CPSaver.Core;

/// <summary>One problem in the analytics (the same problem saved in two languages counts once).</summary>
public sealed class ReportProblem
{
    public int Number { get; init; }
    public string Name { get; init; } = "";
    public string Link { get; init; } = "";
    public string Platform { get; init; } = "";
    public string Difficulty { get; init; } = "";
    public int Rating { get; init; }
    public string Level { get; init; } = "";
    public List<string> Topics { get; init; } = new();
    public DateTime? Date { get; init; }
    public string DateText { get; init; } = "";
    public bool Starred { get; init; }
    public List<string> Languages { get; init; } = new();
    public string RelPath { get; init; } = "";
}

/// <summary>Everything the analytics page shows, read from the solution headers (so all problems saved so far count).</summary>
public sealed class ReportData
{
    public DateTime Today { get; init; }
    public int Files { get; init; }
    public int Total { get; init; }
    public int Week { get; init; }
    public int Month { get; init; }
    public int ActiveDays { get; init; }
    public int CurrentStreak { get; init; }
    public int LongestStreak { get; init; }
    public List<ReportProblem> Problems { get; init; } = new();
    /// <summary>"yyyy-MM-dd" -> problems first solved that day.</summary>
    public Dictionary<string, int> PerDay { get; init; } = new();
    /// <summary>Solution files per language, most first.</summary>
    public List<(string Label, int Value)> Languages { get; init; } = new();

    public static ReportData Build(string repoPath, DateTime? today = null)
    {
        var day = (today ?? DateTime.Today).Date;
        var all = SolutionRepo.GetAll(repoPath);
        var problems = new List<ReportProblem>();
        foreach (var g in all.GroupBy(s => s.Number).OrderBy(g => g.Key))
        {
            var items = g.OrderBy(s => s.DateSolved, StringComparer.Ordinal).ThenBy(s => s.RelPath, StringComparer.Ordinal).ToList();
            var p = items[0];
            var ok = DateTime.TryParseExact(p.DateSolved, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d);
            problems.Add(new ReportProblem
            {
                Number = g.Key, Name = p.Name, Link = p.Link, Platform = p.Platform, Difficulty = p.Difficulty,
                Rating = Levels.RatingOf(p.Difficulty),
                Level = items.Select(s => s.Level).FirstOrDefault(l => l.Length > 0) ?? "",
                Topics = items.SelectMany(s => s.Topics).Select(t => t.ToLowerInvariant()).Distinct().ToList(),
                Date = ok ? d.Date : null, DateText = p.DateSolved,
                Starred = items.Any(s => s.Starred),
                Languages = items.Select(s => s.Language).Distinct().ToList(),
                RelPath = p.RelPath,
            });
        }
        var dated = problems.Where(p => p.Date.HasValue).ToList();
        var perDay = new Dictionary<string, int>();
        foreach (var p in dated) { var k = p.Date!.Value.ToString("yyyy-MM-dd"); perDay[k] = perDay.GetValueOrDefault(k) + 1; }
        // streaks: days in a row with at least one problem (today may still be empty)
        int cur = 0; var dd = day;
        if (!perDay.ContainsKey(dd.ToString("yyyy-MM-dd"))) dd = dd.AddDays(-1);
        while (perDay.ContainsKey(dd.ToString("yyyy-MM-dd"))) { cur++; dd = dd.AddDays(-1); }
        int best = 0, run = 0; DateTime? prev = null;
        foreach (var k in perDay.Keys.OrderBy(k => k, StringComparer.Ordinal))
        {
            var x = DateTime.ParseExact(k, "yyyy-MM-dd", CultureInfo.InvariantCulture);
            run = prev.HasValue && (x - prev.Value).TotalDays == 1 ? run + 1 : 1;
            best = Math.Max(best, run);
            prev = x;
        }
        var monthStart = new DateTime(day.Year, day.Month, 1);
        return new ReportData
        {
            Today = day, Files = all.Count, Problems = problems, PerDay = perDay, Total = problems.Count,
            Week = dated.Count(p => p.Date > day.AddDays(-7)),
            Month = dated.Count(p => p.Date >= monthStart),
            ActiveDays = perDay.Count, CurrentStreak = cur, LongestStreak = best,
            Languages = all.GroupBy(s => s.Language).OrderByDescending(g => g.Count()).Select(g => (g.Key, g.Count())).ToList(),
        };
    }
}
