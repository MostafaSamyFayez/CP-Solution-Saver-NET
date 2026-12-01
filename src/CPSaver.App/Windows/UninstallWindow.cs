using System.Windows;
using System.Windows.Controls;
using CPSaver.App.Services;
using CPSaver.Core;

namespace CPSaver.App.Windows;

/// <summary>"Uninstall CP Solution Saver?" with the choice to keep or delete the settings.</summary>
public sealed class UninstallWindow : DialogWindow
{
    private readonly CheckBox _delete = new() { Margin = new Thickness(0, 14, 0, 0) };

    private UninstallWindow() : base("Uninstall CP Solution Saver", 520)
    {
        Body.Children.Add(Text("CP Solution Saver will be removed from this PC: the app, its Start Menu and desktop shortcuts, and starting with Windows."));
        Body.Children.Add(Hint("Your solutions repo is not touched.", 8));
        _delete.Content = "Also delete my settings, templates and backups";
        Body.Children.Add(_delete);
        Body.Children.Add(Hint("Keep them if you may install the app again: it will remember your folders and options. They are in " + AppPaths.DataDir, 4));
        AddButton("Cancel", () => DialogResult = false);
        AddButton("Uninstall", () => DialogResult = true, primary: true);
    }

    public static void Run()
    {
        var w = new UninstallWindow();
        if (w.ShowDialog() != true) return;
        if (!Updater.Uninstall(w._delete.IsChecked == true))
        {
            _ = Ui.InfoAsync("Not installed", "This copy runs from source (it was not installed with Setup.exe), so there is nothing to uninstall.");
            return;
        }
        App.Current.ExitApp();
    }
}
