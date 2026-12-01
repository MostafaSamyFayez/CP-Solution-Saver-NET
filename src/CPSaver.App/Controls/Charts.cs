using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using CPSaver.App.Services;
using TextBlock = System.Windows.Controls.TextBlock;

namespace CPSaver.App.Controls;

/// <summary>
/// Small charts for the Analytics page, drawn with WPF shapes (no chart library). Colours follow
/// one validated palette: a blue ramp for amounts, fixed colours for Easy / Medium / Hard, grey for unrated.
/// Every mark has a tooltip with its exact value.
/// </summary>
public static class Charts
{
    public static string Blue => Ui.IsDark ? "#338CED" : "#257DE0";
    public static string Muted => Ui.IsDark ? "#6E7681" : "#A0A7B0";
    public static string GridLine => Ui.IsDark ? "#30363D" : "#E3E6EA";

    public static string LevelColor(string level) => level switch
    {
        "Easy" => Ui.IsDark ? "#338CED" : "#257DE0",
        "Medium" => Ui.IsDark ? "#E76624" : "#F47230",
        "Hard" => Ui.IsDark ? "#00A888" : "#00B894",
        _ => Muted,
    };

    private static string[] HeatRamp => Ui.IsDark
        ? new[] { "#2D333B", "#0F4A96", "#1B64BE", "#338CED", "#84B9F3" }
        : new[] { "#EBEDF0", "#B6D5F8", "#6AABF1", "#257DE0", "#1757AC" };

    private static TextBlock Label(string text, double size = 12, bool muted = true, FontWeight? weight = null)
    {
        var t = new TextBlock { Text = text, FontSize = size, TextTrimming = TextTrimming.CharacterEllipsis, FontWeight = weight ?? FontWeights.Normal };
        t.SetResourceReference(TextBlock.ForegroundProperty, muted ? "TextFillColorSecondaryBrush" : "TextFillColorPrimaryBrush");
        return t;
    }

    /// <summary>A number tile: big value, label, small note.</summary>
    public static FrameworkElement Tile(string value, string label, string note = "")
    {
        var s = new StackPanel { Margin = new Thickness(16, 12, 16, 12) };
        s.Children.Add(Label(label, 12));
        s.Children.Add(Label(value, 30, muted: false, FontWeights.SemiBold));
        if (note.Length > 0) s.Children.Add(Label(note, 11));
        var b = new Border { CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 12, 12), MinWidth = 150, Child = s, BorderThickness = new Thickness(1) };
        b.SetResourceReference(Border.BackgroundProperty, "CardBackgroundFillColorDefaultBrush");
        b.SetResourceReference(Border.BorderBrushProperty, "CardStrokeColorDefaultBrush");
        return b;
    }

    /// <summary>Horizontal bars: label, bar scaled to the largest value, the value. Colours per row (or blue).</summary>
    public static FrameworkElement Bars(IEnumerable<(string Label, int Value)> rows, Func<string, string>? color = null, double labelWidth = 140)
    {
        var list = rows.ToList();
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(labelWidth) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(44) });
        if (list.Count == 0) { grid.Children.Add(Label("Nothing yet.")); return grid; }
        var max = Math.Max(1, list.Max(r => r.Value));
        for (int i = 0; i < list.Count; i++)
        {
            var (label, value) = list[i];
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(26) });
            var l = Label(label, 12, muted: false); l.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetRow(l, i); grid.Children.Add(l);
            var bar = new Rectangle
            {
                Height = 14, RadiusX = 3, RadiusY = 3, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center,
                Fill = Ui.Brush(color?.Invoke(label) ?? Blue), ToolTip = $"{label}: {value}",
            };
            var host = new Grid { Margin = new Thickness(6, 0, 6, 0) };
            host.Children.Add(bar);
            host.SizeChanged += (_, e) => bar.Width = Math.Max(3.0, e.NewSize.Width * value / max);
            Grid.SetRow(host, i); Grid.SetColumn(host, 1); grid.Children.Add(host);
            var v = Label(value.ToString(CultureInfo.InvariantCulture), 12, muted: false); v.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetRow(v, i); Grid.SetColumn(v, 2); grid.Children.Add(v);
        }
        return grid;
    }

    /// <summary>Vertical columns (e.g. problems per rating), a label under each.</summary>
    public static FrameworkElement Columns(IReadOnlyList<(string Label, int Value, string Color)> cols, double height = 170)
    {
        var canvas = new Canvas { Height = height + 22, ClipToBounds = false };
        if (cols.Count == 0) return Label("Nothing yet.");
        var max = Math.Max(1, cols.Max(c => c.Value));
        void Draw()
        {
            canvas.Children.Clear();
            var w = canvas.ActualWidth;
            if (w <= 0) return;
            var slot = w / cols.Count;
            var bw = Math.Max(4, Math.Min(36, slot * 0.7));
            var every = Math.Max(1, (int)Math.Ceiling(34 / slot));   // label spacing so labels do not overlap
            for (int i = 0; i < cols.Count; i++)
            {
                var (label, value, color) = cols[i];
                var h = value == 0 ? 0 : Math.Max(3, height * value / max);
                var r = new Rectangle { Width = bw, Height = h, RadiusX = 3, RadiusY = 3, Fill = Ui.Brush(color), ToolTip = $"{label}: {value}" };
                Canvas.SetLeft(r, i * slot + (slot - bw) / 2); Canvas.SetTop(r, height - h);
                canvas.Children.Add(r);
                var hit = new Rectangle { Width = slot, Height = height, Fill = Brushes.Transparent, ToolTip = $"{label}: {value}" };
                Canvas.SetLeft(hit, i * slot); canvas.Children.Add(hit);
                if (i % every == 0)
                {
                    var t = Label(label, 10.5);
                    t.Width = slot * every; t.TextAlignment = TextAlignment.Center;
                    Canvas.SetLeft(t, i * slot + slot / 2 - t.Width / 2); Canvas.SetTop(t, height + 4);
                    canvas.Children.Add(t);
                }
            }
            var axis = new Line { X1 = 0, X2 = w, Y1 = height + 0.5, Y2 = height + 0.5, Stroke = Ui.Brush(GridLine), StrokeThickness = 1 };
            canvas.Children.Add(axis);
        }
        canvas.SizeChanged += (_, _) => Draw();
        return canvas;
    }

    /// <summary>A line of the running total over time (problems solved so far), with a few date labels.</summary>
    public static FrameworkElement Progress(IReadOnlyList<(DateTime Day, int Total)> points, double height = 180)
    {
        var canvas = new Canvas { Height = height + 24 };
        if (points.Count == 0) return Label("Nothing yet.");
        void Draw()
        {
            canvas.Children.Clear();
            var w = canvas.ActualWidth;
            if (w <= 0) return;
            const double left = 34;
            var plotW = Math.Max(10, w - left - 8);
            var first = points[0].Day; var last = points[^1].Day;
            var span = Math.Max(1, (last - first).TotalDays);
            var max = Math.Max(1, points[^1].Total);
            double X(DateTime d) => left + plotW * (d - first).TotalDays / span;
            double Y(int v) => height - height * v / max;
            // grid lines with values
            foreach (var frac in new[] { 0.0, 0.5, 1.0 })
            {
                var v = (int)Math.Round(max * frac);
                var y = Y(v) + 0.5;
                canvas.Children.Add(new Line { X1 = left, X2 = left + plotW, Y1 = y, Y2 = y, Stroke = Ui.Brush(GridLine), StrokeThickness = 1 });
                var t = Label(v.ToString(CultureInfo.InvariantCulture), 10.5); t.Width = left - 6; t.TextAlignment = TextAlignment.Right;
                Canvas.SetLeft(t, 0); Canvas.SetTop(t, y - 8); canvas.Children.Add(t);
            }
            // step line: stays flat between solving days
            var poly = new Polyline { Stroke = Ui.Brush(Blue), StrokeThickness = 2, StrokeLineJoin = PenLineJoin.Round };
            var prev = 0;
            foreach (var (day, total) in points)
            {
                poly.Points.Add(new Point(X(day), Y(prev)));
                poly.Points.Add(new Point(X(day), Y(total)));
                prev = total;
            }
            canvas.Children.Add(poly);
            foreach (var (day, total) in points)
            {
                var dot = new Ellipse { Width = 9, Height = 9, Fill = Brushes.Transparent, ToolTip = $"{day:yyyy-MM-dd}: {total} solved" };
                Canvas.SetLeft(dot, X(day) - 4.5); Canvas.SetTop(dot, Y(total) - 4.5); canvas.Children.Add(dot);
            }
            // date labels: first, middle, last
            foreach (var d in new[] { first, first.AddDays(span / 2), last }.Distinct())
            {
                var t = Label(d.ToString("MMM d, yyyy", CultureInfo.InvariantCulture), 10.5);
                t.Width = 90; t.TextAlignment = d == first ? TextAlignment.Left : d == last ? TextAlignment.Right : TextAlignment.Center;
                Canvas.SetLeft(t, d == first ? X(d) : d == last ? X(d) - 90 : X(d) - 45); Canvas.SetTop(t, height + 6);
                canvas.Children.Add(t);
            }
        }
        canvas.SizeChanged += (_, _) => Draw();
        return canvas;
    }

    /// <summary>Activity calendar: one square per day for the last <paramref name="weeks"/> weeks, darker = more problems.</summary>
    public static FrameworkElement Calendar(IReadOnlyDictionary<string, int> perDay, DateTime today, int weeks = 26)
    {
        const double cell = 14, gap = 3;
        var canvas = new Canvas { Height = 7 * (cell + gap) + 22, Width = weeks * (cell + gap) + 30, HorizontalAlignment = HorizontalAlignment.Left };
        var ramp = HeatRamp;
        var start = today.AddDays(-(int)today.DayOfWeek).AddDays(-7 * (weeks - 1));   // a Sunday
        string lastMonth = ""; int lastLabelWeek = -10;
        for (int w = 0; w < weeks; w++)
        {
            for (int d = 0; d < 7; d++)
            {
                var day = start.AddDays(w * 7 + d);
                if (day > today) continue;
                var n = perDay.TryGetValue(day.ToString("yyyy-MM-dd"), out var c) ? c : 0;
                var shade = n == 0 ? 0 : n == 1 ? 1 : n == 2 ? 2 : n <= 4 ? 3 : 4;
                var r = new Rectangle
                {
                    Width = cell, Height = cell, RadiusX = 3, RadiusY = 3, Fill = Ui.Brush(ramp[shade]),
                    ToolTip = $"{day:ddd, MMM d, yyyy}: {(n == 0 ? "no problems" : n == 1 ? "1 problem" : n + " problems")}",
                };
                Canvas.SetLeft(r, 30 + w * (cell + gap)); Canvas.SetTop(r, 18 + d * (cell + gap));
                canvas.Children.Add(r);
            }
            var monthOfWeek = start.AddDays(w * 7).ToString("MMM", CultureInfo.InvariantCulture);
            if (monthOfWeek != lastMonth && w < weeks - 1 && w - lastLabelWeek >= 3)
            {
                lastLabelWeek = w;
                var t = Label(monthOfWeek, 10.5);
                Canvas.SetLeft(t, 30 + w * (cell + gap)); Canvas.SetTop(t, 0);
                canvas.Children.Add(t);
            }
            lastMonth = monthOfWeek;
        }
        foreach (var (row, name) in new[] { (1, "Mon"), (3, "Wed"), (5, "Fri") })
        {
            var t = Label(name, 10);
            Canvas.SetLeft(t, 0); Canvas.SetTop(t, 18 + row * (cell + gap) - 1);
            canvas.Children.Add(t);
        }
        return canvas;
    }

    /// <summary>"Less [][][][][] More" legend for the calendar.</summary>
    public static FrameworkElement CalendarLegend()
    {
        var s = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(30, 6, 0, 0) };
        s.Children.Add(Label("Less ", 10.5));
        foreach (var c in HeatRamp) s.Children.Add(new Rectangle { Width = 12, Height = 12, RadiusX = 3, RadiusY = 3, Fill = Ui.Brush(c), Margin = new Thickness(2, 0, 0, 0) });
        s.Children.Add(Label("  More", 10.5));
        return s;
    }
}
