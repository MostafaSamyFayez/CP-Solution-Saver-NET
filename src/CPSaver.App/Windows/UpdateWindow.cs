using System.Windows;
using System.Windows.Controls;
using CPSaver.App.Services;
using Velopack;

namespace CPSaver.App.Windows;

/// <summary>"Version X is available": the release notes, Update now / Later / Skip this version, and the download progress.</summary>
public sealed class UpdateWindow : DialogWindow
{
    private readonly UpdateInfo _update;
    private readonly ProgressBar _progress = new() { Height = 6, Margin = new Thickness(0, 14, 0, 0), Visibility = Visibility.Collapsed, Maximum = 100 };
    private readonly Wpf.Ui.Controls.TextBlock _state;

    private UpdateWindow(UpdateInfo update) : base("Update available", 600)
    {
        _update = update;
        var v = update.TargetFullRelease.Version.ToString();
        Body.Children.Add(Text($"CP Solution Saver {v} is available", Wpf.Ui.Controls.FontTypography.Subtitle));
        Body.Children.Add(Hint($"You have {Updater.CurrentVersion}. Updating takes a few seconds: your settings, templates and solutions are kept.", 4));
        var notes = (update.TargetFullRelease.NotesMarkdown ?? "").Trim();
        if (notes.Length > 0)
        {
            Body.Children.Add(Text("What's new", Wpf.Ui.Controls.FontTypography.BodyStrong, 14));
            Body.Children.Add(new TextBox
            {
                Text = notes, IsReadOnly = true, TextWrapping = TextWrapping.Wrap, MaxHeight = 260, MinHeight = 80,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 6, 0, 0),
            });
        }
        Body.Children.Add(_progress);
        _state = Hint("", 6);
        Body.Children.Add(_state);
        AddButton("Skip this version", () => { App.Config.SkippedVersion = v; try { App.Config.Save(); } catch { } DialogResult = false; });
        AddButton("Later", () => DialogResult = false);
        AddButton("Update now", UpdateNow, primary: true);
    }

    private async void UpdateNow()
    {
        foreach (var b in Buttons.Children.OfType<Button>()) b.IsEnabled = false;
        _progress.Visibility = Visibility.Visible;
        _state.Text = "Downloading...";
        try
        {
            await Updater.DownloadAndRestartAsync(_update, p => Dispatcher.BeginInvoke(() => { _progress.Value = p; _state.Text = $"Downloading... {p}%"; }));
        }
        catch (Exception ex)
        {
            _state.Text = "The update failed: " + ex.Message;
            foreach (var b in Buttons.Children.OfType<Button>()) b.IsEnabled = true;
        }
    }

    public static void Offer(UpdateInfo update) => new UpdateWindow(update).ShowDialog();
}
