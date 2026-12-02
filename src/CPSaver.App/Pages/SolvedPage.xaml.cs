using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using CPSaver.App.Services;
using CPSaver.App.Windows;
using CPSaver.Core;

namespace CPSaver.App.Pages;

/// <summary>One row of the list (a saved solution file).</summary>
public sealed class SolutionRow : INotifyPropertyChanged
{
    public SavedSolution S { get; }
    public SolutionRow(SavedSolution s)
    {
        S = s; _starred = s.Starred;
        Search = string.Join(" ", s.Name, s.Id, s.Platform, string.Join(" ", s.Topics), s.Notes, s.RelPath, s.Link, "#" + s.Number).ToLowerInvariant();
    }
    private bool _starred;
    public bool Starred { get => _starred; set { _starred = value; PropertyChanged?.Invoke(this, new(nameof(StarText))); PropertyChanged?.Invoke(this, new(nameof(StarSort))); } }
    public int Number => S.Number;
    public string StarText => Starred ? "★" : "";
    public int StarSort => Starred ? 1 : 0;
    public string Name => S.Name;
    public string Platform => S.Platform;
    public string Id => S.Id;
    public string Difficulty => S.Difficulty;
    public string DiffSort => Levels.SortKey(S.Difficulty, S.Level);
    public string Level => S.Level;
    public int LevelSort => Levels.Rank(S.Level);
    public string Topics => string.Join(", ", S.Topics.Select(t => t.ToLowerInvariant()));
    public string Language => S.Language;
    public string DateSolved => S.DateSolved;
    public long DateSort => SolveDate.SortValue(S.DateSolved);
    public string Search { get; }
    public event PropertyChangedEventHandler? PropertyChanged;
}

/// <summary>Solved problems: search, filters, sorting, stars, coloured preview, code viewer, load back into the practice file.</summary>
public partial class SolvedPage : Page
{
    private static AppConfig Cfg => App.Config;
    private List<SolutionRow> _rows = new();
    private ListCollectionView? _view;
    private bool _filling;
    private const string All = "All";

    public SolvedPage()
    {
        InitializeComponent();
        Loaded += (_, _) => { Preview.Dark = Ui.IsDark; _ = LoadAsync(); };
        PreviewKeyDown += OnKeys;
    }

    private void OnKeys(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control) { SearchBox.Focus(); SearchBox.SelectAll(); e.Handled = true; }
        else if (e.Key == Key.F5) { _ = LoadAsync(); e.Handled = true; }
        else if (e.Key == Key.Enter && Grid.IsKeyboardFocusWithin) { View_Click(this, new RoutedEventArgs()); e.Handled = true; }
    }

    private SolutionRow? Current => Grid.SelectedItem as SolutionRow;

    // ------------------------------------------------------------------ loading

    private async Task LoadAsync(string? keepRel = null)
    {
        keepRel ??= Current?.S.RelPath;
        if (Git.RepoFolderKind(Cfg.RepoPath) is RepoKind.None or RepoKind.Empty)
        {
            CountText.Text = Cfg.RepoPath.Length == 0 ? "Choose your solutions folder in Settings." : "No solutions yet: save your first one.";
            Grid.ItemsSource = null;
            return;
        }
        SetBusy(true, "Reading your solutions...");
        List<SavedSolution> all;
        try { all = await Task.Run(() => SolutionRepo.GetAll(Cfg.RepoPath)); }
        catch (Exception ex) { SetBusy(false, "Could not read the folder: " + ex.Message); return; }
        SetBusy(false, "");
        _rows = all.Select(s => new SolutionRow(s)).ToList();
        FillFilters(all);
        _view = new ListCollectionView(_rows) { Filter = Matches };
        Grid.ItemsSource = _view;
        ApplySort(Cfg.BrowserSort);
        UpdateCount();
        var keep = keepRel is null ? null : _rows.FirstOrDefault(r => r.S.RelPath == keepRel);
        Grid.SelectedItem = keep ?? (_view.Count > 0 ? _view.GetItemAt(0) : null);
        if (Grid.SelectedItem is not null) Grid.ScrollIntoView(Grid.SelectedItem);
        GitHubButton.IsEnabled = Git.RepoWebUrl(Cfg.RepoPath) is not null;
    }

    private void FillFilters(List<SavedSolution> all)
    {
        _filling = true;
        void Fill(ComboBox box, string allText, IEnumerable<string> items)
        {
            var sel = box.SelectedItem as string;
            box.Items.Clear();
            box.Items.Add(allText);
            foreach (var i in items) box.Items.Add(i);
            box.SelectedItem = sel is not null && box.Items.Contains(sel) ? sel : allText;
        }
        Fill(PlatformFilter, "All platforms", all.Select(s => s.Platform).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x));
        Fill(TopicFilter, "All topics", SolutionRepo.AllTopics(Cfg.RepoPath).Select(t => t.Topic));
        var diffs = all.Select(s => s.Difficulty).Where(d => d.Length > 0).Distinct().OrderBy(d => Levels.SortKey(d), StringComparer.Ordinal);
        Fill(LevelFilter, "All levels", Levels.All.Concat(new[] { "Unrated" }).Concat(diffs.Where(d => !Levels.All.Contains(d, StringComparer.OrdinalIgnoreCase))));
        Fill(LanguageFilter, "All languages", all.Select(s => s.Language).Distinct().OrderBy(x => x));
        _filling = false;
    }

    private bool Matches(object o)
    {
        if (o is not SolutionRow r) return false;
        var q = SearchBox.Text.Trim().ToLowerInvariant();
        if (q.Length > 0 && !q.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(w => r.Search.Contains(w))) return false;
        if (PlatformFilter.SelectedIndex > 0 && !string.Equals(r.Platform, (string)PlatformFilter.SelectedItem, StringComparison.OrdinalIgnoreCase)) return false;
        if (TopicFilter.SelectedIndex > 0 && !r.S.Topics.Any(t => string.Equals(t, (string)TopicFilter.SelectedItem, StringComparison.OrdinalIgnoreCase))) return false;
        if (LevelFilter.SelectedIndex > 0)
        {
            var l = (string)LevelFilter.SelectedItem;
            if (Levels.All.Contains(l) ? r.Level != l : l == "Unrated" ? r.Level.Length > 0 : r.Difficulty != l) return false;
        }
        if (LanguageFilter.SelectedIndex > 0 && r.Language != (string)LanguageFilter.SelectedItem) return false;
        if (StarFilter.IsChecked == true && !r.Starred) return false;
        return true;
    }

    private void Filter_Changed(object sender, RoutedEventArgs e)
    {
        if (_filling || _view is null) return;
        _view.Refresh();
        UpdateCount();
    }

    private void ClearFilters_Click(object sender, RoutedEventArgs e)
    {
        _filling = true;
        SearchBox.Text = "";
        foreach (var b in new[] { PlatformFilter, TopicFilter, LevelFilter, LanguageFilter }) b.SelectedIndex = 0;
        StarFilter.IsChecked = false;
        _filling = false;
        Filter_Changed(this, e);
    }

    private void UpdateCount()
    {
        var problems = _rows.Select(r => r.S.ProblemIdentity).Distinct().Count();
        var shown = _view?.Count ?? 0;
        CountText.Text = shown == _rows.Count
            ? $"{problems} problems ({_rows.Count} solution files)   ·   double-click a row to read its code"
            : $"Showing {shown} of {_rows.Count} solutions";
    }

    // ------------------------------------------------------------------ sorting (remembered)

    private void ApplySort(string spec)
    {
        if (_view is null) return;
        var parts = (spec ?? "Num DESC").Split(' ');
        var col = parts[0] switch { "Num" => "Number", "" => "Number", var x => x };
        var dir = parts.Length > 1 && parts[1].Equals("ASC", StringComparison.OrdinalIgnoreCase) ? ListSortDirection.Ascending : ListSortDirection.Descending;
        _view.SortDescriptions.Clear();
        _view.SortDescriptions.Add(new SortDescription(col, dir));
        if (col != "Number") _view.SortDescriptions.Add(new SortDescription("Number", ListSortDirection.Descending));
        foreach (var c in Grid.Columns) c.SortDirection = c.SortMemberPath == col ? dir : null;
    }

    private void Grid_Sorting(object sender, DataGridSortingEventArgs e)
    {
        e.Handled = true;
        var col = e.Column.SortMemberPath;
        var dir = e.Column.SortDirection == ListSortDirection.Ascending ? "DESC" : "ASC";
        if (e.Column.SortDirection is null) dir = col is "Number" or "DateSort" or "StarSort" ? "DESC" : "ASC";
        Cfg.BrowserSort = (col == "Number" ? "Num" : col) + " " + dir;
        try { Cfg.Save(); } catch { }
        ApplySort(Cfg.BrowserSort);
    }

    // ------------------------------------------------------------------ preview and actions

    private void Grid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var r = Current;
        if (r is null) { PreviewTitle.Text = "Select a problem to preview its solution."; PreviewPath.Text = ""; Preview.Show("", "C++"); return; }
        PreviewTitle.Text = $"#{r.Number}  {r.Name}";
        PreviewPath.Text = r.S.RelPath;
        try { Preview.Show(File.ReadAllText(r.S.FullPath), r.Language); } catch (Exception ex) { Preview.Show("Could not read the file: " + ex.Message, "C++"); }
        StarButton.Content = r.Starred ? "Unstar" : "Star";
        LoadButton.IsEnabled = PracticeFiles.ImportTarget(Cfg, r.S.RelPath) is not null;
    }

    private void Grid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject d && FindParent<DataGridRow>(d) is not null) View_Click(sender, e);
    }

    private static T? FindParent<T>(DependencyObject d) where T : DependencyObject
    {
        while (d is not null && d is not T) d = System.Windows.Media.VisualTreeHelper.GetParent(d);
        return d as T;
    }

    private void View_Click(object sender, RoutedEventArgs e)
    {
        if (Current is { } r) CodeViewerWindow.Open(r.S);
    }

    private async void Star_Click(object sender, RoutedEventArgs e)
    {
        if (Current is not { } r) return;
        var star = !r.Starred;
        SetBusy(true, star ? "Starring..." : "Unstarring...");
        try
        {
            var res = await Task.Run(() => Saver.SetStarred(Cfg.RepoPath, r.S.RelPath, star, Cfg.PushAfterSave, Cfg.UpdateIndexes));
            SetBusy(false, res.Success ? (star ? "Starred. " : "Unstarred. ") + res.Message : res.Message);
            if (res.Success) { r.Starred = star; StarButton.Content = star ? "Unstar" : "Star"; _view?.Refresh(); }
        }
        catch (Exception ex) { SetBusy(false, "Error: " + ex.Message); }
    }

    private async void Load_Click(object sender, RoutedEventArgs e)
    {
        if (Current is not { } r) return;
        var target = PracticeFiles.ImportTarget(Cfg, r.S.RelPath);
        if (target is null) { await Ui.InfoAsync("No practice file", $"No {r.Language} practice file is set up. Add one in Settings."); return; }
        if (!await Ui.ConfirmAsync("Load into your practice file?", $"{Path.GetFileName(target)} will be replaced by \"{r.Name}\" ({r.S.RelPath}).\n\nYour current {Path.GetFileName(target)} is backed up first (Settings > Open data folder > backups).", "Load it")) return;
        try
        {
            PracticeFiles.Import(Cfg, r.S.RelPath);
            SetBusy(false, $"Loaded into {Path.GetFileName(target)}.");
        }
        catch (Exception ex) { await Ui.InfoAsync("Could not load", ex.Message); }
    }

    private void OpenLink_Click(object sender, RoutedEventArgs e) { if (Current is { } r && r.S.Link.Length > 0) Ui.Open(r.S.Link); }
    private void OpenFile_Click(object sender, RoutedEventArgs e) { if (Current is { } r) Ui.ShowInExplorer(r.S.FullPath); }

    private void GitHub_Click(object sender, RoutedEventArgs e)
    {
        if (Current is { } r && Git.FileWebUrl(Cfg.RepoPath, r.S.RelPath) is string u) Ui.Open(u);
    }

    private async void Rebuild_Click(object sender, RoutedEventArgs e)
    {
        SetBusy(true, "Rebuilding README and Index/...");
        try
        {
            var lines = await Task.Run(() => Saver.RebuildIndexes(Cfg.RepoPath, Cfg.PushAfterSave));
            SetBusy(false, string.Join(" ", lines));
        }
        catch (Exception ex) { SetBusy(false, "Error: " + ex.Message); }
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => _ = LoadAsync();

    private void SetBusy(bool busy, string text)
    {
        Busy.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        StatusText.Text = text;
    }
}
