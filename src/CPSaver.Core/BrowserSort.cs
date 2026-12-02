namespace CPSaver.Core;

/// <summary>The remembered sort of the solved-problems list ("DateSort ASC", "Num DESC" ...).</summary>
public static class BrowserSort
{
    /// <summary>
    /// The sort after clicking a column header: the same column flips direction; another column starts
    /// newest / highest first for #, Solved and stars, A-Z for the rest. Works from the remembered sort,
    /// not from the grid column's arrow (the grid resets that when the sort is applied).
    /// </summary>
    public static string Next(string? current, string column)
    {
        var parts = (current ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var curCol = parts.Length > 0 ? (parts[0] == "Num" ? "Number" : parts[0]) : "Number";
        var curAsc = parts.Length > 1 && parts[1].Equals("ASC", StringComparison.OrdinalIgnoreCase);
        string dir;
        if (string.Equals(curCol, column, StringComparison.Ordinal)) dir = curAsc ? "DESC" : "ASC";
        else dir = column is "Number" or "DateSort" or "StarSort" ? "DESC" : "ASC";
        return (column == "Number" ? "Num" : column) + " " + dir;
    }
}
