using System.Text.RegularExpressions;

namespace CPSaver.Core;

/// <summary>
/// Easy / Medium / Hard. A "Level:" in the header wins; otherwise LeetCode-style words in the
/// difficulty are used as they are, and numeric ratings (Codeforces style) are grouped by two
/// cut-offs (Settings: below 1200 Easy, below 1800 Medium, else Hard).
/// </summary>
public static class Levels
{
    public static int MediumFrom { get; set; } = 1200;
    public static int HardFrom { get; set; } = 1800;

    public static readonly string[] All = { "Easy", "Medium", "Hard" };

    public static void UseConfig(AppConfig? cfg)
    {
        if (cfg is null) return;
        if (cfg.LevelMediumFrom > 0) MediumFrom = cfg.LevelMediumFrom;
        if (cfg.LevelHardFrom > 0) HardFrom = cfg.LevelHardFrom;
    }

    /// <summary>'easy' / 'Medium ' / 'HARD' -> 'Easy' / 'Medium' / 'Hard'; anything else -> ''.</summary>
    public static string NormalizeName(string? text)
    {
        var t = (text ?? "").Trim().ToLowerInvariant();
        return t switch
        {
            "easy" or "beginner" or "basic" or "school" => "Easy",
            "medium" or "mid" or "intermediate" => "Medium",
            "hard" or "expert" or "difficult" => "Hard",
            _ => "",
        };
    }

    private static readonly Regex RatingRx = new(@"^(?:rating\s*:?\s*|r\s*)?(\d{3,4})$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>The numeric rating in a difficulty ("1200", "Rating 1200", "r1200"), or 0.</summary>
    public static int RatingOf(string? difficulty)
    {
        var m = RatingRx.Match((difficulty ?? "").Trim());
        return m.Success ? int.Parse(m.Groups[1].Value) : 0;
    }

    /// <summary>Easy / Medium / Hard from a difficulty (and an explicit level); '' if unknown.</summary>
    public static string Of(string? difficulty, string? level = "")
    {
        var l = NormalizeName(level);
        if (l.Length > 0) return l;
        var w = NormalizeName(difficulty);
        if (w.Length > 0) return w;
        var n = RatingOf(difficulty);
        if (n >= 100)
        {
            if (n < MediumFrom) return "Easy";
            if (n < HardFrom) return "Medium";
            return "Hard";
        }
        return "";
    }

    public static int Rank(string? level) => level switch { "Easy" => 1, "Medium" => 2, "Hard" => 3, _ => 9 };

    /// <summary>Sorts by level, then rating, then text: Easy 800 &lt; Easy 1100 &lt; Medium &lt; Hard &lt; unrated.</summary>
    public static string SortKey(string? difficulty, string? level = "")
    {
        var lv = Of(difficulty, level);
        return $"{Rank(lv)}{RatingOf(difficulty):D5}{(difficulty ?? "").ToLowerInvariant()}";
    }

    /// <summary>"yes" / "true" / "1" / "*" / "y" / "x" -> true.</summary>
    public static bool IsTruthy(string? value) =>
        (value ?? "").Trim().ToLowerInvariant() is "yes" or "y" or "true" or "1" or "*" or "x";
}
