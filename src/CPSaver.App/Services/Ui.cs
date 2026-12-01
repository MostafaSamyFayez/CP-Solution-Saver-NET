using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using Wpf.Ui.Appearance;
using MessageBox = Wpf.Ui.Controls.MessageBox;
using MessageBoxResult = Wpf.Ui.Controls.MessageBoxResult;

namespace CPSaver.App.Services;

/// <summary>Small UI helpers: questions, messages, opening links and folders, theme colours.</summary>
public static class Ui
{
    /// <summary>Asks a question; true when the first (primary) button is chosen.</summary>
    public static async Task<bool> ConfirmAsync(string title, string message, string yes = "Yes", string no = "Cancel")
    {
        var mb = new MessageBox { Title = title, Content = message, PrimaryButtonText = yes, CloseButtonText = no, MaxWidth = 560 };
        return await mb.ShowDialogAsync() == MessageBoxResult.Primary;
    }

    /// <summary>Three choices: Primary, Secondary or None (closed).</summary>
    public static async Task<MessageBoxResult> AskAsync(string title, object content, string primary, string secondary, string close = "Cancel")
    {
        var mb = new MessageBox { Title = title, Content = content, PrimaryButtonText = primary, SecondaryButtonText = secondary, CloseButtonText = close, MaxWidth = 600 };
        return await mb.ShowDialogAsync();
    }

    public static async Task InfoAsync(string title, string message)
    {
        var mb = new MessageBox { Title = title, Content = message, CloseButtonText = "OK", MaxWidth = 560 };
        await mb.ShowDialogAsync();
    }

    /// <summary>Opens a web page, a file or a folder with Windows.</summary>
    public static void Open(string target)
    {
        try { Process.Start(new ProcessStartInfo(target) { UseShellExecute = true }); }
        catch (Exception ex) { _ = InfoAsync("Could not open", $"{target}\n\n{ex.Message}"); }
    }

    /// <summary>Shows a file selected in Explorer.</summary>
    public static void ShowInExplorer(string path)
    {
        try { Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"") { UseShellExecute = true }); }
        catch { }
    }

    public static bool IsDark => ApplicationThemeManager.GetAppTheme() == ApplicationTheme.Dark;

    public static SolidColorBrush Brush(string hex)
    {
        var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        b.Freeze();
        return b;
    }

    /// <summary>A brush from the current theme (e.g. "TextFillColorSecondaryBrush"), or a fallback.</summary>
    public static Brush ThemeBrush(string key, string fallback = "#808080") =>
        Application.Current.TryFindResource(key) as Brush ?? Brush(fallback);
}
