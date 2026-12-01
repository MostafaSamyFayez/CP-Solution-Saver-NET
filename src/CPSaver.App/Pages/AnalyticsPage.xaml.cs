using System.Windows;
using System.Windows.Controls;
using CPSaver.App.Controls;
using CPSaver.App.Services;
using CPSaver.Core;

namespace CPSaver.App.Pages;

/// <summary>Analytics: totals, streaks, activity calendar, progress over time, levels, platforms, ratings, topics, languages, stars.</summary>
public partial class AnalyticsPage : Page
{
    public AnalyticsPage()
    {
        InitializeComponent();
        Loaded += (_, _) => _ = LoadAsync();
    }

    /// <summary>The calendar's sideways scroller passes the mouse wheel on to the page.</summary>
    private void PassWheel(object sender, System.Windows.Input.MouseWheelEventArgs e)
    {
        e.Handled = true;
        var copy = new System.Windows.Input.MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = UIElement.MouseWheelEvent, Source = sender };
        ((UIElement)((FrameworkElement)sender).Parent).RaiseEvent(copy);
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => _ = LoadAsync();

    private async Task LoadAsync()
    {
        var repo = App.Config.RepoPath;
        ReportData? d = null;
        if (Git.RepoFolderKind(repo) is RepoKind.Repo or RepoKind.Files)
        {
            try { d = await Task.Run(() => ReportData.Build(repo)); }
            catch (Exception ex) { SubText.Text = "Could not read your solutions: " + ex.Message; }
        }
        var empty = d is null || d.Total == 0;
        EmptyText.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
        Content.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
        if (empty || d is null) return;
        Draw(d);
    }

    private void Draw(ReportData d)
    {
        SubText.Text = $"{d.Total} problems ({d.Files} solution files), read from {App.Config.RepoPath}";

        Tiles.Children.Clear();
        Tiles.Children.Add(Charts.Tile(d.Total.ToString(), "Problems solved"));
        Tiles.Children.Add(Charts.Tile(d.Week.ToString(), "Last 7 days"));
        Tiles.Children.Add(Charts.Tile(d.Month.ToString(), "This month"));
        Tiles.Children.Add(Charts.Tile(d.CurrentStreak.ToString(), "Current streak", d.CurrentStreak == 1 ? "day" : "days in a row"));
        Tiles.Children.Add(Charts.Tile(d.LongestStreak.ToString(), "Longest streak", "days in a row"));
        Tiles.Children.Add(Charts.Tile(d.ActiveDays.ToString(), "Active days"));
        var rated = d.Problems.Where(p => p.Rating > 0).ToList();
        if (rated.Count > 0) Tiles.Children.Add(Charts.Tile(((int)Math.Round(rated.Average(p => p.Rating))).ToString(), "Average rating", $"highest {rated.Max(p => p.Rating)}"));

        CalendarHost.Content = Charts.Calendar(d.PerDay, d.Today, 53);
        LegendHost.Content = Charts.CalendarLegend();

        var running = 0;
        var points = d.PerDay.OrderBy(kv => kv.Key, StringComparer.Ordinal)
            .Select(kv => (Day: DateTime.ParseExact(kv.Key, "yyyy-MM-dd", null), Total: running += kv.Value)).ToList();
        ProgressHost.Content = Charts.Progress(points);

        var levels = new[] { "Easy", "Medium", "Hard", "Unrated" }
            .Select(l => (l, d.Problems.Count(p => (p.Level.Length > 0 ? p.Level : "Unrated") == l))).Where(x => x.Item2 > 0);
        LevelHost.Content = Charts.Bars(levels, Charts.LevelColor, 90);

        PlatformHost.Content = Charts.Bars(d.Problems.GroupBy(p => p.Platform, StringComparer.OrdinalIgnoreCase)
            .Select(g => (g.First().Platform, g.Count())).OrderByDescending(x => x.Item2), null, 120);

        if (rated.Count > 0)
        {
            var lo = rated.Min(p => p.Rating) / 100 * 100;
            var hi = rated.Max(p => p.Rating) / 100 * 100;
            var cols = new List<(string, int, string)>();
            for (var r = lo; r <= hi; r += 100)
                cols.Add((r.ToString(), rated.Count(p => p.Rating / 100 * 100 == r), Charts.LevelColor(Levels.Of(r.ToString()))));
            RatingHost.Content = Charts.Columns(cols);
        }
        else RatingHost.Content = new Wpf.Ui.Controls.TextBlock { Text = "No numeric ratings yet (LeetCode problems use Easy / Medium / Hard)." };

        TopicHost.Content = Charts.Bars(d.Problems.SelectMany(p => p.Topics).GroupBy(t => t)
            .Select(g => (g.Key, g.Count())).OrderByDescending(x => x.Item2).ThenBy(x => x.Key).Take(15), null, 170);
        LanguageHost.Content = Charts.Bars(d.Languages, null, 100);

        StarredList.Children.Clear();
        var stars = d.Problems.Where(p => p.Starred).OrderBy(p => p.Number).ToList();
        if (stars.Count == 0) StarredList.Children.Add(new Wpf.Ui.Controls.TextBlock { Text = "No starred problems yet: star one in Solved problems to find it here." });
        foreach (var p in stars)
        {
            var link = new Wpf.Ui.Controls.HyperlinkButton
            {
                Content = $"#{p.Number}  {p.Name}   ·   {p.Platform} {p.Difficulty}   ·   {p.DateText}",
                Padding = new Thickness(4, 2, 4, 2), HorizontalAlignment = HorizontalAlignment.Left,
            };
            var url = p.Link;
            link.Click += (_, _) => { if (url.Length > 0) Ui.Open(url); };
            StarredList.Children.Add(link);
        }
    }
}
