using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace CPSaver.Core;

/// <summary>Result of a git command: exit code and combined output (trimmed).</summary>
public sealed record GitResult(int Code, string Output)
{
    public bool Ok => Code == 0;
}

/// <summary>What a solutions folder is.</summary>
public enum RepoKind
{
    /// <summary>No folder chosen.</summary>
    None,
    /// <summary>A git repository.</summary>
    Repo,
    /// <summary>Empty or missing: becomes a new repo on the first save.</summary>
    Empty,
    /// <summary>A folder with files that is not a git repo.</summary>
    Files,
}

/// <summary>Runs git.exe (the user's own git, so their GitHub sign-in is used for push).</summary>
public static class Git
{
    /// <summary>git executable (override for tests).</summary>
    public static string Executable { get; set; } = "git";

    /// <summary>Runs git in <paramref name="dir"/>. Never throws.</summary>
    public static GitResult Run(string dir, params string[] args) => Run(dir, (IEnumerable<string>)args);

    public static GitResult Run(string dir, IEnumerable<string> args, string? stdin = null, int timeoutMs = 300_000)
    {
        try
        {
            var psi = new ProcessStartInfo(Executable)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                RedirectStandardInput = stdin is not null,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
            };
            psi.ArgumentList.Add("-C");
            psi.ArgumentList.Add(string.IsNullOrEmpty(dir) ? "." : dir);
            foreach (var a in args) psi.ArgumentList.Add(a);
            psi.Environment["GIT_TERMINAL_PROMPT"] = "0";   // never wait for a password prompt in a hidden window
            using var p = Process.Start(psi)!;
            var output = new StringBuilder();
            var lockObj = new object();
            p.OutputDataReceived += (_, e) => { if (e.Data is not null) lock (lockObj) output.AppendLine(e.Data); };
            p.ErrorDataReceived += (_, e) => { if (e.Data is not null) lock (lockObj) output.AppendLine(e.Data); };
            p.BeginOutputReadLine();
            p.BeginErrorReadLine();
            if (stdin is not null) { p.StandardInput.Write(stdin); p.StandardInput.Close(); }
            if (!p.WaitForExit(timeoutMs)) { try { p.Kill(true); } catch { } return new GitResult(1, "git timed out."); }
            p.WaitForExit();
            return new GitResult(p.ExitCode, output.ToString().Replace("\r\n", "\n").Trim());
        }
        catch (Exception ex)
        {
            return new GitResult(1, ex.Message);
        }
    }

    public static bool IsAvailable()
    {
        var r = Run(Path.GetTempPath(), "--version");
        return r.Ok && r.Output.StartsWith("git version", StringComparison.OrdinalIgnoreCase);
    }

    public static string Version()
    {
        var r = Run(Path.GetTempPath(), "--version");
        return r.Ok ? r.Output : "";
    }

    /// <summary>The name and email git records with a commit in this folder.</summary>
    public static (string Name, string Email, bool Ok) Identity(string? repoPath = null)
    {
        var dir = !string.IsNullOrEmpty(repoPath) && Directory.Exists(repoPath) ? repoPath : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var n = Run(dir, "config", "user.name").Output.Trim();
        var e = Run(dir, "config", "user.email").Output.Trim();
        // a failing "git config" prints nothing; anything with "fatal" is not a name
        if (n.StartsWith("fatal", StringComparison.OrdinalIgnoreCase)) n = "";
        if (e.StartsWith("fatal", StringComparison.OrdinalIgnoreCase)) e = "";
        return (n, e, n.Length > 0 && e.Length > 0);
    }

    /// <summary>Saves the name and email for git on this PC (git config --global).</summary>
    public static void SetIdentity(string name, string email)
    {
        name = (name ?? "").Trim(); email = (email ?? "").Trim();
        if (name.Length == 0) throw new ArgumentException("Enter your name.");
        if (!Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+$")) throw new ArgumentException("Enter a valid email address (like you@example.com).");
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        foreach (var (k, v) in new[] { ("user.name", name), ("user.email", email) })
        {
            var r = Run(home, "config", "--global", k, v);
            if (!r.Ok) throw new InvalidOperationException("git config failed: " + r.Output);
        }
    }

    public static RepoKind RepoFolderKind(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return RepoKind.None;
        if (Directory.Exists(Path.Combine(path, ".git")) || File.Exists(Path.Combine(path, ".git"))) return RepoKind.Repo;
        if (!Directory.Exists(path)) return RepoKind.Empty;
        return Directory.EnumerateFileSystemEntries(path).Any() ? RepoKind.Files : RepoKind.Empty;
    }

    /// <summary>Makes a folder a new local git repo (branch "main"). Files already in it are kept.</summary>
    public static string InitRepo(string path)
    {
        if (!IsAvailable()) throw new InvalidOperationException("Git is not installed. Install it from https://git-scm.com/download/win and try again.");
        Directory.CreateDirectory(path);
        var full = Path.GetFullPath(path);
        if (RepoFolderKind(full) == RepoKind.Repo) return full;
        var r = Run(full, "init", "-q");
        if (!r.Ok) throw new InvalidOperationException("git init failed: " + r.Output);
        Run(full, "symbolic-ref", "HEAD", "refs/heads/main");   // works on every git version, before the first commit
        return full;
    }

    public static bool HasRemote(string repo) => Regex.IsMatch(Run(repo, "remote").Output, @"\S");

    public static bool HasUpstream(string repo) => Run(repo, "rev-parse", "--abbrev-ref", "--symbolic-full-name", "@{u}").Ok;

    /// <summary>
    /// Commits on this branch that are not on GitHub yet (as far as git knows from the last pull or
    /// push): for example a save whose push failed. 0 when there are no commits at all.
    /// </summary>
    public static int UnpushedCommits(string repo)
    {
        if (!Run(repo, "rev-parse", "--verify", "-q", "HEAD").Ok) return 0;
        var r = Run(repo, "rev-list", "--count", "HEAD", "--not", "--remotes");
        return r.Ok && int.TryParse(r.Output.Trim(), out var n) ? n : 0;
    }

    /// <summary>The GitHub (or other) web address of the repo, or null when it has no web remote.</summary>
    public static string? RepoWebUrl(string repo)
    {
        var r = Run(repo, "remote", "get-url", "origin");
        if (!r.Ok || r.Output.Length == 0) return null;
        var u = Regex.Replace(r.Output.Trim(), @"\.git$", "");
        var m = Regex.Match(u, "^git@([^:]+):(.+)$");
        if (m.Success) u = $"https://{m.Groups[1].Value}/{m.Groups[2].Value}";
        if (!Regex.IsMatch(u, "^https?://")) return null;           // a local folder remote has no web page
        return Regex.Replace(u, "^(https?://)[^/@]+@", "$1");       // drop a user name in the URL
    }

    /// <summary>The web page of a file in the solutions repo (current branch).</summary>
    public static string? FileWebUrl(string repo, string relPath)
    {
        var b = RepoWebUrl(repo);
        if (b is null) return null;
        var branch = Run(repo, "rev-parse", "--abbrev-ref", "HEAD").Output;
        if (branch.Length == 0 || branch == "HEAD" || branch.Contains(' ')) branch = "main";
        var path = string.Join("/", relPath.Replace('\\', '/').Split('/').Select(Uri.EscapeDataString));
        return $"{b}/blob/{branch}/{path}";
    }
}
