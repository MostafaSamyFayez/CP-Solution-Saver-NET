using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CPSaver.App.Pages;
using CPSaver.App.Services;
using CPSaver.Core;
using Microsoft.Win32;
using Wpf.Ui.Controls;
using Button = Wpf.Ui.Controls.Button;
using TextBlock = Wpf.Ui.Controls.TextBlock;

namespace CPSaver.App.Windows;

/// <summary>
/// First start: a short tour (what the app does, the hotkeys) and the setup (practice file,
/// solutions folder, git name). "How to use" shows the tour pages only.
/// </summary>
public sealed class SetupWindow : FluentWindow
{
    private readonly bool _tourOnly;
    private readonly ContentControl _page = new();
    private readonly TextBlock _step = new() { FontTypography = FontTypography.Caption, VerticalAlignment = VerticalAlignment.Center };
    private readonly Button _back = new() { Content = "Back", MinWidth = 96 };
    private readonly Button _next = new() { Content = "Next", MinWidth = 110, Appearance = ControlAppearance.Primary, Margin = new Thickness(8, 0, 0, 0) };
    private readonly List<Func<FrameworkElement>> _pages = new();
    private int _index;

    private SetupWindow(bool tourOnly)
    {
        _tourOnly = tourOnly;
        Title = tourOnly ? "How to use CP Solution Saver" : "Welcome to CP Solution Saver";
        Width = 760; Height = 560; ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ExtendsContentIntoTitleBar = true; WindowBackdropType = WindowBackdropType.Mica;

        _pages.Add(WelcomePage);
        _pages.Add(HotkeysPage);
        if (!tourOnly) { _pages.Add(PracticePage); _pages.Add(RepoPage); }
        _pages.Add(DonePage);

        var root = new DockPanel();
        var bar = new TitleBar { Title = Title, ShowMaximize = false, ShowMinimize = false };
        DockPanel.SetDock(bar, Dock.Top); root.Children.Add(bar);
        var nav = new DockPanel { Margin = new Thickness(32, 8, 32, 22) };
        _step.SetResourceReference(ForegroundProperty, "TextFillColorSecondaryBrush");
        nav.Children.Add(_step);
        var right = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        right.Children.Add(_back); right.Children.Add(_next);
        DockPanel.SetDock(right, Dock.Right); nav.Children.Insert(0, right);
        DockPanel.SetDock(nav, Dock.Bottom); root.Children.Add(nav);
        _page.Margin = new Thickness(32, 8, 32, 0);
        root.Children.Add(_page);
        Content = root;

        _back.Click += (_, _) => Go(_index - 1);
        _next.Click += (_, _) => Next();
        Go(0);
    }

    private void Go(int i)
    {
        _index = Math.Clamp(i, 0, _pages.Count - 1);
        _page.Content = _pages[_index]();
        _back.Visibility = _index == 0 ? Visibility.Hidden : Visibility.Visible;
        _next.Content = _index == _pages.Count - 1 ? (_tourOnly ? "Close" : "Start") : "Next";
        _step.Text = $"{_index + 1} / {_pages.Count}";
    }

    private void Next()
    {
        if (_index < _pages.Count - 1) { Go(_index + 1); return; }
        App.Config.TutorialShown = true;
        try { App.Config.Save(); } catch { }
        Close();
    }

    // ------------------------------------------------------------------ pages

    private static TextBlock H(string t) => new() { Text = t, FontTypography = FontTypography.Subtitle, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) };
    private static TextBlock P(string t, double top = 6) => new() { Text = t, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, top, 0, 0), FontSize = 14 };
    private static TextBlock Muted(string t, double top = 6)
    {
        var x = new TextBlock { Text = t, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, top, 0, 0), FontTypography = FontTypography.Caption };
        x.SetResourceReference(ForegroundProperty, "TextFillColorSecondaryBrush");
        return x;
    }

    private static FrameworkElement Row(SymbolRegular icon, string title, string text)
    {
        var g = new Grid { Margin = new Thickness(0, 10, 0, 0) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(44) });
        g.ColumnDefinitions.Add(new ColumnDefinition());
        var i = new SymbolIcon { Symbol = icon, FontSize = 24, VerticalAlignment = VerticalAlignment.Top };
        i.SetResourceReference(ForegroundProperty, "AccentTextFillColorPrimaryBrush");
        g.Children.Add(i);
        var s = new StackPanel();
        s.Children.Add(new TextBlock { Text = title, FontTypography = FontTypography.BodyStrong });
        s.Children.Add(Muted(text, 2));
        Grid.SetColumn(s, 1); g.Children.Add(s);
        return g;
    }

    private FrameworkElement WelcomePage()
    {
        var s = new StackPanel();
        s.Children.Add(H("Save every accepted solution with one keystroke"));
        s.Children.Add(P("Write your solution in your practice file (main.cpp, main.py ...) with a small header at the top. When it is accepted, press a hotkey: CP Solution Saver puts it in your solutions repo, tidies the header, updates your README progress, commits and pushes to GitHub."));
        s.Children.Add(Row(SymbolRegular.DocumentText24, "The header", "/*\n * Problem Name: Watermelon\n * Problem Link: https://codeforces.com/problemset/problem/4/A\n */\nOnly the link is required: name, difficulty and topics are looked up for Codeforces, LeetCode, AtCoder and CSES."));
        s.Children.Add(Row(SymbolRegular.Folder24, "Your solutions repo", "Codeforces/4A_Watermelon.cpp, LeetCode/0001_Two_Sum.py ... plus README progress and indexes by platform, topic and difficulty. Works without GitHub too."));
        return s;
    }

    private FrameworkElement HotkeysPage()
    {
        var s = new StackPanel();
        s.Children.Add(H("Hotkeys (they work in any app)"));
        s.Children.Add(Row(SymbolRegular.Save24, "Ctrl + Alt + Shift + S   -   Save solution", "Opens the save form with everything read from your file. Check it and press Save (Ctrl+S)."));
        s.Children.Add(Row(SymbolRegular.Flash24, "Ctrl + Alt + Shift + F   -   Quick save", "Saves the practice file you edited last right away, no window. A message tells you what happened."));
        s.Children.Add(Row(SymbolRegular.TaskListLtr24, "Ctrl + Alt + Shift + B   -   Solved problems", "Search, filter, sort and star your solutions; double-click one to read its code; load one back to review it."));
        s.Children.Add(Muted("The app lives in the tray next to the clock (right-click it for the menu). Analytics shows your progress: streaks, calendar, levels, topics.", 16));
        return s;
    }

    private TextBlock? _practiceState;
    private FrameworkElement PracticePage()
    {
        var s = new StackPanel();
        s.Children.Add(H("Your practice file"));
        s.Children.Add(P("The file you write solutions in. Choose it, or create a new one from a template. You can add one per language later in Settings."));
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 0) };
        var choose = new Button { Content = "Choose a file...", Icon = new SymbolIcon { Symbol = SymbolRegular.DocumentSearch24 } };
        var create = new Button { Content = "Create main.cpp / main.py...", Icon = new SymbolIcon { Symbol = SymbolRegular.DocumentAdd24 }, Margin = new Thickness(8, 0, 0, 0) };
        buttons.Children.Add(choose); buttons.Children.Add(create);
        s.Children.Add(buttons);
        _practiceState = Muted("", 12);
        s.Children.Add(_practiceState);
        void Refresh() => _practiceState!.Text = App.Config.PracticeFiles.Count > 0 ? "Practice files:\n" + string.Join("\n", App.Config.PracticeFiles) : "None chosen yet.";
        choose.Click += (_, _) =>
        {
            var dlg = new OpenFileDialog { Title = "Choose your practice file", Filter = "Source files|" + string.Join(";", Languages.SourceExtensions.Select(x => "*" + x)) + "|All files|*.*" };
            if (dlg.ShowDialog() == true) { SettingsPage.AddPracticeFile(dlg.FileName); Templates.AddHeaderFields(dlg.FileName); Refresh(); }
        };
        create.Click += (_, _) =>
        {
            var dlg = new SaveFileDialog { Title = "Create a practice file", FileName = "main.cpp", Filter = "C++ (*.cpp)|*.cpp|C (*.c)|*.c|Python (*.py)|*.py|Java (*.java)|*.java" };
            if (dlg.ShowDialog() != true) return;
            try { if (!File.Exists(dlg.FileName)) Templates.ResetPracticeFile(dlg.FileName, App.Config); SettingsPage.AddPracticeFile(dlg.FileName); Refresh(); }
            catch (Exception ex) { _ = Ui.InfoAsync("Could not create the file", ex.Message); }
        };
        Refresh();
        return s;
    }

    private TextBlock? _repoState;
    private FrameworkElement RepoPage()
    {
        var s = new StackPanel();
        s.Children.Add(H("Where your solutions go"));
        s.Children.Add(P("Choose your solutions repo folder, or an empty folder: it becomes a new git repo on the first save (GitHub is optional; connect it any time in Settings)."));
        var buttons = new WrapPanel { Margin = new Thickness(0, 14, 0, 0) };
        var choose = new Button { Content = "Choose a folder...", Icon = new SymbolIcon { Symbol = SymbolRegular.FolderOpen24 }, Margin = new Thickness(0, 0, 8, 6) };
        var git = new Button { Content = "Git name and email...", Icon = new SymbolIcon { Symbol = SymbolRegular.Person24 }, Margin = new Thickness(0, 0, 8, 6) };
        buttons.Children.Add(choose); buttons.Children.Add(git);
        s.Children.Add(buttons);
        _repoState = Muted("", 10);
        s.Children.Add(_repoState);
        void Refresh()
        {
            var id = Git.Identity(App.Config.RepoPath);
            var gitLine = !Git.IsAvailable() ? "Git is not installed: get it from https://git-scm.com/download/win, then come back."
                : id.Ok ? $"Git signs your saves as {id.Name} <{id.Email}>." : "Git does not know your name and email yet (it asks on the first save, or click the button).";
            _repoState!.Text = (App.Config.RepoPath.Length > 0 ? "Solutions folder: " + App.Config.RepoPath : "No folder chosen yet.") + "\n" + gitLine;
        }
        choose.Click += (_, _) =>
        {
            var dlg = new OpenFolderDialog { Title = "Choose your solutions folder" };
            if (dlg.ShowDialog() == true && SettingsPage.UseRepoFolder(dlg.FolderName)) Refresh();
        };
        git.Click += (_, _) => { GitIdentityWindow.Edit(); Refresh(); };
        Refresh();
        return s;
    }

    private FrameworkElement DonePage()
    {
        var s = new StackPanel();
        s.Children.Add(H(_tourOnly ? "Good to know" : "All set"));
        var problems = App.Config.Validate();
        if (!_tourOnly && problems.Count > 0) s.Children.Add(P("Still missing (you can finish it in Settings):\n" + string.Join("\n", problems)));
        s.Children.Add(Row(SymbolRegular.Star24, "Stars and levels", "Star a problem to find it again; Easy / Medium / Hard come from LeetCode or the rating (cut-offs in Settings)."));
        s.Children.Add(Row(SymbolRegular.DocumentCopy24, "Templates", "After saving, your practice file is reset to a template of your choice (Templates page)."));
        s.Children.Add(Row(SymbolRegular.ArrowSync24, "Updates", "The app checks for new versions and asks before updating. Uninstall from Settings or Windows Settings > Apps."));
        s.Children.Add(Muted("See this again: tray menu > How to use, or Settings > How to use.", 16));
        return s;
    }

    // ------------------------------------------------------------------ entry points

    /// <summary>The setup after installing (or when nothing is set up yet).</summary>
    public static void ShowSetup() => new SetupWindow(false).ShowDialog();

    /// <summary>The tour only (How to use).</summary>
    public static void ShowTour() => new SetupWindow(true).ShowDialog();
}
