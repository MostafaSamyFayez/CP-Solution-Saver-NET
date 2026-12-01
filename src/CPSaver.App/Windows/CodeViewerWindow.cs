using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CPSaver.App.Controls;
using CPSaver.App.Services;
using CPSaver.Core;
using Wpf.Ui.Controls;
using Button = Wpf.Ui.Controls.Button;
using TextBlock = Wpf.Ui.Controls.TextBlock;

namespace CPSaver.App.Windows;

/// <summary>A solution in a big window: coloured code, line numbers, light/dark, zoom, copy.</summary>
public sealed class CodeViewerWindow : FluentWindow
{
    private readonly CodeEditor _editor = new() { IsReadOnly = true };
    private readonly string _code;

    private CodeViewerWindow(SavedSolution s)
    {
        Title = $"{s.Name} - CP Solution Saver";
        Width = 1000; Height = 760; MinWidth = 600; MinHeight = 400;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ExtendsContentIntoTitleBar = true; WindowBackdropType = WindowBackdropType.Mica;
        _code = File.Exists(s.FullPath) ? File.ReadAllText(s.FullPath) : "";

        var root = new DockPanel();
        var bar = new TitleBar { Title = Title };
        DockPanel.SetDock(bar, Dock.Top); root.Children.Add(bar);

        var head = new DockPanel { Margin = new Thickness(20, 4, 20, 10) };
        var titles = new StackPanel();
        titles.Children.Add(new TextBlock { Text = $"#{s.Number}  {s.Name}" + (s.Starred ? "  ★" : ""), FontTypography = FontTypography.Subtitle });
        var meta = string.Join("   ·   ", new[] { s.Platform, s.Difficulty, s.Level, s.Language, $"{_code.Split('\n').Length} lines", s.DateSolved, s.RelPath }.Where(x => x.Length > 0));
        var m = new TextBlock { Text = meta, FontTypography = FontTypography.Caption };
        m.SetResourceReference(ForegroundProperty, "TextFillColorSecondaryBrush");
        titles.Children.Add(m);
        head.Children.Add(titles);
        DockPanel.SetDock(head, Dock.Top); root.Children.Add(head);

        var tools = new WrapPanel { Margin = new Thickness(20, 10, 20, 16) };
        var copy = new Button { Content = "Copy code", Appearance = ControlAppearance.Primary, Icon = new SymbolIcon { Symbol = SymbolRegular.Copy24 }, Margin = new Thickness(0, 0, 8, 0) };
        copy.Click += (_, _) =>
        {
            var t = _editor.SelectionLength > 0 ? _editor.SelectedText : _code;
            try { Clipboard.SetDataObject(t.Replace("\r\n", "\n").Replace("\n", "\r\n"), true); copy.Content = _editor.SelectionLength > 0 ? "Copied selection" : "Copied!"; }
            catch (Exception ex) { copy.Content = "Copy failed: " + ex.Message; }
        };
        var lines = new CheckBox { Content = "Line numbers", IsChecked = App.Config.CodeViewerLineNumbers, Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        lines.Click += (_, _) => { _editor.ShowLineNumbers = lines.IsChecked == true; App.Config.CodeViewerLineNumbers = _editor.ShowLineNumbers; SaveCfg(); };
        var dark = new CheckBox { Content = "Dark", IsChecked = App.Config.CodeViewerDark || Ui.IsDark, Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        dark.Click += (_, _) => { _editor.Dark = dark.IsChecked == true; App.Config.CodeViewerDark = _editor.Dark; SaveCfg(); };
        var smaller = new Button { Content = "A-", Margin = new Thickness(16, 0, 0, 0), MinWidth = 40 };
        smaller.Click += (_, _) => _editor.FontSize = Math.Max(8, _editor.FontSize - 1);
        var bigger = new Button { Content = "A+", Margin = new Thickness(4, 0, 0, 0), MinWidth = 40 };
        bigger.Click += (_, _) => _editor.FontSize = Math.Min(40, _editor.FontSize + 1);
        var hint = new TextBlock { Text = "Ctrl+wheel zooms", FontTypography = FontTypography.Caption, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
        hint.SetResourceReference(ForegroundProperty, "TextFillColorSecondaryBrush");
        var page = new Button { Content = "Problem page", Icon = new SymbolIcon { Symbol = SymbolRegular.Globe24 }, Margin = new Thickness(16, 0, 0, 0), IsEnabled = s.Link.Length > 0 };
        page.Click += (_, _) => Ui.Open(s.Link);
        var open = new Button { Content = "Open file", Icon = new SymbolIcon { Symbol = SymbolRegular.Open24 }, Margin = new Thickness(8, 0, 0, 0) };
        open.Click += (_, _) => Ui.Open(s.FullPath);
        var close = new Button { Content = "Close", Margin = new Thickness(8, 0, 0, 0), MinWidth = 80 };
        close.Click += (_, _) => Close();
        foreach (var c in new UIElement[] { copy, lines, dark, smaller, bigger, hint, page, open, close }) tools.Children.Add(c);
        DockPanel.SetDock(tools, Dock.Bottom); root.Children.Add(tools);

        var border = new Border { Margin = new Thickness(20, 0, 20, 0), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), ClipToBounds = true, Child = _editor };
        border.SetResourceReference(Border.BorderBrushProperty, "ControlStrokeColorDefaultBrush");
        root.Children.Add(border);
        Content = root;

        _editor.Dark = dark.IsChecked == true;
        _editor.ShowLineNumbers = lines.IsChecked == true;
        _editor.Show(_code, s.Language);
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
        Loaded += (_, _) => _editor.Focus();
    }

    private static void SaveCfg() { try { App.Config.Save(); } catch { } }

    public static void Open(SavedSolution s)
    {
        var w = new CodeViewerWindow(s);
        w.Show();
    }
}
