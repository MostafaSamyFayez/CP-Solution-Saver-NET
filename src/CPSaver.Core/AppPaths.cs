namespace CPSaver.Core;

/// <summary>
/// Where the app keeps its data: %APPDATA%\CPSolutionSaver (the same folder the PowerShell
/// version used, so settings, templates and backups carry over).
/// CPSAVER_DATA_DIR overrides it (tests use a temporary folder).
/// </summary>
public static class AppPaths
{
    public const string AppFolderName = "CPSolutionSaver";

    public static string DataDir
    {
        get
        {
            var overridden = Environment.GetEnvironmentVariable("CPSAVER_DATA_DIR");
            string dir;
            if (!string.IsNullOrWhiteSpace(overridden)) dir = overridden;
            else
            {
                var baseDir = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                if (string.IsNullOrEmpty(baseDir))
                    baseDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config");
                dir = Path.Combine(baseDir, AppFolderName);
            }
            Directory.CreateDirectory(dir);
            return dir;
        }
    }

    public static string ConfigPath => Path.Combine(DataDir, "config.json");
    public static string TemplateDir => Path.Combine(DataDir, "templates");
    public static string BackupDir => Path.Combine(DataDir, "backups");
    public static string QuickSaveLog => Path.Combine(DataDir, "last-quick-save.log");
    public static string CodeforcesCache => Path.Combine(DataDir, "codeforces-problems.tsv");
    public static string LegacyTemplate => Path.Combine(DataDir, "template.cpp");
}
