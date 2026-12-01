using System.Globalization;
using System.Reflection;

namespace CPSaver.Core;

/// <summary>Version, update schedule and the PowerShell version (2.x) of the app.</summary>
public static class AppInfo
{
    public const string RepoUrl = "https://github.com/MostafaSamyFayez/CP-Solution-Saver-NET";
    public const string IssuesUrl = RepoUrl + "/issues";

    /// <summary>This build's version, e.g. "3.0.0".</summary>
    public static string Version
    {
        get
        {
            var v = typeof(AppInfo).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0";
            var plus = v.IndexOf('+');
            return plus > 0 ? v[..plus] : v;
        }
    }

    /// <summary>True when an automatic update check is due: on, and none in the last 12 hours.</summary>
    public static bool UpdateCheckDue(AppConfig cfg, DateTime now)
    {
        if (!cfg.AutoUpdateCheck) return false;
        if (!DateTime.TryParseExact(cfg.LastUpdateCheck, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var last)) return true;
        return (now - last).TotalHours >= 12 || last > now.AddMinutes(5);
    }

    public static string Stamp(DateTime t) => t.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    /// <summary>Where version 2 (PowerShell) installed itself, when it is still installed; else null.</summary>
    public static string? LegacyInstallDir()
    {
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "CPSolutionSaver");
        return File.Exists(Path.Combine(dir, "uninstall.ps1")) ? dir : null;
    }
}
