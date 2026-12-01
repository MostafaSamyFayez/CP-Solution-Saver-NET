using Microsoft.Win32;

namespace CPSaver.App.Services;

/// <summary>"Start with Windows": a value under HKCU\...\Run (per user, no admin rights).</summary>
public static class AutoStart
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "CPSolutionSaver";

    public static bool IsEnabled()
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(RunKey);
            return k?.GetValue(ValueName) is string;
        }
        catch { return false; }
    }

    /// <summary>Turns starting with Windows on or off for this exe (it starts hidden in the tray).</summary>
    public static void Set(bool enabled)
    {
        try
        {
            using var k = Registry.CurrentUser.CreateSubKey(RunKey);
            if (enabled) k.SetValue(ValueName, $"\"{Environment.ProcessPath}\" --tray");
            else k.DeleteValue(ValueName, false);
        }
        catch { /* not critical */ }
    }

    /// <summary>After an update the exe may live in a new folder: point the Run value at it (when it is on).</summary>
    public static void RefreshPath()
    {
        if (IsEnabled()) Set(true);
    }
}
