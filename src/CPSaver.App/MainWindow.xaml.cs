using System.Windows;
using CPSaver.App.Pages;
using Wpf.Ui.Controls;

namespace CPSaver.App;

/// <summary>The app window: a side menu with the pages (Save, Solved problems, Analytics, Templates, Settings).</summary>
public partial class MainWindow : FluentWindow
{
    public MainWindow()
    {
        InitializeComponent();
    }

    /// <summary>Shows the window on a page: save, solved, analytics, templates, settings.</summary>
    public void ShowPage(string page)
    {
        var type = page switch
        {
            "solved" => typeof(SolvedPage),
            "analytics" => typeof(AnalyticsPage),
            "templates" => typeof(TemplatesPage),
            "settings" or "welcome" or "update" => typeof(SettingsPage),
            _ => typeof(SavePage),
        };
        if (!IsVisible) Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
        Topmost = true; Topmost = false;   // come to the front even when another app has the focus
        Dispatcher.BeginInvoke(() => Nav.Navigate(type));
    }
}
