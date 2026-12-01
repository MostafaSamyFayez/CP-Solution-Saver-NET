using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Wpf.Ui.Controls;
using Button = Wpf.Ui.Controls.Button;
using TextBlock = Wpf.Ui.Controls.TextBlock;

namespace CPSaver.App;

/// <summary>A small message in the middle of the screen (quick save results, errors).</summary>
public sealed class ResultWindow : FluentWindow
{
    private ResultWindow(string title, IEnumerable<string> lines, bool success, string? logFile)
    {
        Title = "CP Solution Saver";
        Width = 520;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ExtendsContentIntoTitleBar = true;
        WindowBackdropType = WindowBackdropType.Mica;
        Topmost = true;
        ShowInTaskbar = true;

        var root = new StackPanel { Margin = new Thickness(24, 16, 24, 20) };
        var head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 12) };
        head.Children.Add(new SymbolIcon
        {
            Symbol = success ? SymbolRegular.CheckmarkCircle24 : SymbolRegular.ErrorCircle24,
            Filled = true,
            FontSize = 28,
            Foreground = new SolidColorBrush(success ? Color.FromRgb(0x10, 0x7C, 0x10) : Color.FromRgb(0xC4, 0x2B, 0x1C)),
            Margin = new Thickness(0, 0, 12, 0),
            VerticalAlignment = VerticalAlignment.Center,
        });
        head.Children.Add(new TextBlock { Text = title, FontTypography = FontTypography.Subtitle, TextWrapping = TextWrapping.Wrap, MaxWidth = 420, VerticalAlignment = VerticalAlignment.Center });
        root.Children.Add(head);
        foreach (var l in lines)
            root.Children.Add(new TextBlock { Text = l, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 2) });

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 18, 0, 0) };
        if (!string.IsNullOrEmpty(logFile) && File.Exists(logFile))
        {
            var log = new Button { Content = "Open log", Margin = new Thickness(0, 0, 8, 0) };
            log.Click += (_, _) => Process.Start(new ProcessStartInfo(logFile) { UseShellExecute = true });
            buttons.Children.Add(log);
        }
        var ok = new Button { Content = "OK", Appearance = ControlAppearance.Primary, MinWidth = 90, IsDefault = true, IsCancel = true };
        ok.Click += (_, _) => Close();
        buttons.Children.Add(ok);
        root.Children.Add(buttons);

        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var bar = new TitleBar { Title = "CP Solution Saver", ShowMaximize = false, ShowMinimize = false };
        grid.Children.Add(bar);
        Grid.SetRow(root, 1);
        grid.Children.Add(root);
        Content = grid;
    }

    public static void Display(string title, IEnumerable<string> lines, bool success, string? logFile)
    {
        var w = new ResultWindow(title, lines, success, logFile);
        w.Show();
        w.Activate();
    }
}
