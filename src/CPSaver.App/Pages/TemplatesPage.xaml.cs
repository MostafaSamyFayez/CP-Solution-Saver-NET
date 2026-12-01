using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CPSaver.App.Services;
using CPSaver.App.Windows;
using CPSaver.Core;

namespace CPSaver.App.Pages;

/// <summary>Templates: list (by language), coloured editor, new / duplicate / rename / delete, the one used after saving.</summary>
public partial class TemplatesPage : Page
{
    private static AppConfig Cfg => App.Config;
    private TemplateFile? _current;
    private string _savedText = "";
    private bool _switching;

    public TemplatesPage()
    {
        InitializeComponent();
        Loaded += (_, _) => { Editor.Dark = Ui.IsDark; Fill(null); };
        PreviewKeyDown += (_, e) => { if (e.Key == Key.S && Keyboard.Modifiers == ModifierKeys.Control) { e.Handled = true; Save(); } };
        Editor.TextChanged += (_, _) => UpdateTitle();
    }

    private bool Dirty => _current is not null && Editor.Text != _savedText;

    private void Fill(string? select)
    {
        _switching = true;
        List.Items.Clear();
        foreach (var t in Templates.List().OrderBy(t => t.Language == "C++" ? "0" : t.Language).ThenBy(t => t.Name.EndsWith(" - Basic") ? 0 : 1).ThenBy(t => t.Name))
        {
            var isDefault = Templates.DefaultPathFor(Cfg, t.Ext) is string d && string.Equals(d, t.Path, StringComparison.OrdinalIgnoreCase);
            List.Items.Add(new ListBoxItem { Content = (isDefault ? "✓  " : "     ") + t.Name, Tag = t, ToolTip = isDefault ? "Used after saving" : null });
        }
        _switching = false;
        var item = List.Items.OfType<ListBoxItem>().FirstOrDefault(i => ((TemplateFile)i.Tag).Path == select) ?? List.Items.OfType<ListBoxItem>().FirstOrDefault();
        List.SelectedItem = item;
    }

    private async void List_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_switching || List.SelectedItem is not ListBoxItem { Tag: TemplateFile t }) return;
        if (Dirty && _current is not null && _current.Path != t.Path)
        {
            var r = await Ui.AskAsync("Unsaved changes", $"Save the changes to \"{_current.Name}\"?", "Save", "Don't save");
            if (r == Wpf.Ui.Controls.MessageBoxResult.Primary) Save();
            else if (r == Wpf.Ui.Controls.MessageBoxResult.None) { _switching = true; List.SelectedItem = List.Items.OfType<ListBoxItem>().First(i => ((TemplateFile)i.Tag).Path == _current.Path); _switching = false; return; }
        }
        Show(t);
    }

    private void Show(TemplateFile t)
    {
        _current = t;
        _savedText = File.Exists(t.Path) ? TextFile.Read(t.Path) : "";
        Editor.Show(_savedText, t.Language);
        var isDefault = string.Equals(Templates.DefaultPathFor(Cfg, t.Ext), t.Path, StringComparison.OrdinalIgnoreCase);
        DefaultButton.IsEnabled = !isDefault;
        DefaultButton.Content = isDefault ? "Used after saving" : "Use after saving";
        LoadButton.IsEnabled = Cfg.PracticeFileFor(t.Ext) is not null;
        UpdateTitle();
    }

    private void UpdateTitle()
    {
        if (_current is null) { NameText.Text = "No template"; InfoText.Text = ""; return; }
        NameText.Text = _current.Name + (Dirty ? "  (not saved)" : "");
        InfoText.Text = $"{_current.Language}   ·   {_current.Path}";
    }

    private void Save()
    {
        if (_current is null) return;
        try { TextFile.Write(_current.Path, Editor.Text); _savedText = Editor.Text; UpdateTitle(); }
        catch (Exception ex) { _ = Ui.InfoAsync("Could not save", ex.Message); }
    }

    private void Save_Click(object sender, RoutedEventArgs e) => Save();

    private void Default_Click(object sender, RoutedEventArgs e)
    {
        if (_current is null) return;
        Cfg.DefaultTemplates[_current.Language] = _current.Name;
        try { Cfg.Save(); } catch { }
        Fill(_current.Path);
    }

    private async void Load_Click(object sender, RoutedEventArgs e)
    {
        if (_current is null) return;
        var target = Cfg.PracticeFileFor(_current.Ext);
        if (target is null) return;
        if (!await Ui.ConfirmAsync("Put the template in your practice file?", $"{target} will be replaced by \"{_current.Name}\". A backup of it is kept.", "Replace")) return;
        Save();
        PracticeFiles.Backup(target, Cfg.BackupsToKeep);
        Templates.ResetPracticeFile(target, null, _current.Path);
    }

    private void New_Click(object sender, RoutedEventArgs e)
    {
        var lang = _current?.Language ?? "C++";
        var ext = _current?.Ext ?? ".cpp";
        var a = InputWindow.Ask("New template", $"Name of the new {lang} template (choose another language by selecting one of its templates first).", "My template", "My template", "Create");
        if (a is null) return;
        var path = Path.Combine(AppPaths.TemplateDir, Templates.FileNameFor(lang, a.Value.Text, ext));
        if (File.Exists(path)) { _ = Ui.InfoAsync("Already exists", "A template with this name exists."); return; }
        var basic = Templates.DefaultPathFor(Cfg, ext);
        TextFile.Write(path, basic is not null && File.Exists(basic) ? TextFile.Read(basic) : Header.Format(Templates.EmptyHeaderFields(), "\r\n", Languages.Of(ext).Style) + "\r\n\r\n");
        Fill(path);
    }

    private void Duplicate_Click(object sender, RoutedEventArgs e)
    {
        if (_current is null) return;
        var baseName = _current.Name.Contains(" - ") ? _current.Name[(_current.Name.IndexOf(" - ") + 3)..] : _current.Name;
        var path = Path.Combine(AppPaths.TemplateDir, Templates.FileNameFor(_current.Language, baseName + " (copy)", _current.Ext));
        TextFile.Write(path, Editor.Text);
        Fill(path);
    }

    private void Rename_Click(object sender, RoutedEventArgs e)
    {
        if (_current is null) return;
        var baseName = _current.Name.Contains(" - ") ? _current.Name[(_current.Name.IndexOf(" - ") + 3)..] : _current.Name;
        var a = InputWindow.Ask("Rename template", "New name:", baseName, "", "Rename");
        if (a is null) return;
        var path = Path.Combine(AppPaths.TemplateDir, Templates.FileNameFor(_current.Language, a.Value.Text, _current.Ext));
        if (File.Exists(path)) { _ = Ui.InfoAsync("Already exists", "A template with this name exists."); return; }
        Save();
        File.Move(_current.Path, path);
        if (Cfg.DefaultTemplates.TryGetValue(_current.Language, out var d) && d == _current.Name)
        {
            Cfg.DefaultTemplates[_current.Language] = Path.GetFileNameWithoutExtension(path);
            try { Cfg.Save(); } catch { }
        }
        Fill(path);
    }

    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (_current is null) return;
        if (!await Ui.ConfirmAsync("Delete template?", $"Delete \"{_current.Name}\"? (A built-in template comes back the next time the app starts.)", "Delete")) return;
        try { File.Delete(_current.Path); } catch (Exception ex) { await Ui.InfoAsync("Could not delete", ex.Message); return; }
        _current = null; _savedText = "";
        Fill(null);
    }

    private void Folder_Click(object sender, RoutedEventArgs e) => Ui.Open(AppPaths.TemplateDir);
}
