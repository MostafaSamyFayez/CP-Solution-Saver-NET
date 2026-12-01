using System.Diagnostics;
using System.IO;
using CPSaver.Core;
using Microsoft.Win32;
using Velopack;
using Velopack.Sources;

namespace CPSaver.App.Services;

/// <summary>
/// Install, update and uninstall (Velopack). Releases live on GitHub; an installed app checks
/// them, downloads only what changed, and restarts into the new version.
/// </summary>
public static class Updater
{
    private static UpdateManager? _mgr;

    private static UpdateManager Manager => _mgr ??= new UpdateManager(new GithubSource(AppInfo.RepoUrl, null, false));

    /// <summary>True when the app was installed by Setup.exe (updates and uninstall work); false for a build from source.</summary>
    public static bool IsInstalled
    {
        get { try { return Manager.IsInstalled; } catch { return false; } }
    }

    public static string CurrentVersion
    {
        get { try { return Manager.CurrentVersion?.ToString() ?? AppInfo.Version; } catch { return AppInfo.Version; } }
    }

    /// <summary>The newer release on GitHub, or null when this is the latest (or the app is not installed).</summary>
    public static async Task<UpdateInfo?> CheckAsync()
    {
        if (!IsInstalled) return null;
        return await Manager.CheckForUpdatesAsync().ConfigureAwait(false);
    }

    /// <summary>Downloads the update (progress 0-100), then closes the app, applies it and starts the new version.</summary>
    public static async Task DownloadAndRestartAsync(UpdateInfo update, Action<int> progress)
    {
        await Manager.DownloadUpdatesAsync(update, progress).ConfigureAwait(false);
        Manager.ApplyUpdatesAndRestart(update.TargetFullRelease);
    }

    /// <summary>Velopack's Update.exe: one folder above the app's "current" folder.</summary>
    private static string UpdateExe =>
        Path.Combine(Directory.GetParent(AppContext.BaseDirectory.TrimEnd('\\', '/'))?.FullName ?? "", "Update.exe");

    /// <summary>The command Windows "Apps" uses to uninstall this app, or null.</summary>
    private static string? UninstallCommand()
    {
        try
        {
            var id = Manager.AppId ?? "CPSolutionSaver";
            using var k = Registry.CurrentUser.OpenSubKey($@"Software\Microsoft\Windows\CurrentVersion\Uninstall\{id}");
            return k?.GetValue("UninstallString") as string;
        }
        catch { return null; }
    }

    /// <summary>
    /// Uninstalls the app (like Windows Settings > Apps > Uninstall). With <paramref name="deleteSettings"/>
    /// the settings, templates and backups go too; the solutions repo is never touched.
    /// Returns false when the app is not installed (a build from source).
    /// </summary>
    public static bool Uninstall(bool deleteSettings)
    {
        var cmd = UninstallCommand();
        string file, args;
        if (!string.IsNullOrWhiteSpace(cmd))
        {
            (file, args) = SplitCommand(cmd);
        }
        else if (IsInstalled && File.Exists(UpdateExe))
        {
            file = UpdateExe; args = "--uninstall";
        }
        else return false;

        AutoStart.Set(false);
        if (deleteSettings)
        {
            // deleted by a small helper after this app has exited (the config file is in use now)
            var data = AppPaths.DataDir;
            var script = $"/c timeout /t 3 /nobreak >nul & rd /s /q \"{data}\"";
            Process.Start(new ProcessStartInfo("cmd.exe", script) { CreateNoWindow = true, UseShellExecute = false, WindowStyle = ProcessWindowStyle.Hidden });
        }
        Process.Start(new ProcessStartInfo(file, args) { UseShellExecute = false });
        return true;
    }

    private static (string File, string Args) SplitCommand(string cmd)
    {
        cmd = cmd.Trim();
        if (cmd.StartsWith('"'))
        {
            var end = cmd.IndexOf('"', 1);
            return (cmd[1..end], cmd[(end + 1)..].Trim());
        }
        var sp = cmd.IndexOf(' ');
        return sp < 0 ? (cmd, "") : (cmd[..sp], cmd[(sp + 1)..]);
    }

    /// <summary>Removes version 2 (PowerShell) if it is still installed; settings are kept. Returns true when it ran.</summary>
    public static bool RemoveLegacyVersion()
    {
        var dir = AppInfo.LegacyInstallDir();
        if (dir is null) return false;
        var psi = new ProcessStartInfo("powershell.exe", $"-NoProfile -ExecutionPolicy Bypass -File \"{Path.Combine(dir, "uninstall.ps1")}\" -Yes")
        {
            CreateNoWindow = true, UseShellExecute = false, WindowStyle = ProcessWindowStyle.Hidden,
        };
        using var p = Process.Start(psi);
        p?.WaitForExit(60_000);
        return true;
    }
}
