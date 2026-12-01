using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace CPSaver.App.Services;

/// <summary>System-wide hotkeys (RegisterHotKey) on a hidden message window.</summary>
public sealed class Hotkeys : IDisposable
{
    [DllImport("user32.dll", SetLastError = true)] private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint vk);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    public const uint Alt = 0x1, Ctrl = 0x2, Shift = 0x4, NoRepeat = 0x4000;
    private const int WM_HOTKEY = 0x0312;

    private readonly HwndSource _window;
    private readonly Dictionary<int, string> _commands = new();
    private int _nextId = 0xB000;

    /// <summary>Raised on the UI thread with the command of the pressed hotkey.</summary>
    public event Action<string>? Pressed;

    public Hotkeys()
    {
        _window = new HwndSource(new HwndSourceParameters("CPSolutionSaverHotkeys") { Width = 0, Height = 0, WindowStyle = 0, ParentWindow = new IntPtr(-3) /* message-only */ });
        _window.AddHook(WndProc);
    }

    /// <summary>Registers Ctrl/Alt/Shift + key for a command. Returns false when another program already uses it.</summary>
    public bool Add(string command, uint modifiers, char key)
    {
        var id = _nextId++;
        if (!RegisterHotKey(_window.Handle, id, modifiers | NoRepeat, char.ToUpperInvariant(key))) return false;
        _commands[id] = command;
        return true;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY && _commands.TryGetValue(wParam.ToInt32(), out var cmd))
        {
            handled = true;
            Pressed?.Invoke(cmd);
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        foreach (var id in _commands.Keys) UnregisterHotKey(_window.Handle, id);
        _commands.Clear();
        _window.Dispose();
    }
}
