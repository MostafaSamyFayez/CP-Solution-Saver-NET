using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CPSaver.Core;

/// <summary>What the online lookup found. Never thrown: Ok=false and Message on failure.</summary>
public sealed class ProblemMetadata
{
    public bool Ok { get; set; }
    public string Name { get; set; } = "";
    public string Id { get; set; } = "";
    public string Difficulty { get; set; } = "";
    public List<string> Topics { get; set; } = new();
    public string Message { get; set; } = "";
}

/// <summary>
/// Looks a problem up online from its link: name, id, difficulty and topics.
/// Codeforces (API, problem list cached for a day), LeetCode (GraphQL), AtCoder/CSES/others (page title).
/// </summary>
public static class MetadataFetcher
{
    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var c = new HttpClient(new HttpClientHandler { AutomaticDecompression = DecompressionMethods.All }) { Timeout = Timeout.InfiniteTimeSpan };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 CPSolutionSaver");
        return c;
    }

    /// <summary>Looks the problem up (one retry when the site times out).</summary>
    public static async Task<ProblemMetadata> FetchAsync(string? link, int timeoutSec = 12, CancellationToken ct = default)
    {
        var r = await FetchOnceAsync(link, timeoutSec, ct).ConfigureAwait(false);
        if (!r.Ok && Regex.IsMatch(r.Message, "timed out|timeout|unable to connect|underlying connection|canceled", RegexOptions.IgnoreCase) && !ct.IsCancellationRequested)
        {
            await Task.Delay(500, ct).ConfigureAwait(false);
            r = await FetchOnceAsync(link, timeoutSec + 8, ct).ConfigureAwait(false);
        }
        return r;
    }

    public static ProblemMetadata Fetch(string? link, int timeoutSec = 12) => FetchAsync(link, timeoutSec).GetAwaiter().GetResult();

    private static async Task<ProblemMetadata> FetchOnceAsync(string? link, int timeoutSec, CancellationToken ct)
    {
        var res = new ProblemMetadata();
        if (string.IsNullOrWhiteSpace(link)) { res.Message = "No link."; return res; }
        var info = Platforms.Detect(link);
        try
        {
            switch (info.Platform)
            {
                case "Codeforces":
                {
                    if (info.ContestId == "") throw new InvalidOperationException("Could not read contest/problem from the link.");
                    var p = await CodeforcesProblemAsync(info.ContestId, info.Index, timeoutSec, ct).ConfigureAwait(false);
                    res.Name = p.Name;
                    res.Id = info.Id;
                    res.Difficulty = p.Rating;
                    res.Topics = p.Tags.Where(t => t.Length > 0 && !t.StartsWith('*')).ToList();
                    break;
                }
                case "LeetCode":
                {
                    var body = JsonSerializer.Serialize(new
                    {
                        query = "query q($titleSlug: String!) { question(titleSlug: $titleSlug) { questionFrontendId title difficulty topicTags { name } } }",
                        variables = new { titleSlug = info.Slug },
                    });
                    using var req = new HttpRequestMessage(HttpMethod.Post, "https://leetcode.com/graphql") { Content = new StringContent(body, Encoding.UTF8, "application/json") };
                    req.Headers.Referrer = new Uri($"https://leetcode.com/problems/{info.Slug}/");
                    using var doc = JsonDocument.Parse(await SendAsync(req, timeoutSec, ct).ConfigureAwait(false));
                    if (!doc.RootElement.TryGetProperty("data", out var data) || !data.TryGetProperty("question", out var q) || q.ValueKind != JsonValueKind.Object)
                        throw new InvalidOperationException("LeetCode did not return this problem.");
                    res.Name = q.GetProperty("title").GetString() ?? "";
                    res.Id = int.TryParse(q.GetProperty("questionFrontendId").GetString(), out var fid) ? fid.ToString("D4") : "";
                    res.Difficulty = q.GetProperty("difficulty").GetString() ?? "";
                    if (q.TryGetProperty("topicTags", out var tags) && tags.ValueKind == JsonValueKind.Array)
                        res.Topics = tags.EnumerateArray().Select(t => (t.GetProperty("name").GetString() ?? "").ToLowerInvariant()).Where(t => t.Length > 0).ToList();
                    break;
                }
                case "AtCoder":
                {
                    var t = await PageTitleAsync(link.Split('?')[0] + "?lang=en", timeoutSec, ct).ConfigureAwait(false);
                    // "A - Product" (sometimes followed by " - AtCoder ...")
                    t = Regex.Replace(t, @"\s*-\s*AtCoder.*$", "", RegexOptions.IgnoreCase);
                    res.Name = Regex.Replace(t, @"^[A-Za-z0-9]+\s*-\s*", "").Trim();
                    res.Id = info.Id;
                    break;
                }
                case "CSES":
                {
                    var t = await PageTitleAsync(link, Math.Max(timeoutSec, 15), ct).ConfigureAwait(false);
                    res.Name = Regex.Replace(t, @"^CSES\s*-\s*", "", RegexOptions.IgnoreCase).Trim();
                    res.Id = info.Id;
                    break;
                }
                default:
                {
                    var t = await PageTitleAsync(link, timeoutSec, ct).ConfigureAwait(false);
                    res.Name = Regex.Split(t, @"\s+[\|\-]\s+")[0].Trim();
                    res.Id = info.Id;
                    break;
                }
            }
            res.Ok = res.Name.Length > 0;
            res.Message = res.Ok ? $"Fetched from {info.Platform}." : "No problem name found online.";
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            res.Message = "Online lookup failed: " + Describe(ex);
        }
        return res;
    }

    private static string Describe(Exception ex) => ex switch
    {
        TaskCanceledException => "The site timed out.",
        HttpRequestException h when h.StatusCode is not null => $"{(int)h.StatusCode} {h.StatusCode}",
        _ => ex.Message,
    };

    private static async Task<string> SendAsync(HttpRequestMessage req, int timeoutSec, CancellationToken ct)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromSeconds(timeoutSec));
        using var resp = await Http.SendAsync(req, cts.Token).ConfigureAwait(false);
        var text = await resp.Content.ReadAsStringAsync(cts.Token).ConfigureAwait(false);
        if (!resp.IsSuccessStatusCode)
        {
            var detail = text.Length > 200 ? text[..200] : text;
            try { using var d = JsonDocument.Parse(text); if (d.RootElement.TryGetProperty("comment", out var c)) detail = c.GetString() ?? detail; } catch { }
            throw new HttpRequestException($"{(int)resp.StatusCode} {resp.ReasonPhrase} {detail}".Trim(), null, resp.StatusCode);
        }
        return text;
    }

    private static Task<string> GetAsync(string url, int timeoutSec, CancellationToken ct) =>
        SendAsync(new HttpRequestMessage(HttpMethod.Get, url), timeoutSec, ct);

    /// <summary>The page's &lt;title&gt;.</summary>
    public static async Task<string> PageTitleAsync(string url, int timeoutSec = 8, CancellationToken ct = default)
    {
        var html = await GetAsync(url, timeoutSec, ct).ConfigureAwait(false);
        var m = Regex.Match(html, "<title[^>]*>(.*?)</title>", RegexOptions.Singleline | RegexOptions.IgnoreCase);
        return m.Success ? Regex.Replace(WebUtility.HtmlDecode(m.Groups[1].Value).Trim(), @"\s+", " ") : "";
    }

    private sealed record CfProblem(string Name, string Rating, List<string> Tags);

    /// <summary>
    /// A Codeforces problem: the full problem list first (cached for a day as a small TSV), then the
    /// contest's standings (needed for problems that are not in the problemset, e.g. gym).
    /// </summary>
    private static async Task<CfProblem> CodeforcesProblemAsync(string contestId, string index, int timeoutSec, CancellationToken ct)
    {
        var errors = new List<string>();
        CfProblem? Find(IEnumerable<string> lines)
        {
            foreach (var ln in lines)
            {
                var c = ln.Split('\t');
                if (c.Length >= 5 && c[0] == contestId && c[1] == index)
                    return new CfProblem(c[2], c[3], c[4].Split(';', StringSplitOptions.RemoveEmptyEntries).ToList());
            }
            return null;
        }
        if (long.TryParse(contestId, out var cid) && cid < 100000)
        {
            try
            {
                var cache = AppPaths.CodeforcesCache;
                CfProblem? p = null;
                if (File.Exists(cache) && (DateTime.Now - File.GetLastWriteTime(cache)).TotalHours < 24) p = Find(File.ReadAllLines(cache));
                if (p is null)
                {
                    var json = await GetAsync("https://codeforces.com/api/problemset.problems", Math.Max(timeoutSec, 25), ct).ConfigureAwait(false);
                    using var doc = JsonDocument.Parse(json);
                    if (doc.RootElement.GetProperty("status").GetString() != "OK")
                        throw new InvalidOperationException(doc.RootElement.TryGetProperty("comment", out var cm) ? cm.GetString() : "API error");
                    var sb = new StringBuilder();
                    foreach (var q in doc.RootElement.GetProperty("result").GetProperty("problems").EnumerateArray())
                    {
                        var nm = Regex.Replace(q.GetProperty("name").GetString() ?? "", "[\t\r\n]", " ");
                        var rating = q.TryGetProperty("rating", out var rt) ? rt.ToString() : "";
                        var tags = q.TryGetProperty("tags", out var tg) ? string.Join(";", tg.EnumerateArray().Select(x => x.GetString())) : "";
                        sb.Append(q.GetProperty("contestId").ToString()).Append('\t').Append(q.GetProperty("index").GetString()).Append('\t')
                          .Append(nm).Append('\t').Append(rating).Append('\t').Append(tags).Append('\n');
                    }
                    TextFile.Write(cache, sb.ToString());
                    p = Find(sb.ToString().Split('\n'));
                }
                if (p is not null) return p;
                errors.Add("not in the problemset list");
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested) { errors.Add("problemset: " + Describe(ex)); }
        }
        try
        {
            var json = await GetAsync($"https://codeforces.com/api/contest.standings?contestId={contestId}&from=1&count=1", timeoutSec, ct).ConfigureAwait(false);
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.GetProperty("status").GetString() != "OK")
                throw new InvalidOperationException(doc.RootElement.TryGetProperty("comment", out var cm) ? cm.GetString() : "API error");
            foreach (var q in doc.RootElement.GetProperty("result").GetProperty("problems").EnumerateArray())
            {
                if (q.GetProperty("index").GetString() != index) continue;
                var rating = q.TryGetProperty("rating", out var rt) ? rt.ToString() : "";
                var tags = q.TryGetProperty("tags", out var tg) ? tg.EnumerateArray().Select(x => x.GetString() ?? "").ToList() : new List<string>();
                return new CfProblem(q.GetProperty("name").GetString() ?? "", rating, tags);
            }
            errors.Add($"problem {index} not in contest {contestId}");
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested) { errors.Add("standings: " + Describe(ex)); }
        throw new InvalidOperationException("Codeforces lookup failed (" + string.Join("; ", errors) + ")");
    }

    /// <summary>Union of topic lists, case-insensitive, keeping the first spelling. "a, b; c" strings are split.</summary>
    public static List<string> MergeTopics(params IEnumerable<string?>?[] lists)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var outList = new List<string>();
        foreach (var list in lists)
        {
            if (list is null) continue;
            foreach (var t in list)
            {
                if (t is null) continue;
                foreach (var piece in t.Split(',', ';'))
                {
                    var x = piece.Trim();
                    if (x.Length > 0 && seen.Add(x)) outList.Add(x);
                }
            }
        }
        return outList;
    }
}
