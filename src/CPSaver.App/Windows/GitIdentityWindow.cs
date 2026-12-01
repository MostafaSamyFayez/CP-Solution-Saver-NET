using System.Windows;
using CPSaver.Core;
using TextBox = Wpf.Ui.Controls.TextBox;

namespace CPSaver.App.Windows;

/// <summary>Asks for the name and email git records with every commit (saved once, git config --global).</summary>
public sealed class GitIdentityWindow : DialogWindow
{
    private readonly TextBox _name = new() { PlaceholderText = "Your name", Margin = new Thickness(0, 12, 0, 0) };
    private readonly TextBox _email = new() { PlaceholderText = "you@example.com", Margin = new Thickness(0, 8, 0, 0) };
    private readonly Wpf.Ui.Controls.TextBlock _error;

    private GitIdentityWindow(string why) : base("Your name for git", 500)
    {
        Body.Children.Add(Text(why));
        Body.Children.Add(Hint("Git writes them into every save (even without GitHub). Use the email of your GitHub account if you have one. Saved once for this PC."));
        var id = Git.Identity();
        _name.Text = id.Name; _email.Text = id.Email;
        Body.Children.Add(_name);
        Body.Children.Add(_email);
        _error = Text("", Wpf.Ui.Controls.FontTypography.Caption, 6);
        _error.SetResourceReference(ForegroundProperty, "SystemFillColorCriticalBrush");
        Body.Children.Add(_error);
        AddButton("Cancel", () => DialogResult = false);
        AddButton("Save", Save, primary: true);
        Loaded += (_, _) => _name.Focus();
    }

    private void Save()
    {
        try { Git.SetIdentity(_name.Text, _email.Text); DialogResult = true; }
        catch (Exception ex) { _error.Text = ex.Message; }
    }

    /// <summary>Makes sure git knows a name and email; asks when it does not. Returns false when cancelled.</summary>
    public static bool Ensure(string? repoPath, string why = "Before the first save, tell git your name and email.")
    {
        if (Git.Identity(repoPath).Ok) return true;
        return new GitIdentityWindow(why).ShowDialog() == true;
    }

    /// <summary>Changes the saved name and email (Settings).</summary>
    public static bool Edit() => new GitIdentityWindow("The name and email git records with your saves.").ShowDialog() == true;
}
