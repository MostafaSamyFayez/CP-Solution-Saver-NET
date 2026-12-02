using System.Windows;
using System.Windows.Threading;
using CPSaver.App.Services;
using CPSaver.App.Windows;
using CPSaver.Core;
using Wpf.Ui.Appearance;

namespace CPSaver.App;

/// <summary>
/// Starts the app: one copy only (later starts pass their command to it), tray icon, hotkeys,
/// first-run setup, update checks, then the window.
/// Commands: open, quick, browse, report, templates, settings, welcome, update, tray, exit.
/// </summary>
public partial class App : Application
{
    private SingleInstance? _single;
    private TrayIcon? _tray;
    private Hotkeys? _hotkeys;
    private MainWindow? _window;
    private readonly DispatcherTimer _updateTimer = new() { Interval = TimeSpan.FromMinutes(20) };
    private bool _checkingUpdates;

    public static AppConfig Config { get; private set; } = new();
    public static new App Current => (App)Application.Current;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var command = CommandFromArgs(e.Args);
        _single = new SingleInstance("CPSolutionSaver");
        if (!_single.IsFirst)
        {
            // already running: hand the command over and leave
            _single.SendToRunning(command == "tray" ? "open" : command);
            Shutdown();
            return;
        }
        DispatcherUnhandledException += OnUnhandled;
        Config = AppConfig.Load();
        if (Program.FirstRunAfterInstall)
        {
            Config.TutorialShown = false;        // a fresh install always shows the tour and setup
            Config.StartWithWindows = true;
            try { Config.Save(); } catch { }
        }
        ApplyTheme(Config.Theme);
        if (Updater.IsInstalled) AutoStart.Set(Config.StartWithWindows);

        // version 2 (PowerShell) uses the same hotkeys: offer to remove it first (settings are shared and kept)
        if (AppInfo.LegacyInstallDir() is not null && !Config.KeepLegacyVersion)
        {
            if (await Ui.ConfirmAsync("Remove the old version?",
                    "CP Solution Saver 2 (the PowerShell version) is still installed. It uses the same hotkeys.\n\nRemove it now? Your settings, templates and solutions are kept and used by this version.",
                    "Remove version 2", "Keep it"))
                await Task.Run(Updater.RemoveLegacyVersion);
            else { Config.KeepLegacyVersion = true; try { Config.Save(); } catch { } }
        }

        _tray = new TrayIcon();
        _tray.Command += c => Dispatcher.BeginInvoke(() => Run(c));
        _hotkeys = new Hotkeys();
        _hotkeys.Pressed += Run;
        var mods = Hotkeys.Ctrl | Hotkeys.Alt | Hotkeys.Shift;
        var failed = new List<string>();
        if (!_hotkeys.Add("open", mods, 'S')) failed.Add("Ctrl+Alt+Shift+S");
        if (!_hotkeys.Add("quick", mods, 'F')) failed.Add("Ctrl+Alt+Shift+F");
        if (!_hotkeys.Add("browse", mods, 'B')) failed.Add("Ctrl+Alt+Shift+B");
        _single.Listen(c => Dispatcher.BeginInvoke(() => Run(c)));

        _updateTimer.Tick += async (_, _) => await AutoCheckForUpdatesAsync();
        _updateTimer.Start();
        _ = Dispatcher.BeginInvoke(async () => { await Task.Delay(TimeSpan.FromSeconds(20)); await AutoCheckForUpdatesAsync(); });

        if (failed.Count > 0)
            _tray.ShowBalloon("Some hotkeys are taken", $"{string.Join(", ", failed)} is used by another program. The tray menu still works.");

        if (!Config.TutorialShown) { SetupWindow.ShowSetup(); if (command == "tray") command = "open"; }
        if (command != "tray") Run(command);
    }

    private static string CommandFromArgs(string[] args)
    {
        foreach (var a in args)
        {
            var c = a.TrimStart('-', '/').ToLowerInvariant();
            if (c is "open" or "quick" or "browse" or "report" or "templates" or "settings" or "welcome" or "update" or "tray" or "exit") return c;
        }
        return "open";
    }

    /// <summary>Light, Dark or System (follows Windows).</summary>
    public static void ApplyTheme(string theme)
    {
        var t = theme?.ToLowerInvariant() switch
        {
            "dark" => ApplicationTheme.Dark,
            "light" => ApplicationTheme.Light,
            _ => ApplicationThemeManager.GetSystemTheme() == SystemTheme.Dark ? ApplicationTheme.Dark : ApplicationTheme.Light,
        };
        ApplicationThemeManager.Apply(t);
    }

    /// <summary>Runs a command from the tray, a hotkey or a later start.</summary>
    public void Run(string command)
    {
        switch (command)
        {
            case "exit": ExitApp(); return;
            case "quick": _ = QuickSaveAsync(); return;
            case "tray": return;
            case "welcome": SetupWindow.ShowTour(); return;
            case "update": _ = CheckForUpdatesAsync(manual: true); return;
        }
        ShowWindow(command switch
        {
            "browse" => "solved",
            "report" => "analytics",
            "templates" => "templates",
            "settings" => "settings",
            _ => "save",
        });
    }

    public void ShowWindow(string page)
    {
        if (_window is null)
        {
            _window = new MainWindow();
            _window.Closed += (_, _) => _window = null;
        }
        _window.ShowPage(page);
    }

    private bool _quickSaving;

    private async Task QuickSaveAsync()
    {
        if (_quickSaving) return;   // the hotkey pressed again while saving: the progress window is already up
        _quickSaving = true;
        try
        {
            var cfg = AppConfig.Load();   // the latest settings (the window may have changed them)
            Config = cfg;
            QuickSaveResult result;
            if (cfg.QuickSaveNotify == "notification" && _tray is not null)
                result = await Task.Run(() => QuickSave.RunAsync(cfg));   // notifications only: no windows at all
            else
            {
                var file = cfg.ActivePracticeFile();
                var what = file is null ? "Saving your solution..." : $"Saving {System.IO.Path.GetFileName(file)}...";
                result = await ProgressWindow.RunAsync("Quick save", what, step => Task.Run(() => QuickSave.RunAsync(cfg, step)));
            }
            var title = result.Success ? result.Title : "Quick save failed";
            if (cfg.QuickSaveNotify == "notification" && _tray is not null) _tray.ShowBalloon(title, string.Join("\n", result.Summary), !result.Success);
            else ResultWindow.Display(title, result.Summary, result.Success, result.LogFile);
        }
        finally { _quickSaving = false; }
    }

    // ------------------------------------------------------------------ updates

    private async Task AutoCheckForUpdatesAsync()
    {
        if (_checkingUpdates || !Updater.IsInstalled || !AppInfo.UpdateCheckDue(Config, DateTime.Now)) return;
        _checkingUpdates = true;
        try
        {
            Config.LastUpdateCheck = AppInfo.Stamp(DateTime.Now);
            try { Config.Save(); } catch { }
            var update = await Updater.CheckAsync();
            if (update is null || update.TargetFullRelease.Version.ToString() == Config.SkippedVersion) return;
            // ask only when no other window is waiting for an answer
            if (Windows.OfType<Window>().Any(w => w is DialogWindow or SetupWindow)) return;
            UpdateWindow.Offer(update);
        }
        catch { /* offline: try again later */ }
        finally { _checkingUpdates = false; }
    }

    /// <summary>"Check for updates" (Settings, tray): always answers, also for a skipped version.</summary>
    public async Task CheckForUpdatesAsync(bool manual)
    {
        if (!Updater.IsInstalled)
        {
            await Ui.InfoAsync("Updates", "This copy runs from source (it was not installed with Setup.exe), so it cannot update itself.\n\nGet the installer: " + AppInfo.RepoUrl + "/releases/latest");
            return;
        }
        try
        {
            var update = await Updater.CheckAsync();
            Config.LastUpdateCheck = AppInfo.Stamp(DateTime.Now);
            try { Config.Save(); } catch { }
            if (update is null) { await Ui.InfoAsync("You have the latest version", $"CP Solution Saver {Updater.CurrentVersion} is up to date."); return; }
            UpdateWindow.Offer(update);
        }
        catch (Exception ex)
        {
            await Ui.InfoAsync("Could not check for updates", ex.Message + "\n\nCheck your internet connection and try again.");
        }
    }

    public void ExitApp()
    {
        _updateTimer.Stop();
        _window?.Close();
        _hotkeys?.Dispose();
        _tray?.Dispose();
        _single?.Dispose();
        Shutdown();
    }

    private void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        try { System.IO.File.AppendAllText(System.IO.Path.Combine(AppPaths.DataDir, "errors.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {e.Exception}\r\n\r\n"); } catch { }
        ResultWindow.Display("Something went wrong", new List<string> { e.Exception.Message, "Details: errors.log in the data folder (Settings > Open data folder)." }, false, null);
    }
}
