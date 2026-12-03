namespace CPSaver.Core;

/// <summary>Result of saving a solution.</summary>
public sealed class SaveResult
{
    public bool Success { get; set; }
    public string RelPath { get; set; } = "";
    /// <summary>True when an earlier save of the same problem (same language) was updated.</summary>
    public bool IsUpdate { get; set; }
    /// <summary>The commit subject, or "" when nothing changed.</summary>
    public string Commit { get; set; } = "";
    public bool Pushed { get; set; }
    /// <summary>Earlier commits (e.g. saves whose push failed) that went up with this push.</summary>
    public int PushedEarlier { get; set; }
    /// <summary>True when push was on but the repo is not connected to GitHub.</summary>
    public bool NoRemote { get; set; }
    public List<string> Log { get; } = new();
    /// <summary>The last "ERROR: ..." line, or "".</summary>
    public string Error => Log.LastOrDefault(l => l.StartsWith("ERROR", StringComparison.Ordinal)) ?? "";
}

public sealed class SaveOptions
{
    public bool Push { get; set; } = true;
    public bool UpdateIndexes { get; set; } = true;
    /// <summary>Keep the earlier solution and save this one as "_v2" instead of updating it.</summary>
    public bool KeepBoth { get; set; }
    /// <summary>Called with each log line as it happens (for the window's log).</summary>
    public Action<string>? Log { get; set; }
}

/// <summary>Saving: writes the solution into the repo, updates the indexes, commits and pushes.</summary>
public static class Saver
{
    public static SaveResult Save(SolutionInfo info, string repoPath, SaveOptions? options = null)
    {
        options ??= new SaveOptions();
        var result = new SaveResult();
        void Emit(string m) { result.Log.Add(m); options.Log?.Invoke(m); }

        if (info.Link.Length == 0) { Emit("ERROR: The problem link is required. It identifies the problem, so the same problem is never saved twice."); return result; }
        if (info.Name.Length == 0) { Emit("ERROR: The problem name is empty."); return result; }
        if (!Git.IsAvailable()) { Emit("ERROR: git is not installed or not on PATH."); return result; }
        var kind = Git.RepoFolderKind(repoPath);
        if (kind == RepoKind.Empty)
        {
            try { repoPath = Git.InitRepo(repoPath); Emit($"Created a new local git repo in {repoPath}"); }
            catch (Exception ex) { Emit("ERROR: " + ex.Message); return result; }
        }
        else if (kind != RepoKind.Repo)
        {
            Emit($"ERROR: '{repoPath}' is not a git repository (and not empty). Choose an empty folder or your repo in Settings.");
            return result;
        }
        // git needs a name + email for every commit (even offline); say so clearly instead of a git error
        if (!Git.Identity(repoPath).Ok)
        {
            Emit("ERROR: Git does not know your name and email yet (it records them with every save, even without GitHub). " +
                 "Open Command Prompt and run:\n  git config --global user.name \"Your Name\"\n  git config --global user.email \"you@example.com\"\nthen save again.");
            return result;
        }

        if (info.Platform.Length == 0) info.Platform = Platforms.Detect(info.Link).Platform;
        info.UpdatePath();
        var hasUpstream = Git.HasUpstream(repoPath);

        // 1. get the latest from GitHub first, so the push is not rejected
        bool offline = false;
        if (options.Push && hasUpstream)
        {
            Emit("Pulling latest changes...");
            var pull = Git.Run(repoPath, "pull", "--rebase", "--autostash");
            for (int i = 0; !pull.Ok && IsConnectionProblem(pull.Output) && i < RetryDelays.Length; i++)
            {
                Emit($"Could not reach GitHub; trying again in {RetryDelays[i].TotalSeconds:0} s...");
                Thread.Sleep(RetryDelays[i]);
                pull = Git.Run(repoPath, "pull", "--rebase", "--autostash");
            }
            if (!pull.Ok && IsConnectionProblem(pull.Output))
            {
                // no connection: still save and commit on this PC; the commit goes up with a later save
                offline = true;
                Emit("WARNING: Could not reach GitHub to pull; saving on this PC first:\n" + pull.Output);
            }
            else if (!pull.Ok) { Emit("ERROR: git pull failed:\n" + pull.Output); return result; }
        }

        // 2. choose the path (update the existing file for the same problem)
        var existing = SolutionRepo.FindExisting(repoPath, info);
        var rel = info.RelPath;
        if (existing is not null)
        {
            if (options.KeepBoth)
            {
                var dir = Path.GetDirectoryName(existing)!.Replace('\\', '/');
                var b = Path.GetFileNameWithoutExtension(existing);
                var ext = Path.GetExtension(existing);
                int i = 2;
                while (File.Exists(Path.Combine(repoPath, $"{dir}/{b}_v{i}{ext}"))) i++;
                rel = $"{dir}/{b}_v{i}{ext}".TrimStart('/');
                Emit($"Already saved before; keeping both -> {rel}");
            }
            else
            {
                rel = existing;
                result.IsUpdate = true;
                Emit($"Already saved before; updating {rel}");
                // Same problem saved before: keep the date it was first solved (unless a date was written
                // in the header) and the link as first written, so re-saving the same code - another day,
                // or with another spelling of the link - is not a change.
                try
                {
                    var old = Header.Parse(TextFile.Read(Path.Combine(repoPath, existing))).Fields;
                    if (info.DateAuto && old.Get(Header.DateSolved).Length > 0) info.DateSolved = old.Get(Header.DateSolved);
                    // keep the star, and a level chosen by hand, unless this save says otherwise
                    if (!info.StarredSet && Levels.IsTruthy(old.Get(Header.Starred))) info.Starred = true;
                    if (!info.LevelSet && Levels.Of(info.Difficulty).Length == 0 && old.ContainsKey(Header.Level)) info.Level = Levels.NormalizeName(old.Get(Header.Level));
                    var oldLink = old.Get(Header.Link);
                    if (oldLink.Length > 0 && Platforms.ProblemKey(oldLink) == Platforms.ProblemKey(info.Link)) info.Link = oldLink;
                }
                catch { /* the old file could not be read: save as given */ }
            }
        }
        else
        {
            var other = SolutionRepo.SolvedBefore(repoPath, info.Link);
            if (other.Count > 0)
                Emit($"Solved before in another language: {string.Join(", ", other.Select(o => o.RelPath))}; saving this {info.Language} solution next to it.");
        }
        result.RelPath = rel;

        // 3. write the file
        TextFile.Write(Path.Combine(repoPath, rel), info.ToFileText());
        Emit($"Saved -> {rel}");

        // 4. indexes
        var paths = new List<string> { rel };
        if (options.UpdateIndexes)
        {
            try { paths.AddRange(Indexes.Update(repoPath)); Emit("Updated README and Index/ (by platform, topic, difficulty)."); }
            catch (Exception ex) { Emit("WARNING: could not update indexes: " + ex.Message); }
        }

        // 5. commit
        var add = Git.Run(repoPath, new[] { "add", "--" }.Concat(paths));
        if (!add.Ok) { Emit("ERROR: git add failed:\n" + add.Output); return result; }
        if (Git.Run(repoPath, "diff", "--cached", "--quiet").Ok)
        {
            Emit("No changes to commit (identical solution already saved).");
            // an earlier save may have been committed but not pushed (no connection then): push it now
            result.Success = !options.Push || PushStep(repoPath, result, Emit);
            return result;
        }
        var label = info.Id.Length > 0 ? $"{info.Platform} {info.Id} - {info.Name}" : $"{info.Platform} - {info.Name}";
        var subject = (result.IsUpdate ? "Update " : "Add ") + label;
        var body = new List<string>();
        if (info.Difficulty.Length > 0) body.Add("Difficulty: " + info.Difficulty);
        if (info.Topics.Count > 0) body.Add("Topics: " + string.Join(", ", info.Topics));
        if (info.Link.Length > 0) body.Add("Link: " + info.Link);
        var msgFile = Path.GetTempFileName();
        try
        {
            TextFile.Write(msgFile, subject + "\n\n" + string.Join("\n", body) + "\n");
            var commit = Git.Run(repoPath, "commit", "-q", "-F", msgFile);
            if (!commit.Ok) { Emit("ERROR: git commit failed:\n" + commit.Output); return result; }
        }
        finally { try { File.Delete(msgFile); } catch { } }
        result.Commit = subject;
        Emit("Committed: " + subject);

        // 6. push (with any earlier commits that did not reach GitHub)
        if (options.Push && !PushStep(repoPath, result, Emit, offline)) return result;
        result.Success = true;
        return result;
    }

    // ------------------------------------------------------------------ pushing

    /// <summary>Waits before trying a failed pull / push again (the connection sometimes drops for a few seconds). Tests set shorter ones.</summary>
    public static TimeSpan[] RetryDelays { get; set; } = { TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15) };

    private static readonly System.Text.RegularExpressions.Regex ConnectionRx = new(
        @"could not resolve host|unable to access|failed to connect|couldn't connect|could not connect|connection (timed out|reset|refused|was reset|closed)|timed out|early eof|rpc failed|ssl|tls|remote end hung up|could not read from remote|network|unexpected disconnect|http 50\d|returned error: 50\d|temporarily",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    private static readonly System.Text.RegularExpressions.Regex RejectedRx = new(
        @"\[rejected\]|non-fast-forward|fetch first", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    // sign-in / permission problems: waiting does not fix them
    private static readonly System.Text.RegularExpressions.Regex PermanentRx = new(
        @"error: 40[134]|authentication failed|could not read username|terminal prompts disabled|permission denied|repository not found|does not appear to be a git repository",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    /// <summary>True when git's message looks like a dropped / missing internet connection (worth trying again).</summary>
    public static bool IsConnectionProblem(string gitOutput) =>
        ConnectionRx.IsMatch(gitOutput ?? "") && !PermanentRx.IsMatch(gitOutput ?? "");

    /// <summary>
    /// Pushes the branch to GitHub, with every earlier commit that is not there yet. Tries again after
    /// a short wait when the connection drops, and pulls first when GitHub has commits this PC lacks.
    /// </summary>
    public static GitResult PushWithRetry(string repoPath, Action<string>? log = null)
    {
        for (int attempt = 0; ; attempt++)
        {
            var upstream = Git.HasUpstream(repoPath);
            var push = upstream ? Git.Run(repoPath, "push") : Git.Run(repoPath, "push", "-u", "origin", "HEAD");
            if (push.Ok || attempt >= RetryDelays.Length) return push;
            if (upstream && RejectedRx.IsMatch(push.Output))
            {
                log?.Invoke("GitHub has newer commits; pulling them first...");
                var pull = Git.Run(repoPath, "pull", "--rebase", "--autostash");
                if (!pull.Ok && !IsConnectionProblem(pull.Output)) return new GitResult(pull.Code, "git pull failed:\n" + pull.Output);
                if (pull.Ok) continue;
            }
            else if (!IsConnectionProblem(push.Output)) return push;   // e.g. sign-in refused: trying again will not help
            log?.Invoke($"Push failed (connection problem); trying again in {RetryDelays[attempt].TotalSeconds:0} s...");
            Thread.Sleep(RetryDelays[attempt]);
        }
    }

    /// <summary>
    /// The push step of a save: pushes the new commit and/or earlier ones that did not reach GitHub.
    /// Returns false (with an ERROR line) when the push failed.
    /// </summary>
    private static bool PushStep(string repoPath, SaveResult result, Action<string> emit, bool offline = false)
    {
        bool committed = result.Commit.Length > 0;
        if (!Git.HasRemote(repoPath))
        {
            if (committed) { result.NoRemote = true; emit("Not connected to GitHub; commit kept locally."); }
            return true;
        }
        var waiting = Git.UnpushedCommits(repoPath);
        if (waiting == 0) return true;   // GitHub already has everything
        var earlier = committed ? waiting - 1 : waiting;
        if (earlier > 0)
            emit($"{earlier} earlier save{(earlier == 1 ? "" : "s")} did not reach GitHub yet; pushing {(committed ? "them with this one" : (earlier == 1 ? "it" : "them"))} now.");
        emit("Pushing to GitHub...");
        var push = PushWithRetry(repoPath, emit);
        if (!push.Ok)
        {
            emit((offline || IsConnectionProblem(push.Output)
                    ? "ERROR: Could not reach GitHub. Your solution is saved and committed on this PC; it goes up with your next save (any problem):\n"
                    : "ERROR: git push failed (your commit is saved locally; it goes up with your next save):\n") + push.Output);
            return false;
        }
        result.Pushed = true;
        result.PushedEarlier = earlier;
        emit(earlier > 0 ? $"Pushed to GitHub (including {earlier} earlier save{(earlier == 1 ? "" : "s")})." : "Pushed to GitHub.");
        return true;
    }

    // ------------------------------------------------------------------ editing saved files

    /// <summary>Sets one header field of a saved solution (an empty value removes it). The code is not touched.</summary>
    public static void SetHeaderField(string path, string field, string? value)
    {
        var text = TextFile.Read(path);
        var h = Header.Parse(text);
        if (!h.HasHeader) throw new InvalidOperationException($"No problem header in {path}");
        var fields = new HeaderFields(h.Fields);
        if (!string.IsNullOrEmpty(value)) fields[field] = value;
        else fields.Remove(field);
        // write the header in the file's language style (a Python file keeps its """ header)
        var style = Languages.Of(path).Style == "python" ? "python" : h.Style;
        var updated = h.Prefix + Header.Format(fields, h.Newline, style) + h.Newline + h.Newline + Header.TrimLeadingBlankLines(h.Body);
        TextFile.Write(path, updated);
    }

    /// <summary>Stars / unstars a saved solution: edits its header, refreshes the indexes, commits, and pushes when asked.</summary>
    public static (bool Success, bool Pushed, string Message) SetStarred(string repoPath, string relPath, bool starred, bool push, bool updateIndexes)
    {
        var full = Path.Combine(repoPath, relPath);
        if (!File.Exists(full)) return (false, false, "File not found: " + relPath);
        SetHeaderField(full, Header.Starred, starred ? "yes" : "");
        var paths = new List<string> { relPath };
        if (updateIndexes) paths.AddRange(Indexes.Update(repoPath));
        if (Git.RepoFolderKind(repoPath) != RepoKind.Repo) return (true, false, "Saved (the folder is not a git repo).");
        Git.Run(repoPath, new[] { "add", "--" }.Concat(paths));
        if (Git.Run(repoPath, "diff", "--cached", "--quiet").Ok) return (true, false, "No change.");
        var name = Path.GetFileNameWithoutExtension(relPath);
        var c = Git.Run(repoPath, "commit", "-q", "-m", (starred ? "Star " : "Unstar ") + name);
        if (!c.Ok) return (false, false, "git commit failed: " + c.Output);
        var pushed = push && Git.HasRemote(repoPath) && PushWithRetry(repoPath).Ok;
        return (true, pushed, pushed ? "Committed and pushed." : "Committed.");
    }

    /// <summary>Rebuilds README + Index/ and commits them (and pushes when asked). Returns log lines.</summary>
    public static List<string> RebuildIndexes(string repoPath, bool push)
    {
        var lines = new List<string>();
        var paths = Indexes.Update(repoPath);
        if (Git.RepoFolderKind(repoPath) != RepoKind.Repo) { lines.Add("Indexes rebuilt (the folder is not a git repo)."); return lines; }
        Git.Run(repoPath, new[] { "add", "--" }.Concat(paths));
        if (Git.Run(repoPath, "diff", "--cached", "--quiet").Ok) lines.Add("Indexes are already up to date.");
        else
        {
            var c = Git.Run(repoPath, "commit", "-q", "-m", "Rebuild solution indexes");
            if (!c.Ok) { lines.Add("ERROR: git commit failed: " + c.Output); return lines; }
            lines.Add("Committed: Rebuild solution indexes");
        }
        // also sends earlier saves that did not reach GitHub
        if (push && Git.HasRemote(repoPath) && Git.UnpushedCommits(repoPath) > 0)
        {
            var p = PushWithRetry(repoPath);
            lines.Add(p.Ok ? "Pushed." : "Push failed: " + p.Output);
        }
        return lines;
    }
}
