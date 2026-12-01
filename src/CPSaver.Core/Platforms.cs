using System.Text.RegularExpressions;

namespace CPSaver.Core;

/// <summary>What a problem link says: the judge and the problem's id on it.</summary>
public sealed class PlatformInfo
{
    public string Platform { get; set; } = "Other";
    public string Id { get; set; } = "";
    public string Slug { get; set; } = "";
    public string ContestId { get; set; } = "";
    public string Index { get; set; } = "";
}

public static class Platforms
{
    public static readonly string[] Known =
        { "Codeforces", "AtCoder", "LeetCode", "CSES", "CodeChef", "SPOJ", "Kattis", "HackerRank", "VJudge", "UVa", "Eolymp", "Other" };

    private const RegexOptions I = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    /// <summary>Detects the platform and problem id from a problem URL.</summary>
    public static PlatformInfo Detect(string? link)
    {
        var r = new PlatformInfo();
        if (string.IsNullOrWhiteSpace(link)) return r;
        var l = link.Trim();

        var m = Regex.Match(l, @"codeforces\.com/(?:contest|gym)/(\d+)/problem/([A-Za-z0-9]+)", I);
        if (!m.Success) m = Regex.Match(l, @"codeforces\.com/problemset/problem/(\d+)/([A-Za-z0-9]+)", I);
        if (m.Success)
        {
            r.Platform = "Codeforces"; r.ContestId = m.Groups[1].Value; r.Index = m.Groups[2].Value.ToUpperInvariant(); r.Id = r.ContestId + r.Index;
            return r;
        }
        if (Regex.IsMatch(l, @"codeforces\.com", I)) { r.Platform = "Codeforces"; return r; }

        m = Regex.Match(l, @"leetcode\.(?:com|cn)/problems/([\w-]+)", I);
        if (m.Success) { r.Platform = "LeetCode"; r.Slug = m.Groups[1].Value.ToLowerInvariant(); return r; }

        m = Regex.Match(l, @"atcoder\.jp/contests/([\w-]+)/tasks/([\w-]+)", I);
        if (m.Success) { r.Platform = "AtCoder"; r.ContestId = m.Groups[1].Value; r.Id = m.Groups[2].Value; return r; }

        m = Regex.Match(l, @"cses\.fi/(?:problemset|alon)/task/(\d+)", I);
        if (m.Success) { r.Platform = "CSES"; r.Id = m.Groups[1].Value; return r; }

        m = Regex.Match(l, @"spoj\.com/problems/([\w-]+)", I);
        if (m.Success) { r.Platform = "SPOJ"; r.Id = m.Groups[1].Value.ToUpperInvariant(); return r; }

        m = Regex.Match(l, @"codechef\.com/(?:[\w-]+/)?problems/([\w-]+)", I);
        if (m.Success) { r.Platform = "CodeChef"; r.Id = m.Groups[1].Value.ToUpperInvariant(); return r; }

        m = Regex.Match(l, @"open\.kattis\.com/(?:contests/\w+/)?problems/([\w-]+)", I);
        if (m.Success) { r.Platform = "Kattis"; r.Id = m.Groups[1].Value; return r; }

        m = Regex.Match(l, @"hackerrank\.com/(?:challenges|contests/[\w-]+/challenges)/([\w-]+)", I);
        if (m.Success) { r.Platform = "HackerRank"; r.Slug = m.Groups[1].Value; return r; }

        m = Regex.Match(l, @"vjudge\.net/problem/([\w-]+)", I);
        if (m.Success) { r.Platform = "VJudge"; r.Id = m.Groups[1].Value; return r; }
        if (Regex.IsMatch(l, @"vjudge\.net", I)) { r.Platform = "VJudge"; return r; }

        if (Regex.IsMatch(l, @"onlinejudge\.org|uva\.onlinejudge", I)) { r.Platform = "UVa"; return r; }
        m = Regex.Match(l, @"eolymp\.com/\w+/problems/(\d+)", I);
        if (m.Success) { r.Platform = "Eolymp"; r.Id = m.Groups[1].Value; return r; }
        return r;
    }

    /// <summary>
    /// A stable identity for a problem, from its link: different spellings of the same problem give
    /// the same key (codeforces.com/contest/4/problem/A and codeforces.com/problemset/problem/4/A -> "codeforces:4A").
    /// </summary>
    public static string ProblemKey(string? link)
    {
        if (string.IsNullOrWhiteSpace(link)) return "";
        var pi = Detect(link);
        switch (pi.Platform)
        {
            case "Codeforces" when pi.Id != "": return "codeforces:" + pi.Id.ToUpperInvariant();
            case "LeetCode" when pi.Slug != "": return "leetcode:" + pi.Slug;
            case "AtCoder" when pi.Id != "": return "atcoder:" + pi.Id.ToLowerInvariant();
            case "CSES" when pi.Id != "": return "cses:" + pi.Id;
            case "SPOJ" when pi.Id != "": return "spoj:" + pi.Id;
            case "CodeChef" when pi.Id != "": return "codechef:" + pi.Id;
            case "Kattis" when pi.Id != "": return "kattis:" + pi.Id.ToLowerInvariant();
            case "HackerRank" when pi.Slug != "": return "hackerrank:" + pi.Slug.ToLowerInvariant();
            case "VJudge" when pi.Id != "": return "vjudge:" + pi.Id.ToLowerInvariant();
        }
        var u = Regex.Replace(Regex.Replace(link.Trim(), "[#?].*$", ""), "^https?://(www\\.)?", "", I);
        u = Regex.Replace(u, "/+(description|problem|submissions|editorial)?/*$", "", I);
        return "url:" + u.TrimEnd('/').ToLowerInvariant();
    }
}
