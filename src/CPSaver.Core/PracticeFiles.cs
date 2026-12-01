namespace CPSaver.Core;

/// <summary>Loading a saved solution back into a practice file (with a backup first).</summary>
public static class PracticeFiles
{
    /// <summary>Copies a practice file to the backups folder and keeps the newest <paramref name="keep"/> copies. Returns the backup path.</summary>
    public static string? Backup(string path, int keep = 30)
    {
        if (!File.Exists(path)) return null;
        var dir = AppPaths.BackupDir;
        Directory.CreateDirectory(dir);
        var name = Path.GetFileNameWithoutExtension(path) + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + Path.GetExtension(path);
        var dest = Path.Combine(dir, name);
        File.Copy(path, dest, true);
        if (keep > 0)
        {
            foreach (var old in new DirectoryInfo(dir).GetFiles().OrderByDescending(f => f.LastWriteTimeUtc).ThenByDescending(f => f.Name, StringComparer.Ordinal).Skip(keep))
                try { old.Delete(); } catch { }
        }
        return dest;
    }

    /// <summary>The practice file a saved solution would be loaded into (same language), or null.</summary>
    public static string? ImportTarget(AppConfig cfg, string relPath) => cfg.PracticeFileFor(Path.GetExtension(relPath));

    /// <summary>
    /// Loads a saved solution (repo-relative path) into the practice file of the same language
    /// (main.cpp for .cpp, main.py for .py ...), after backing that file up. Returns the backup path.
    /// </summary>
    public static string? Import(AppConfig cfg, string relPath)
    {
        var src = Path.Combine(cfg.RepoPath, relPath);
        if (!File.Exists(src)) throw new FileNotFoundException("Solution file not found: " + src);
        var target = ImportTarget(cfg, relPath);
        if (target is null)
        {
            var lang = Languages.Of(relPath);
            throw new InvalidOperationException($"No {lang.Name} practice file is set up ({lang.Ext}). Add one in Settings > Practice files, then try again.");
        }
        var backup = Backup(target, cfg.BackupsToKeep > 0 ? cfg.BackupsToKeep : 30);
        TextFile.Write(target, TextFile.Read(src));
        return backup;
    }

    /// <summary>
    /// Deletes save_solution.bat / quick_save.bat / solved_problems.bat that version 2.x put next to the
    /// practice project (only files that app wrote). Returns the deleted paths.
    /// </summary>
    public static List<string> RemoveOldLaunchers(AppConfig cfg)
    {
        var removed = new List<string>();
        var dirs = new List<string>();
        foreach (var pf in cfg.PracticeFiles.Append(cfg.MainCppPath).Where(p => !string.IsNullOrWhiteSpace(p)))
        {
            var d = Path.GetDirectoryName(pf);
            for (int i = 0; i < 3 && !string.IsNullOrEmpty(d); i++) { if (!dirs.Contains(d)) dirs.Add(d); d = Path.GetDirectoryName(d); }
        }
        foreach (var d in dirs)
            foreach (var n in new[] { "save_solution.bat", "quick_save.bat", "solved_problems.bat" })
            {
                var f = Path.Combine(d, n);
                if (!File.Exists(f)) continue;
                try
                {
                    var t = File.ReadAllText(f);
                    if (t.Contains("CPSaverLauncher.exe") || t.Contains("CPSaver.vbs")) { File.Delete(f); removed.Add(f); }
                }
                catch { }
            }
        return removed;
    }
}
