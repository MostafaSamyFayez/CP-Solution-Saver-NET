using System.Windows;
using WinForms = System.Windows.Forms;

namespace CPSaver.App.Services;

/// <summary>The icon next to the clock, with the app's menu. Double-click opens the save page.</summary>
public sealed class TrayIcon : IDisposable
{
    private readonly WinForms.NotifyIcon _icon;

    /// <summary>Raised on the UI thread with the chosen command.</summary>
    public event Action<string>? Command;

    public TrayIcon()
    {
        var menu = new WinForms.ContextMenuStrip { ShowImageMargin = false };
        void Add(string text, string cmd, bool bold = false)
        {
            var item = new WinForms.ToolStripMenuItem(text);
            if (bold) item.Font = new System.Drawing.Font(item.Font, System.Drawing.FontStyle.Bold);
            item.Click += (_, _) => Command?.Invoke(cmd);
            menu.Items.Add(item);
        }
        Add("Save solution...\tCtrl+Alt+Shift+S", "open", true);
        Add("Quick save\tCtrl+Alt+Shift+F", "quick");
        Add("Solved problems...\tCtrl+Alt+Shift+B", "browse");
        Add("Analytics", "report");
        menu.Items.Add(new WinForms.ToolStripSeparator());
        Add("Templates...", "templates");
        Add("Settings...", "settings");
        Add("How to use...", "welcome");
        Add("Check for updates...", "update");
        menu.Items.Add(new WinForms.ToolStripSeparator());
        Add("Exit", "exit");

        var iconStream = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/app.ico"))?.Stream;
        _icon = new WinForms.NotifyIcon
        {
            Icon = iconStream is not null ? new System.Drawing.Icon(iconStream) : System.Drawing.SystemIcons.Application,
            Text = "CP Solution Saver",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _icon.MouseDoubleClick += (_, e) => { if (e.Button == WinForms.MouseButtons.Left) Command?.Invoke("open"); };
    }

    /// <summary>A Windows notification from the tray icon.</summary>
    public void ShowBalloon(string title, string text, bool error = false)
    {
        _icon.ShowBalloonTip(6000, title, string.IsNullOrWhiteSpace(text) ? " " : text, error ? WinForms.ToolTipIcon.Error : WinForms.ToolTipIcon.Info);
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }
}
