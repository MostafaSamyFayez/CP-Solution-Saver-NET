using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Wpf.Ui.Controls;
using Button = Wpf.Ui.Controls.Button;
using TextBlock = Wpf.Ui.Controls.TextBlock;

namespace CPSaver.App.Windows;

/// <summary>Base for the app's small windows: Fluent look, title bar, a body and a button row.</summary>
public class DialogWindow : FluentWindow
{
    protected readonly StackPanel Body = new() { Margin = new Thickness(24, 4, 24, 0) };
    protected readonly StackPanel Buttons = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(24, 16, 24, 20) };

    public DialogWindow(string title, double width = 520)
    {
        Title = title;
        Width = width;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ExtendsContentIntoTitleBar = true;
        WindowBackdropType = WindowBackdropType.Mica;
        ShowInTaskbar = false;
        var owner = Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive && w != this);
        if (owner is not null) Owner = owner;
        else
        {
            // opened from the tray, a hotkey or a timer: come to the front instead of opening behind other apps
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ShowInTaskbar = true;
            Topmost = true;
            ContentRendered += (_, _) => { Activate(); Topmost = false; };
        }

        var root = new DockPanel();
        var bar = new TitleBar { Title = title, ShowMaximize = false, ShowMinimize = false };
        DockPanel.SetDock(bar, Dock.Top);
        root.Children.Add(bar);
        DockPanel.SetDock(Buttons, Dock.Bottom);
        root.Children.Add(Buttons);
        root.Children.Add(Body);
        Content = root;
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape) return;
            try { DialogResult = false; }            // shown with ShowDialog
            catch (InvalidOperationException) { Close(); }   // shown with Show
        };
    }

    protected static TextBlock Text(string text, FontTypography typo = FontTypography.Body, double top = 0) =>
        new() { Text = text, FontTypography = typo, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, top, 0, 0) };

    protected static TextBlock Hint(string text, double top = 4)
    {
        var t = Text(text, FontTypography.Caption, top);
        t.SetResourceReference(ForegroundProperty, "TextFillColorSecondaryBrush");
        return t;
    }

    protected Button AddButton(string text, Action onClick, bool primary = false)
    {
        var b = new Button { Content = text, MinWidth = 96, Margin = new Thickness(8, 0, 0, 0), Appearance = primary ? ControlAppearance.Primary : ControlAppearance.Secondary, IsDefault = primary };
        b.Click += (_, _) => onClick();
        Buttons.Children.Add(b);
        return b;
    }
}
