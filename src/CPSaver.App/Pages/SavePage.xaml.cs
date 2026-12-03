using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using CPSaver.App.Services;
using CPSaver.App.Windows;
using CPSaver.Core;
using Wpf.Ui.Controls;

namespace CPSaver.App.Pages;

/// <summary>
/// Save a solution: reads the header of the practice file you edited last, fills the form (and looks
/// the problem up online), then saves it into the repo, commits and pushes (Core: Saver.Save).
/// </summary>
public partial class SavePage : Page
{
    private static AppConfig Cfg => App.Config;
    private readonly DispatcherTimer _previewTimer = new() { Interval = TimeSpan.FromMilliseconds(350) };
    private bool _loading, _busy, _starTouched;
    private string _practice = "";
    private CancellationTokenSource? _lookupCts;

    public SavePage()
    {
        InitializeComponent();
        foreach (var p in Platforms.Known) PlatformBox.Items.Add(p);
        LevelBox.Items.Add("Auto");
        foreach (var l in Levels.All) LevelBox.Items.Add(l);
        LevelBox.SelectedIndex = 0;
        _previewTimer.Tick += (_, _) => { _previewTimer.Stop(); UpdatePreview(); };
        Loaded += (_, _) => Reload();
        PreviewKeyDown += OnKeys;
    }

    private void OnKeys(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.S && Keyboard.Modifiers == ModifierKeys.Control) { e.Handled = true; Save_Click(this, new RoutedEventArgs()); }
        else if (e.Key == Key.F5) { e.Handled = true; Reload(); }
    }

    // ------------------------------------------------------------------ loading

    /// <summary>Reads the settings and the practice file again and fills the form.</summary>
    public void Reload()
    {
        if (_busy) return;
        _loading = true;
        try
        {
            PushBox.IsChecked = Cfg.PushAfterSave;
            IndexBox.IsChecked = Cfg.UpdateIndexes;
            ResetBox.IsChecked = Cfg.ResetAfterSave;
            CloseBox.IsChecked = Cfg.CloseAfterSave;
            UpdateSaveLabel();
            Levels.UseConfig(Cfg);
            ShowStats();

            var problems = Cfg.Validate();
            SetupBar.IsOpen = problems.Count > 0;
            SetupBar.Message = string.Join("\n", problems) + "\nOpen Settings (bottom left) to choose your practice file and solutions folder.";

            var active = Cfg.ActivePracticeFile();
            PracticeBox.Items.Clear();
            foreach (var f in Cfg.PracticeFiles.Where(File.Exists)) PracticeBox.Items.Add(f);
            _practice = active ?? "";
            PracticeBox.SelectedItem = PracticeBox.Items.Cast<string>().FirstOrDefault(x => string.Equals(x, active, StringComparison.OrdinalIgnoreCase));
            LoadPractice();
        }
        finally { _loading = false; }
        UpdatePreview();
        _ = AutoLookupAsync();
    }

    private void LoadPractice()
    {
        ClearStatus();
        _starTouched = false;
        if (_practice.Length == 0 || !File.Exists(_practice)) { FillForm(SolutionInfo.FromCode("")); return; }
        try
        {
            var info = SolutionInfo.FromCode(TextFile.Read(_practice), Path.GetExtension(_practice));
            FillForm(info);
        }
        catch (Exception ex) { SetStatus("Could not read the practice file: " + ex.Message, false); }
    }

    private void FillForm(SolutionInfo info)
    {
        var was = _loading; _loading = true;
        LinkBox.Text = info.Link;
        NameBox.Text = info.Name;
        PlatformBox.Text = info.Link.Length > 0 || info.Platform.Length > 0 ? info.Platform : "";
        IdBox.Text = info.Id;
        DifficultyBox.Text = info.Difficulty;
        LevelBox.SelectedItem = info.LevelSet ? info.Level : "Auto";
        StarButton.IsChecked = info.Starred;
        TopicsBox.Text = string.Join(", ", info.Topics);
        NotesBox.Text = info.Notes;
        KeepBothBox.IsChecked = false;
        UpdateStarIcon();
        UpdateLevelHint();
        _loading = was;
    }

    private void ShowStats()
    {
        if (Git.RepoFolderKind(Cfg.RepoPath) is RepoKind.Repo or RepoKind.Files)
        {
            try
            {
                var s = SolutionRepo.Stats(Cfg.RepoPath);
                StatsText.Text = $"{s.Problems} problems solved   ·   {s.ThisWeek} this week   ·   Ctrl+Alt+Shift+F saves without this window";
                return;
            }
            catch { }
        }
        StatsText.Text = "Fill in the header of your practice file, then press Ctrl+Alt+Shift+F to save without opening this window.";
    }

    // ------------------------------------------------------------------ the form

    private void PracticeBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || PracticeBox.SelectedItem is not string f) return;
        _practice = f;
        _loading = true;
        try { LoadPractice(); } finally { _loading = false; }
        UpdatePreview();
        _ = AutoLookupAsync();
    }

    private void Reload_Click(object sender, RoutedEventArgs e) => Reload();

    private void OpenPractice_Click(object sender, RoutedEventArgs e)
    {
        if (File.Exists(_practice)) Ui.Open(_practice);
    }

    private void Field_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        if (ReferenceEquals(sender, DifficultyBox)) UpdateLevelHint();
        _previewTimer.Stop(); _previewTimer.Start();
    }

    private void Level_Changed(object sender, SelectionChangedEventArgs e) { if (!_loading) UpdateLevelHint(); }

    private void Star_Changed(object sender, RoutedEventArgs e)
    {
        if (!_loading) _starTouched = true;
        UpdateStarIcon();
    }

    private void UpdateStarIcon()
    {
        var on = StarButton.IsChecked == true;
        StarIcon.Symbol = SymbolRegular.Star24;
        StarIcon.Filled = on;
        StarIcon.Foreground = on ? Ui.Brush("#E8A800") : Ui.ThemeBrush("TextFillColorPrimaryBrush");
    }

    /// <summary>"Auto" shows the level the difficulty gives (e.g. "Auto (Medium)").</summary>
    private void UpdateLevelHint()
    {
        var auto = Levels.Of(DifficultyBox.Text);
        var sel = LevelBox.SelectedIndex;
        var was = _loading; _loading = true;
        LevelBox.Items[0] = auto.Length > 0 ? $"Auto ({auto})" : "Auto";
        LevelBox.SelectedIndex = sel < 0 ? 0 : sel;
        _loading = was;
    }

    private void PickTopics_Click(object sender, RoutedEventArgs e)
    {
        var current = TopicsBox.Text.Split(',', ';').Select(t => t.Trim()).Where(t => t.Length > 0);
        var picked = TopicPickerWindow.Pick(current, Cfg.RepoPath);
        if (picked is not null) TopicsBox.Text = string.Join(", ", picked);
    }

    /// <summary>The solution as the form says (the code is read from the practice file now).</summary>
    private SolutionInfo BuildInfo()
    {
        var code = File.Exists(_practice) ? TextFile.Read(_practice) : "";
        var ext = _practice.Length > 0 ? Path.GetExtension(_practice) : ".cpp";
        var level = LevelBox.SelectedIndex > 0 ? (string)LevelBox.SelectedItem : "";
        return SolutionInfo.FromCode(code, ext, i =>
        {
            i.Link = LinkBox.Text.Trim();
            i.Name = NameBox.Text.Trim();
            i.Platform = PlatformBox.Text.Trim();
            i.Id = IdBox.Text.Trim();
            i.Difficulty = DifficultyBox.Text.Trim();
            i.Level = level;
            i.LevelSet = level.Length > 0;
            if (_starTouched || i.StarredSet) { i.Starred = StarButton.IsChecked == true; i.StarredSet = true; }
            i.Topics = MetadataFetcher.MergeTopics(new[] { TopicsBox.Text });
            i.Notes = NotesBox.Text.Replace("\r\n", "\n").Replace("\n", i.Newline).Trim();
        });
    }

    /// <summary>Shows where the file goes and whether the problem was saved before.</summary>
    private void UpdatePreview()
    {
        try
        {
            var info = BuildInfo();
            PathText.Text = info.RelPath.Length > 0 ? $"Will be saved as  {info.RelPath}" : "Enter the problem link and name.";
            SolvedBeforeBar.IsOpen = false;
            KeepBothBox.Visibility = Visibility.Collapsed;
            if (info.Link.Length == 0 || Git.RepoFolderKind(Cfg.RepoPath) != RepoKind.Repo) return;
            var before = SolutionRepo.SolvedBefore(Cfg.RepoPath, info.Link);
            if (before.Count == 0) return;
            var same = before.FirstOrDefault(b => b.Language == info.Language);
            SolvedBeforeBar.Title = "Solved before";
            SolvedBeforeBar.Message = same is not null
                ? $"#{same.Number} on {same.DateSolved}: saving updates {same.RelPath} (the first date and star are kept)."
                : $"In another language: {string.Join(", ", before.Select(b => b.RelPath))}. This {info.Language} solution is saved next to it.";
            SolvedBeforeBar.IsOpen = true;
            KeepBothBox.Visibility = same is not null ? Visibility.Visible : Visibility.Collapsed;
            if (same is not null) PathText.Text = $"Will update  {same.RelPath}";
        }
        catch (Exception ex) { PathText.Text = ex.Message; }
    }

    // ------------------------------------------------------------------ online lookup

    private async Task AutoLookupAsync()
    {
        if (!Cfg.AutoFetch || LinkBox.Text.Trim().Length == 0) return;
        var p = Platforms.Detect(LinkBox.Text);
        if (p.Platform is not ("Codeforces" or "LeetCode" or "AtCoder" or "CSES")) return;
        // look up only when something is missing
        if (NameBox.Text.Length > 0 && TopicsBox.Text.Length > 0 && (DifficultyBox.Text.Length > 0 || p.Platform is "AtCoder" or "CSES")) return;
        await LookupAsync(quiet: true);
    }

    private async void Lookup_Click(object sender, RoutedEventArgs e) => await LookupAsync(quiet: false);

    private async Task LookupAsync(bool quiet)
    {
        var link = LinkBox.Text.Trim();
        if (link.Length == 0) { SetStatus("Enter the problem link first.", false); return; }
        _lookupCts?.Cancel();
        var cts = _lookupCts = new CancellationTokenSource();
        LookupButton.IsEnabled = false;
        SetBusy(true, "Looking the problem up...");
        try
        {
            var md = await MetadataFetcher.FetchAsync(link, 12, cts.Token);
            if (cts.IsCancellationRequested) return;
            if (md.Ok)
            {
                if (NameBox.Text.Trim().Length == 0 || !quiet) { if (NameBox.Text.Trim().Length == 0) NameBox.Text = md.Name; }
                if (IdBox.Text.Trim().Length == 0) IdBox.Text = md.Id;
                if (DifficultyBox.Text.Trim().Length == 0) DifficultyBox.Text = md.Difficulty;
                TopicsBox.Text = string.Join(", ", MetadataFetcher.MergeTopics(new[] { TopicsBox.Text }, md.Topics));
                if (PlatformBox.Text.Trim().Length == 0) PlatformBox.Text = Platforms.Detect(link).Platform;
                SetStatus(md.Message, true);
            }
            else SetStatus(md.Message, quiet ? null : false);
        }
        catch (OperationCanceledException) { }
        finally
        {
            if (ReferenceEquals(_lookupCts, cts)) { LookupButton.IsEnabled = true; SetBusy(false); }
        }
    }

    // ------------------------------------------------------------------ saving

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        var problems = Cfg.Validate();
        if (problems.Count > 0)
        {
            if (await Ui.ConfirmAsync("Finish the setup first", string.Join("\n", problems), "Open Settings", "Cancel"))
                App.Current.ShowWindow("settings");
            return;
        }
        if (!File.Exists(_practice)) { SetStatus("Choose the practice file to save.", false); return; }
        if (!GitIdentityWindow.Ensure(Cfg.RepoPath)) { SetStatus("Saving needs your name and email for git.", false); return; }

        SolutionInfo info;
        try { info = BuildInfo(); } catch (Exception ex) { SetStatus(ex.Message, false); return; }
        if (info.Link.Length == 0) { SetStatus("The problem link is required: it identifies the problem, so it is never saved twice.", false); LinkBox.Focus(); return; }
        if (info.Name.Length == 0) { SetStatus("Enter the problem name (or press Look up online).", false); NameBox.Focus(); return; }

        // remember the options for next time
        Cfg.PushAfterSave = PushBox.IsChecked == true;
        Cfg.UpdateIndexes = IndexBox.IsChecked == true;
        Cfg.ResetAfterSave = ResetBox.IsChecked == true;
        Cfg.CloseAfterSave = CloseBox.IsChecked == true;
        try { Cfg.Save(); } catch { }

        var opts = new SaveOptions
        {
            Push = Cfg.PushAfterSave, UpdateIndexes = Cfg.UpdateIndexes, KeepBoth = KeepBothBox.IsChecked == true && KeepBothBox.Visibility == Visibility.Visible,
            Log = line => Dispatcher.BeginInvoke(() => AppendLog(line)),
        };
        LogBox.Clear();
        SetBusy(true, Cfg.PushAfterSave ? "Saving and pushing..." : "Saving...");
        SaveResult result;
        try { result = await Task.Run(() => Saver.Save(info, Cfg.RepoPath, opts)); }
        catch (Exception ex) { SetBusy(false); SetStatus("Error: " + ex.Message, false); return; }
        SetBusy(false);

        if (!result.Success)
        {
            SetStatus(result.Error.Length > 0 ? result.Error.Replace("ERROR: ", "").Split('\n')[0] : "Saving failed (see Details).", false);
            LogExpander.IsExpanded = true;
            return;
        }
        var msg = result.Commit.Length == 0
            ? $"Already saved: {result.RelPath} has the same code." + (result.Pushed ? $" Pushed {QuickSave.Saves(result.PushedEarlier)} that had not reached GitHub yet." : "")
            : $"{(result.IsUpdate ? "Updated" : "Saved")} {result.RelPath}"
              + (result.Pushed ? (result.PushedEarlier > 0 ? $" and pushed to GitHub (with {QuickSave.Saves(result.PushedEarlier)} that had not reached it yet)." : " and pushed to GitHub.")
                 : result.NoRemote ? " (on this PC; not connected to GitHub)." : ".");
        if (Cfg.ResetAfterSave)
        {
            try { Templates.ResetPracticeFile(_practice, Cfg); msg += $" {Path.GetFileName(_practice)} reset to the template."; }
            catch (Exception ex) { msg += " Could not reset the practice file: " + ex.Message; }
        }
        SetStatus(msg, true);
        ShowStats();
        if (Cfg.CloseAfterSave && result.Commit.Length > 0)
        {
            ResultWindow.Display("Saved: " + info.Name, new[] { msg }, true, null);
            Window.GetWindow(this)?.Close();
            return;
        }
        _loading = true;
        try { LoadPractice(); } finally { _loading = false; }
        SetStatus(msg, true);
        UpdatePreview();
    }

    // ------------------------------------------------------------------ status

    private void AppendLog(string line) { LogBox.AppendText(line + Environment.NewLine); LogBox.ScrollToEnd(); }

    private void SetBusy(bool busy, string? text = null)
    {
        _busy = busy;
        Busy.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        SaveButton.IsEnabled = !busy;
        if (busy) { StatusIcon.Visibility = Visibility.Collapsed; StatusText.Text = text ?? ""; StatusText.SetResourceReference(ForegroundProperty, "TextFillColorSecondaryBrush"); }
    }

    /// <summary>ok: true = green, false = red, null = neutral.</summary>
    private void SetStatus(string text, bool? ok)
    {
        StatusText.Text = text;
        StatusIcon.Visibility = ok is null ? Visibility.Collapsed : Visibility.Visible;
        if (ok is null) { StatusText.SetResourceReference(ForegroundProperty, "TextFillColorSecondaryBrush"); return; }
        StatusIcon.Symbol = ok.Value ? SymbolRegular.CheckmarkCircle24 : SymbolRegular.ErrorCircle24;
        StatusIcon.Filled = true;
        var key = ok.Value ? "SystemFillColorSuccessBrush" : "SystemFillColorCriticalBrush";
        StatusIcon.SetResourceReference(ForegroundProperty, key);
        StatusText.SetResourceReference(ForegroundProperty, key);
    }

    private void ClearStatus() => SetStatus(Cfg.PushAfterSave ? "Ctrl+S saves and pushes." : "Ctrl+S saves.", null);

    void UpdateSaveLabel() => SaveButtonText.Text = PushBox.IsChecked == true ? "Save and push" : "Save";

    void PushBox_Changed(object sender, RoutedEventArgs e) => UpdateSaveLabel();
}
