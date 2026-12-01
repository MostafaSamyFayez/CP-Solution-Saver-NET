using System.IO;
using System.Windows;
using System.Windows.Controls;
using CPSaver.App.Services;
using CPSaver.App.Windows;
using CPSaver.Core;
using Microsoft.Win32;

namespace CPSaver.App.Pages;

/// <summary>Settings: practice files, solutions folder + GitHub, saving options, levels, theme, startup, updates, uninstall.</summary>
public partial class SettingsPage : Page
{
    private static AppConfig Cfg => App.Config;
    private bool _loading;

    public SettingsPage()
    {
        InitializeComponent();
        Loaded += (_, _) => Fill();
    }

    private void Fill()
    {
        _loading = true;
        try
        {
            PracticeList.Items.Clear();
            foreach (var f in Cfg.PracticeFiles) PracticeList.Items.Add(f);
            RepoBox.Text = Cfg.RepoPath;
            AutoFetchBox.IsChecked = Cfg.AutoFetch;
            PushBox.IsChecked = Cfg.PushAfterSave;
            IndexBox.IsChecked = Cfg.UpdateIndexes;
            ResetBox.IsChecked = Cfg.ResetAfterSave;
            CloseBox.IsChecked = Cfg.CloseAfterSave;
            NotifyBox.SelectedIndex = Cfg.QuickSaveNotify == "notification" ? 1 : 0;
            MediumBox.Value = Cfg.LevelMediumFrom;
            HardBox.Value = Cfg.LevelHardFrom;
            ThemeBox.SelectedIndex = Cfg.Theme switch { "Light" => 1, "Dark" => 2, _ => 0 };
            StartupBox.IsChecked = AutoStart.IsEnabled();
            AutoUpdateBox.IsChecked = Cfg.AutoUpdateCheck;
            VersionText.Text = $"CP Solution Saver {Updater.CurrentVersion}" + (Updater.IsInstalled ? "" : " (running from source: updates and uninstall need the installed app)")
                + $"   ·   {Git.Version()}";
        }
        finally { _loading = false; }
        ShowRepoStatus();
    }

    private static void SaveConfig()
    {
        try { App.Config.Save(); } catch (Exception ex) { _ = Ui.InfoAsync("Could not save the settings", ex.Message); }
    }

    // ------------------------------------------------------------------ practice files

    private void AddPractice_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Title = "Choose your practice file (main.cpp, main.py ...)",
            Filter = "Source files|" + string.Join(";", Languages.SourceExtensions.Select(x => "*" + x)) + "|All files|*.*",
            Multiselect = true,
        };
        if (dlg.ShowDialog() != true) return;
        foreach (var f in dlg.FileNames) AddPracticeFile(f);
    }

    private void CreatePractice_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog
        {
            Title = "Create a practice file",
            FileName = "main.cpp",
            Filter = "C++ (*.cpp)|*.cpp|C (*.c)|*.c|Python (*.py)|*.py|Java (*.java)|*.java|All files|*.*",
        };
        if (dlg.ShowDialog() != true) return;
        try
        {
            if (!File.Exists(dlg.FileName)) Templates.ResetPracticeFile(dlg.FileName, Cfg);
            AddPracticeFile(dlg.FileName);
        }
        catch (Exception ex) { _ = Ui.InfoAsync("Could not create the file", ex.Message); }
    }

    public static void AddPracticeFile(string f)
    {
        if (App.Config.PracticeFiles.Any(x => string.Equals(x, f, StringComparison.OrdinalIgnoreCase))) return;
        // one practice file per language: a new main.cpp replaces the old one
        var lang = Languages.Of(f).Name;
        App.Config.PracticeFiles.RemoveAll(x => Languages.Of(x).Name == lang);
        App.Config.PracticeFiles.Add(f);
        App.Config.MainCppPath = App.Config.ActivePracticeFile() ?? f;
        try { PracticeFiles.RemoveOldLaunchers(App.Config); } catch { }
        SaveConfig();
    }

    private void RemovePractice_Click(object sender, RoutedEventArgs e)
    {
        if (PracticeList.SelectedItem is not string f) return;
        Cfg.PracticeFiles.RemoveAll(x => string.Equals(x, f, StringComparison.OrdinalIgnoreCase));
        if (string.Equals(Cfg.MainCppPath, f, StringComparison.OrdinalIgnoreCase)) Cfg.MainCppPath = Cfg.ActivePracticeFile() ?? "";
        SaveConfig();
        Fill();
    }

    // ------------------------------------------------------------------ solutions folder + GitHub

    private void ShowRepoStatus()
    {
        var kind = Git.RepoFolderKind(Cfg.RepoPath);
        var web = kind == RepoKind.Repo ? Git.RepoWebUrl(Cfg.RepoPath) : null;
        RepoStatus.Text = kind switch
        {
            RepoKind.None => "No folder chosen yet.",
            RepoKind.Empty => "Empty folder: it becomes a new git repo on your first save. You can connect GitHub any time.",
            RepoKind.Files => "This folder has files but is not a git repo. Choose an empty folder or your solutions repo.",
            _ => web is not null ? $"Git repo connected to {web}" : "Git repo on this PC only (not connected to GitHub). Saves are kept locally; connect GitHub to upload them.",
        };
        CreateGhButton.Visibility = ConnectGhButton.Visibility = kind != RepoKind.Files && web is null ? Visibility.Visible : Visibility.Collapsed;
        OpenGhButton.Visibility = web is not null ? Visibility.Visible : Visibility.Collapsed;
    }

    private void BrowseRepo_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog { Title = "Choose your solutions folder (an empty folder becomes a new repo)" };
        if (Directory.Exists(Cfg.RepoPath)) dlg.InitialDirectory = Cfg.RepoPath;
        if (dlg.ShowDialog() != true) return;
        UseRepoFolder(dlg.FolderName);
    }

    public static bool UseRepoFolder(string folder)
    {
        var kind = Git.RepoFolderKind(folder);
        if (kind == RepoKind.Files)
        {
            _ = Ui.InfoAsync("Not a git repository", $"'{folder}' has files but is not a git repo.\n\nChoose an empty folder (it becomes a new repo) or the folder of your solutions repo.");
            return false;
        }
        App.Config.RepoPath = folder;
        SaveConfig();
        return true;
    }

    private async void CreateGitHub_Click(object sender, RoutedEventArgs e)
    {
        if (Git.RepoFolderKind(Cfg.RepoPath) is RepoKind.None or RepoKind.Files) { await Ui.InfoAsync("Choose a folder first", "Choose your solutions folder first."); return; }
        var a = InputWindow.Ask("Create a GitHub repo", "Name of the new repository on your GitHub account. Your solutions saved so far are uploaded to it.",
            "Problem-Solving-Solutions", "Problem-Solving-Solutions", "Create", "Private (only you can see it)", false);
        if (a is null) return;
        try
        {
            if (Git.RepoFolderKind(Cfg.RepoPath) == RepoKind.Empty) Git.InitRepo(Cfg.RepoPath);
            var url = await GitHub.CreateRepoAsync(a.Value.Text, "My accepted competitive programming solutions (saved with CP Solution Saver).", a.Value.Checked, empty: true);
            var uploaded = await Task.Run(() => GitHub.Connect(Cfg.RepoPath, url));
            await Ui.InfoAsync("Connected to GitHub", url + (uploaded ? "\n\nYour saved solutions were uploaded." : "\n\nYour next save goes up to it."));
        }
        catch (Exception ex) { await Ui.InfoAsync("Could not create the GitHub repo", ex.Message + "\n\nIf git has no GitHub sign-in yet: push once from any repo (git asks you to sign in), then try again."); }
        ShowRepoStatus();
    }

    private async void ConnectGitHub_Click(object sender, RoutedEventArgs e)
    {
        if (Git.RepoFolderKind(Cfg.RepoPath) is RepoKind.None or RepoKind.Files) { await Ui.InfoAsync("Choose a folder first", "Choose your solutions folder first."); return; }
        var a = InputWindow.Ask("Connect to GitHub", "Link of an EMPTY repository on GitHub (create it on github.com without a README). What you saved so far is uploaded to it.",
            "", "https://github.com/you/Problem-Solving-Solutions", "Connect");
        if (a is null) return;
        try
        {
            if (Git.RepoFolderKind(Cfg.RepoPath) == RepoKind.Empty) Git.InitRepo(Cfg.RepoPath);
            var uploaded = await Task.Run(() => GitHub.Connect(Cfg.RepoPath, a.Value.Text));
            await Ui.InfoAsync("Connected to GitHub", uploaded ? "Your saved solutions were uploaded." : "Your next save goes up to it.");
        }
        catch (Exception ex) { await Ui.InfoAsync("Could not connect", ex.Message); }
        ShowRepoStatus();
    }

    private async void Clone_Click(object sender, RoutedEventArgs e)
    {
        var a = InputWindow.Ask("Clone from GitHub", "Link of your solutions repository on GitHub. Next you choose where to put it on this PC.", "", "https://github.com/you/Problem-Solving-Solutions", "Next");
        if (a is null) return;
        var dlg = new OpenFolderDialog { Title = "Where should the repo folder go?" };
        if (dlg.ShowDialog() != true) return;
        var name = System.Text.RegularExpressions.Regex.Replace(a.Value.Text.TrimEnd('/'), @"\.git$", "").Split('/', '\\', ':').Last();
        var target = Path.Combine(dlg.FolderName, name);
        if (Directory.Exists(target) && Directory.EnumerateFileSystemEntries(target).Any()) { await Ui.InfoAsync("Folder exists", $"{target} already exists and is not empty."); return; }
        var r = await Task.Run(() => GitHub.Clone(a.Value.Text, target));
        if (!r.Ok) { await Ui.InfoAsync("Clone failed", r.Output); return; }
        UseRepoFolder(target);
        Fill();
        await Ui.InfoAsync("Cloned", $"Your solutions folder is now\n{target}");
    }

    private void OpenRepo_Click(object sender, RoutedEventArgs e) { if (Directory.Exists(Cfg.RepoPath)) Ui.Open(Cfg.RepoPath); }

    private void OpenGitHub_Click(object sender, RoutedEventArgs e)
    {
        var u = Git.RepoWebUrl(Cfg.RepoPath);
        if (u is not null) Ui.Open(u);
    }

    // ------------------------------------------------------------------ options

    private void Option_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        Cfg.AutoFetch = AutoFetchBox.IsChecked == true;
        Cfg.PushAfterSave = PushBox.IsChecked == true;
        Cfg.UpdateIndexes = IndexBox.IsChecked == true;
        Cfg.ResetAfterSave = ResetBox.IsChecked == true;
        Cfg.CloseAfterSave = CloseBox.IsChecked == true;
        Cfg.QuickSaveNotify = (NotifyBox.SelectedItem as ComboBoxItem)?.Tag as string ?? "dialog";
        Cfg.AutoUpdateCheck = AutoUpdateBox.IsChecked == true;
        SaveConfig();
    }

    private void Levels_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        var m = (int)(MediumBox.Value ?? 1200);
        var h = (int)(HardBox.Value ?? 1800);
        if (m < 100 || h <= m) return;
        Cfg.LevelMediumFrom = m; Cfg.LevelHardFrom = h;
        Levels.UseConfig(Cfg);
        SaveConfig();
    }

    private void Theme_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        Cfg.Theme = (ThemeBox.SelectedItem as ComboBoxItem)?.Tag as string ?? "System";
        App.ApplyTheme(Cfg.Theme);
        SaveConfig();
    }

    private void Startup_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        Cfg.StartWithWindows = StartupBox.IsChecked == true;
        AutoStart.Set(Cfg.StartWithWindows);
        SaveConfig();
    }

    private async void CheckUpdates_Click(object sender, RoutedEventArgs e) => await App.Current.CheckForUpdatesAsync(manual: true);

    private void GitIdentity_Click(object sender, RoutedEventArgs e) => GitIdentityWindow.Edit();

    private void Tour_Click(object sender, RoutedEventArgs e) => SetupWindow.ShowTour();

    private void DataFolder_Click(object sender, RoutedEventArgs e) => Ui.Open(AppPaths.DataDir);

    private void Uninstall_Click(object sender, RoutedEventArgs e) => UninstallWindow.Run();
}
