using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CPSaver.Core;

/// <summary>
/// GitHub helpers. They use the sign-in Git Credential Manager already has (from your first
/// "git push"); the token is never shown or saved by this app.
/// </summary>
public static class GitHub
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };

    /// <summary>The GitHub token git has for github.com, or null.</summary>
    public static string? Token()
    {
        var r = Git.Run(Path.GetTempPath(), new[] { "credential", "fill" }, "protocol=https\nhost=github.com\n\n", 60_000);
        var line = r.Output.Split('\n').FirstOrDefault(l => l.StartsWith("password=", StringComparison.Ordinal));
        return line?["password=".Length..].Trim();
    }

    private static HttpRequestMessage Request(HttpMethod m, string url, string token, object? body = null)
    {
        var req = new HttpRequestMessage(m, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("token", token);
        req.Headers.UserAgent.ParseAdd("CPSolutionSaver");
        req.Headers.Accept.ParseAdd("application/vnd.github+json");
        if (body is not null) req.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
        return req;
    }

    /// <summary>Creates a GitHub repo for the signed-in user (or finds it) and returns its clone URL.</summary>
    public static async Task<string> CreateRepoAsync(string name, string description = "", bool isPrivate = false, bool empty = false)
    {
        var token = Token() ?? throw new InvalidOperationException("Could not get your GitHub sign-in from Git. Run any git push once to sign in, then try again.");
        using var me = await Http.SendAsync(Request(HttpMethod.Get, "https://api.github.com/user", token));
        me.EnsureSuccessStatusCode();
        using var meDoc = JsonDocument.Parse(await me.Content.ReadAsStringAsync());
        var login = meDoc.RootElement.GetProperty("login").GetString();
        using (var ex = await Http.SendAsync(Request(HttpMethod.Get, $"https://api.github.com/repos/{login}/{name}", token)))
        {
            if (ex.IsSuccessStatusCode)
            {
                using var d = JsonDocument.Parse(await ex.Content.ReadAsStringAsync());
                return d.RootElement.GetProperty("clone_url").GetString()!;
            }
        }
        using var cr = await Http.SendAsync(Request(HttpMethod.Post, "https://api.github.com/user/repos", token,
            new { name, description, @private = isPrivate, auto_init = !empty }));
        var text = await cr.Content.ReadAsStringAsync();
        if (!cr.IsSuccessStatusCode) throw new InvalidOperationException($"GitHub refused to create the repo: {(int)cr.StatusCode} {text}");
        using var doc = JsonDocument.Parse(text);
        return doc.RootElement.GetProperty("clone_url").GetString()!;
    }

    /// <summary>
    /// Links a local solutions repo to a GitHub repo (remote "origin") and uploads what is saved so far.
    /// Returns true when something was uploaded. The GitHub repo should be empty.
    /// </summary>
    public static bool Connect(string repoPath, string url)
    {
        if (Git.RepoFolderKind(repoPath) != RepoKind.Repo) throw new InvalidOperationException($"'{repoPath}' is not a git repo.");
        url = url.Trim();
        if (!Regex.IsMatch(url, @"^(https://|http://|git@|ssh://|file://|[A-Za-z]:[\\/]|\\\\|/)"))
            throw new ArgumentException("Paste the repo link, like https://github.com/you/Problem-Solving-Solutions");
        var has = Git.Run(repoPath, "remote", "get-url", "origin").Ok;
        var r = has ? Git.Run(repoPath, "remote", "set-url", "origin", url) : Git.Run(repoPath, "remote", "add", "origin", url);
        if (!r.Ok) throw new InvalidOperationException("Could not set the GitHub link: " + r.Output);
        if (!Git.Run(repoPath, "rev-parse", "--verify", "-q", "HEAD").Ok) return false;   // nothing saved yet
        var p = Git.Run(repoPath, "push", "-u", "origin", "HEAD");
        if (!p.Ok)
            throw new InvalidOperationException("Linked, but the upload failed. If the GitHub repo is not empty (for example it has a README), create a new empty one instead.\n\n" + p.Output);
        return true;
    }

    /// <summary>Clones a GitHub repo into a folder (for "Clone a GitHub repo..." in Settings).</summary>
    public static GitResult Clone(string url, string folder) =>
        Git.Run(Path.GetDirectoryName(Path.GetFullPath(folder)) ?? ".", "clone", url.Trim(), Path.GetFullPath(folder));
}
