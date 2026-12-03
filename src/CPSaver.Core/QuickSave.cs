namespace CPSaver.Core;

/// <summary>Result of a quick save (what the message after Ctrl+Alt+S shows).</summary>
public sealed class QuickSaveResult
{
    public bool Success { get; set; }
    public string Title { get; set; } = "Quick save failed";
    public List<string> Summary { get; set; } = new();
    public List<string> Log { get; set; } = new();
    public string RelPath { get; set; } = "";
    public string LogFile { get; set; } = AppPaths.QuickSaveLog;
}

/// <summary>
/// Quick save (no window): saves the most recently edited practice file with the data from its
/// header (+ online lookup) and the settings' defaults. The full log goes to last-quick-save.log.
/// </summary>
public static class QuickSave
{
    public static async Task<QuickSaveResult> RunAsync(AppConfig cfg, Action<string>? log = null, CancellationToken ct = default)
    {
        var res = new QuickSaveResult();
        Levels.UseConfig(cfg);
        var lines = new List<string>();
        void Emit(string m) { lines.Add(m); log?.Invoke(m); }
        Emit("Quick save " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        try
        {
            var problems = cfg.Validate();
            if (problems.Count > 0) { res.Summary = problems.Append("Fix it in Settings.").ToList(); return res; }
            var practice = cfg.ActivePracticeFile()!;
            cfg.MainCppPath = practice;
            var fileName = Path.GetFileName(practice);
            Emit($"File: {practice} (most recently saved practice file)");
            var code = TextFile.Read(practice);
            if (cfg.AutoFetch) Emit("Looking up the problem online...");
            var info = await SolutionInfo.FromCodeAsync(code, Path.GetExtension(practice), cfg.AutoFetch, null, ct).ConfigureAwait(false);
            if (info.Metadata is not null) Emit(info.Metadata.Message);
            if (info.Link.Length == 0)
            {
                res.Summary = new() { $"No problem link in the header of {fileName}.", "The link is required: it identifies the problem, so the same problem is never saved twice.", "Add 'Problem Link: https://...' and try again, or open the full window with Ctrl+Alt+Shift+S." };
                return res;
            }
            if (info.Name.Length == 0)
            {
                res.Summary = new() { "No problem name found." };
                if (info.Metadata is { Ok: false }) res.Summary.Add(info.Metadata.Message);
                res.Summary.Add($"Fill 'Problem Name:' in the header of {fileName} (Codeforces/LeetCode/AtCoder/CSES names are looked up from the link),");
                res.Summary.Add("or open the full window with Ctrl+Alt+Shift+S.");
                return res;
            }
            var save = Saver.Save(info, cfg.RepoPath, new SaveOptions { Push = cfg.PushAfterSave, UpdateIndexes = cfg.UpdateIndexes, Log = Emit });
            res.RelPath = save.RelPath;
            var details = new List<string>();
            if (info.Difficulty.Length > 0) details.Add("Difficulty " + info.Difficulty);
            if (info.Topics.Count > 0) details.Add(string.Join(", ", info.Topics));
            if (save.Success)
            {
                res.Success = true;
                if (save.Commit.Length == 0)
                {
                    res.Title = "Already saved: " + info.Name;
                    res.Summary = save.Pushed
                        ? new() { $"{save.RelPath} is already up to date (same code).",
                                  $"Pushed {Saves(save.PushedEarlier)} that had not reached GitHub yet." }
                        : new() { $"{save.RelPath} is already up to date (same code) - nothing new to push." };
                }
                else
                {
                    res.Title = "Saved: " + info.Name;
                    res.Summary = new() { $"{save.RelPath} ({(save.IsUpdate ? "updated" : "new")})" };
                    if (details.Count > 0) res.Summary.Add(string.Join(" | ", details));
                    res.Summary.Add(save.Pushed ? (save.PushedEarlier > 0 ? $"Pushed to GitHub (with {Saves(save.PushedEarlier)} that had not reached it yet)." : "Pushed to GitHub.")
                        : save.NoRemote ? "Saved on this PC (not connected to GitHub)."
                        : cfg.PushAfterSave ? "Committed locally (push skipped)."
                        : "Committed locally (push is off in Settings).");
                }
                if (cfg.ResetAfterSave)
                {
                    Templates.ResetPracticeFile(practice, cfg);
                    res.Summary.Add($"{fileName} reset to the template.");
                    Emit($"{fileName} reset to the template.");
                }
            }
            else
            {
                var err = save.Error;
                res.Summary = new() { err.Length > 0 ? err.Split('\n')[0] : "See the log for details." };
                if (save.Commit.Length > 0 && !err.Contains("next save")) res.Summary.Add("Your commit is saved locally; it goes up with your next save.");
            }
        }
        catch (Exception ex)
        {
            res.Summary = new() { "Error: " + ex.Message };
            Emit("ERROR: " + ex.Message);
        }
        finally
        {
            Emit("Result: " + res.Title + " - " + string.Join(" / ", res.Summary));
            res.Log = lines;
            try { TextFile.Write(res.LogFile, string.Join("\r\n", lines) + "\r\n"); } catch { }
        }
        return res;
    }

    /// <summary>"1 earlier save" / "3 earlier saves".</summary>
    public static string Saves(int n) => n == 1 ? "1 earlier save" : $"{n} earlier saves";
}
