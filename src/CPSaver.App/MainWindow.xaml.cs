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

    private SavePage? FindSavePage()
    {
        // the page shown now, if it is the save page
        static IEnumerable<DependencyObject> Walk(DependencyObject d)
        {
            for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(d); i++)
            {
                var c = System.Windows.Media.VisualTreeHelper.GetChild(d, i);
                yield return c;
                foreach (var x in Walk(c)) yield return x;
            }
        }
        return Walk(Nav).OfType<SavePage>().FirstOrDefault(p => p.IsVisible);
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
        // the save page reads the practice file again when it is opened again
        if (type == typeof(SavePage) && FindSavePage() is SavePage sp) { sp.Reload(); return; }
        Dispatcher.BeginInvoke(() => Nav.Navigate(type));
    }
}
