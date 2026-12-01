using System.Windows;
using System.Windows.Controls;
using TextBox = Wpf.Ui.Controls.TextBox;

namespace CPSaver.App.Windows;

/// <summary>Asks for one line of text (a repo name, a link ...), optionally with a check box.</summary>
public sealed class InputWindow : DialogWindow
{
    private readonly TextBox _box = new() { Margin = new Thickness(0, 12, 0, 0) };
    private readonly CheckBox? _check;

    private InputWindow(string title, string message, string value, string placeholder, string ok, string? checkText, bool checkValue) : base(title, 540)
    {
        Body.Children.Add(Text(message));
        _box.Text = value;
        _box.PlaceholderText = placeholder;
        Body.Children.Add(_box);
        if (checkText is not null)
        {
            _check = new CheckBox { Content = checkText, IsChecked = checkValue, Margin = new Thickness(0, 10, 0, 0) };
            Body.Children.Add(_check);
        }
        AddButton("Cancel", () => DialogResult = false);
        AddButton(ok, () => { if (_box.Text.Trim().Length > 0) DialogResult = true; }, primary: true);
        Loaded += (_, _) => { _box.Focus(); _box.SelectAll(); };
    }

    /// <summary>Returns the text (trimmed) and the check box, or null when cancelled.</summary>
    public static (string Text, bool Checked)? Ask(string title, string message, string value = "", string placeholder = "", string ok = "OK", string? checkText = null, bool checkValue = false)
    {
        var w = new InputWindow(title, message, value, placeholder, ok, checkText, checkValue);
        return w.ShowDialog() == true ? (w._box.Text.Trim(), w._check?.IsChecked == true) : null;
    }
}
