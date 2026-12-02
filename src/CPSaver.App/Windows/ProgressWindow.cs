using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using CPSaver.App.Services;
using Wpf.Ui.Controls;
using TextBlock = Wpf.Ui.Controls.TextBlock;

namespace CPSaver.App.Windows;

/// <summary>
/// "Saving ..." with a moving bar, shown while a quick save runs (hotkey or tray). It cannot be closed
/// by the user; <see cref="Finish"/> closes it, then the result message appears.
/// </summary>
public sealed class ProgressWindow : DialogWindow
{
    private readonly TextBlock _step;
    private bool _done;

    public ProgressWindow(string title, string what) : base(title, 440)
    {
        Body.Children.Add(Text(what, FontTypography.BodyStrong, 4));
        var bar = new System.Windows.Controls.ProgressBar { IsIndeterminate = true, Height = 4, Width = 392, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 14, 0, 0) };
        Body.Children.Add(bar);
        _step = Hint("Starting...", 10);
        _step.TextWrapping = TextWrapping.NoWrap;
        _step.TextTrimming = TextTrimming.CharacterEllipsis;
        Body.Children.Add(_step);
        Buttons.Margin = new Thickness(0, 0, 0, 18);   // no buttons: just the bottom space
        SizeToContent = SizeToContent.Manual;          // a fixed, compact size (the window opens before it can measure itself)
        MinHeight = 0;                                 // the window style asks for a taller window
        Height = MaxHeight = 168;
        Closing += (_, e) => { if (!_done) e.Cancel = true; };
    }

    /// <summary>Shows the latest step (called from any thread).</summary>
    public void Step(string text)
    {
        var line = Friendly(text);
        if (line.Length == 0) return;
        Dispatcher.BeginInvoke(() => _step.Text = line);
    }

    public void Finish()
    {
        _done = true;
        Close();
    }

    /// <summary>The log line to show (its first line), or "" to keep the current one.</summary>
    internal static string Friendly(string text)
    {
        var t = (text ?? "").Trim();
        if (t.Length == 0 || t.StartsWith("Quick save ", StringComparison.Ordinal)) return "";
        if (t.StartsWith("File:", StringComparison.Ordinal)) return "Reading the practice file...";
        var nl = t.IndexOfAny(new[] { '\r', '\n' });
        return nl > 0 ? t[..nl] : t;
    }

    /// <summary>Runs <paramref name="work"/> with this window shown; keeps it up at least a moment so it does not flash.</summary>
    public static async Task<T> RunAsync<T>(string title, string what, Func<Action<string>, Task<T>> work)
    {
        var w = new ProgressWindow(title, what);
        w.Show();
        var started = DateTime.UtcNow;
        try
        {
            return await work(w.Step);
        }
        finally
        {
            var shown = DateTime.UtcNow - started;
            if (shown < TimeSpan.FromMilliseconds(700)) await Task.Delay(TimeSpan.FromMilliseconds(700) - shown);
            w.Finish();
        }
    }
}
