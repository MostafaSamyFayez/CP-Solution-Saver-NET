using System.Globalization;

namespace CPSaver.Core;

/// <summary>
/// The "Date Solved" value. New saves write the date and time ("2026-12-02 14:33"); files saved by
/// older versions have only the date ("2026-12-02") and count as midnight of that day.
/// </summary>
public static class SolveDate
{
    public const string Format = "yyyy-MM-dd HH:mm";
    static readonly string[] Formats = { "yyyy-MM-dd HH:mm", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd H:mm", "yyyy-MM-ddTHH:mm", "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-dd h:mm tt", "yyyy-MM-dd hh:mm tt", "yyyy-MM-dd" };

    public static string Now() => ToText(DateTime.Now);

    public static string ToText(DateTime t) => t.ToString(Format, CultureInfo.InvariantCulture);

    public static bool TryParse(string? text, out DateTime value) =>
        DateTime.TryParseExact((text ?? "").Trim(), Formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out value);

    public static DateTime? Parse(string? text) => TryParse(text, out var v) ? v : null;

    /// <summary>The day ("yyyy-MM-dd"), or "" when the text is not a date.</summary>
    public static string Day(string? text) => TryParse(text, out var v) ? v.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "";

    /// <summary>Text that sorts in time order (ordinal): "yyyy-MM-dd HH:mm" for dates, the raw text otherwise.</summary>
    public static string SortText(string? text) => TryParse(text, out var v) ? ToText(v) : (text ?? "").Trim();

    /// <summary>A number that sorts in time order (minutes since year 1); 0 when the text is not a date.</summary>
    public static long SortValue(string? text) => TryParse(text, out var v) ? v.Ticks / TimeSpan.TicksPerMinute : 0;
}
