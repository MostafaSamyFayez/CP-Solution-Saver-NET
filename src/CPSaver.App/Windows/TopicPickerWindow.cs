using System.Windows;
using System.Windows.Controls;
using CPSaver.Core;
using TextBox = Wpf.Ui.Controls.TextBox;

namespace CPSaver.App.Windows;

/// <summary>Pick topics: the ones you used before (most used first) plus the common Codeforces tags.</summary>
public sealed class TopicPickerWindow : DialogWindow
{
    private static readonly string[] Common =
    {
        "implementation", "math", "greedy", "dp", "data structures", "brute force", "constructive algorithms", "graphs", "sortings",
        "binary search", "dfs and similar", "trees", "strings", "number theory", "combinatorics", "two pointers", "bitmasks",
        "geometry", "dsu", "shortest paths", "probabilities", "divide and conquer", "hashing", "games", "interactive",
        "matrices", "string suffix structures", "graph matchings", "flows", "prefix sums", "sliding window", "stack", "queue",
        "heap", "hash table", "array", "linked list", "recursion", "backtracking", "simulation", "sorting", "counting",
    };

    private readonly WrapPanel _boxes = new();
    private readonly TextBox _search = new() { PlaceholderText = "Search or type a new topic and press Enter", Margin = new Thickness(0, 0, 0, 10) };
    private readonly HashSet<string> _selected;
    public List<string> Result { get; private set; } = new();

    private TopicPickerWindow(IEnumerable<string> selected, string? repoPath) : base("Topics", 640)
    {
        _selected = new HashSet<string>(selected.Select(s => s.Trim().ToLowerInvariant()).Where(s => s.Length > 0));
        var used = new List<string>();
        try { if (!string.IsNullOrEmpty(repoPath)) used = SolutionRepo.AllTopics(repoPath).Select(t => t.Topic).ToList(); } catch { }
        var all = _selected.Concat(used).Concat(Common).Distinct().ToList();
        Body.Children.Add(_search);
        var scroll = new ScrollViewer { Content = _boxes, MaxHeight = 380, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        Body.Children.Add(scroll);
        foreach (var t in all) AddBox(t);
        _search.TextChanged += (_, _) => Filter();
        _search.KeyDown += (_, e) =>
        {
            if (e.Key != System.Windows.Input.Key.Enter) return;
            var t = _search.Text.Trim().ToLowerInvariant();
            if (t.Length == 0) return;
            if (!_boxes.Children.OfType<CheckBox>().Any(c => (string)c.Content == t)) AddBox(t, insertFirst: true);
            _selected.Add(t);
            foreach (var c in _boxes.Children.OfType<CheckBox>()) if ((string)c.Content == t) c.IsChecked = true;
            _search.Text = "";
            e.Handled = true;
        };
        AddButton("Clear", () => { _selected.Clear(); foreach (var c in _boxes.Children.OfType<CheckBox>()) c.IsChecked = false; });
        AddButton("Cancel", () => DialogResult = false);
        AddButton("OK", () => { Result = OrderedSelection(); DialogResult = true; }, primary: true);
        Loaded += (_, _) => _search.Focus();
    }

    private void AddBox(string topic, bool insertFirst = false)
    {
        var cb = new CheckBox { Content = topic, IsChecked = _selected.Contains(topic), Margin = new Thickness(0, 2, 14, 2), MinWidth = 180 };
        cb.Checked += (_, _) => _selected.Add(topic);
        cb.Unchecked += (_, _) => _selected.Remove(topic);
        if (insertFirst) _boxes.Children.Insert(0, cb); else _boxes.Children.Add(cb);
    }

    private void Filter()
    {
        var q = _search.Text.Trim().ToLowerInvariant();
        foreach (var c in _boxes.Children.OfType<CheckBox>())
            c.Visibility = q.Length == 0 || ((string)c.Content).Contains(q) ? Visibility.Visible : Visibility.Collapsed;
    }

    private List<string> OrderedSelection() =>
        _boxes.Children.OfType<CheckBox>().Where(c => c.IsChecked == true).Select(c => (string)c.Content).ToList();

    /// <summary>Shows the picker; returns the chosen topics or null when cancelled.</summary>
    public static List<string>? Pick(IEnumerable<string> selected, string? repoPath)
    {
        var w = new TopicPickerWindow(selected, repoPath);
        return w.ShowDialog() == true ? w.Result : null;
    }
}
