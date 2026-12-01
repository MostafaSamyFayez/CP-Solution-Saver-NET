using System.Windows;
using System.Windows.Media;
using CPSaver.Core;
using ICSharpCode.AvalonEdit;
using ICSharpCode.AvalonEdit.Document;
using ICSharpCode.AvalonEdit.Rendering;

namespace CPSaver.App.Controls;

/// <summary>
/// A code box (AvalonEdit) coloured by <see cref="CodeTokenizer"/>, so every supported language
/// looks the same in the viewer, the preview and the template editor. Light or dark colours.
/// </summary>
public sealed class CodeEditor : TextEditor
{
    private readonly TokenColorizer _colorizer = new();
    private string _language = "C++";
    private bool _dark;

    public CodeEditor()
    {
        FontFamily = new FontFamily("Cascadia Mono, Consolas, Courier New");
        FontSize = 13.5;
        ShowLineNumbers = true;
        WordWrap = false;
        HorizontalScrollBarVisibility = System.Windows.Controls.ScrollBarVisibility.Auto;
        VerticalScrollBarVisibility = System.Windows.Controls.ScrollBarVisibility.Auto;
        Options.EnableHyperlinks = false;
        Options.EnableEmailHyperlinks = false;
        Options.ConvertTabsToSpaces = true;
        Options.IndentationSize = 4;
        Options.HighlightCurrentLine = false;
        Padding = new Thickness(6, 4, 4, 4);
        TextArea.TextView.LineTransformers.Add(_colorizer);
        Document.TextChanged += (_, _) => Retokenize();
        ApplyColors();
        // Ctrl + mouse wheel zooms
        PreviewMouseWheel += (_, e) =>
        {
            if ((System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Control) == 0) return;
            FontSize = Math.Clamp(FontSize + (e.Delta > 0 ? 1 : -1), 8, 40);
            e.Handled = true;
        };
    }

    /// <summary>Language name (C++, Python, ...) used for the colours.</summary>
    public new string Language
    {
        get => _language;
        set { _language = value; Retokenize(); }
    }

    public bool Dark
    {
        get => _dark;
        set { _dark = value; ApplyColors(); }
    }

    /// <summary>Shows a file's text (no undo history).</summary>
    public void Show(string text, string language)
    {
        _language = language;
        Document = new TextDocument(text ?? "");
        Document.TextChanged += (_, _) => Retokenize();
        Retokenize();
        ScrollToHome();
    }

    private void Retokenize()
    {
        _colorizer.Tokens = CodeTokenizer.Tokenize(Document?.Text ?? "", _language);
        TextArea.TextView.Redraw();
    }

    private void ApplyColors()
    {
        var c = CodeTokenizer.Colors(_dark);
        Background = Services.Ui.Brush(c["background"]);
        Foreground = Services.Ui.Brush(c["plain"]);
        LineNumbersForeground = Services.Ui.Brush(c["linenumber"]);
        TextArea.SelectionBrush = Services.Ui.Brush(_dark ? "#264F78" : "#ADD6FF");
        TextArea.SelectionForeground = null;
        TextArea.SelectionBorder = null;
        TextArea.Caret.CaretBrush = Foreground;
        _colorizer.Colors = c.ToDictionary(kv => kv.Key, kv => (Brush)Services.Ui.Brush(kv.Value));
        TextArea.TextView.Redraw();
    }

    /// <summary>Paints the tokens of each visible line.</summary>
    private sealed class TokenColorizer : DocumentColorizingTransformer
    {
        public List<CodeToken> Tokens { get; set; } = new();
        public Dictionary<string, Brush> Colors { get; set; } = new();

        protected override void ColorizeLine(DocumentLine line)
        {
            if (Tokens.Count == 0) return;
            int start = line.Offset, end = line.EndOffset;
            // first token that may touch this line (tokens are sorted by start)
            int lo = 0, hi = Tokens.Count - 1;
            while (lo < hi)
            {
                int mid = (lo + hi) / 2;
                if (Tokens[mid].Start + Tokens[mid].Length <= start) lo = mid + 1; else hi = mid;
            }
            for (int i = lo; i < Tokens.Count; i++)
            {
                var t = Tokens[i];
                if (t.Start >= end) break;
                int s = Math.Max(t.Start, start), e = Math.Min(t.Start + t.Length, end);
                if (e <= s || !Colors.TryGetValue(t.Kind, out var brush)) continue;
                var bold = t.Kind == "keyword";
                ChangeLinePart(s, e, el =>
                {
                    el.TextRunProperties.SetForegroundBrush(brush);
                    if (bold)
                    {
                        var tf = el.TextRunProperties.Typeface;
                        el.TextRunProperties.SetTypeface(new Typeface(tf.FontFamily, tf.Style, FontWeights.SemiBold, tf.Stretch));
                    }
                });
            }
        }
    }
}
