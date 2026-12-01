using System.Windows;
using System.Windows.Threading;
using CPSaver.App.Services;
using CPSaver.Core;
using Wpf.Ui.Appearance;

namespace CPSaver.App;

/// <summary>
/// Starts the app: one copy only (later starts pass their command to it), tray icon, hotkeys,
/// then the window. Commands: open, quick, browse, report, templates, settings, welcome, update, tray, exit.
/// </summary>
public partial class App : Application
{
    private SingleInstance? _single;
    private TrayIcon? _tray;
    private Hotkeys? _hotkeys;
    private MainWindow? _window;

    public static AppConfig Config { get; private set; } = new();
    public static new App Current => (App)Application.Current;

    protected override void OnStartup(StartupEventArgs e)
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
        ApplyTheme(Config.Theme);

        _tray = new TrayIcon();
        _tray.Command += c => Dispatcher.BeginInvoke(() => Run(c));
        _hotkeys = new Hotkeys();
        _hotkeys.Pressed += Run;
        var mods = Hotkeys.Ctrl | Hotkeys.Alt | Hotkeys.Shift;
        _hotkeys.Add("open", mods, 'S');
        _hotkeys.Add("quick", mods, 'F');
        _hotkeys.Add("browse", mods, 'B');
        _single.Listen(c => Dispatcher.BeginInvoke(() => Run(c)));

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
        }
        ShowWindow(command switch
        {
            "browse" => "solved",
            "report" => "analytics",
            "templates" => "templates",
            "settings" => "settings",
            "welcome" => "welcome",
            "update" => "update",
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

    private async Task QuickSaveAsync()
    {
        var result = await Task.Run(() => QuickSave.RunAsync(Config));
        ResultWindow.Display(result.Success ? result.Title : "Quick save failed", result.Summary, result.Success, result.LogFile);
    }

    public void ExitApp()
    {
        _window?.Close();
        _hotkeys?.Dispose();
        _tray?.Dispose();
        _single?.Dispose();
        Shutdown();
    }

    private void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        ResultWindow.Display("Something went wrong", new List<string> { e.Exception.Message }, false, null);
    }
}
