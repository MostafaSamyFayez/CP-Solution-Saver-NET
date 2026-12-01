using System.Text.RegularExpressions;

namespace CPSaver.Core;

/// <summary>Everything needed to save one solution: the header's data, the code and where it goes.</summary>
public sealed class SolutionInfo
{
    public string Name { get; set; } = "";
    public string Link { get; set; } = "";
    public string Platform { get; set; } = "";
    public string Id { get; set; } = "";
    public string Difficulty { get; set; } = "";
    /// <summary>Level as written in the header (may be ""; the saved file gets Levels.Of(...)).</summary>
    public string Level { get; set; } = "";
    /// <summary>True when the level was given (header or window), so it overrides the saved file's.</summary>
    public bool LevelSet { get; set; }
    public bool Starred { get; set; }
    /// <summary>True when "Starred:" was given, so it overrides the saved file's star.</summary>
    public bool StarredSet { get; set; }
    public List<string> Topics { get; set; } = new();
    public string Notes { get; set; } = "";
    public string DateSolved { get; set; } = "";
    /// <summary>True when the date was filled in automatically (today), so a re-save keeps the first date.</summary>
    public bool DateAuto { get; set; }
    /// <summary>Other header fields (kept as they are).</summary>
    public HeaderFields Extra { get; set; } = new();
    public string Body { get; set; } = "";
    public string Newline { get; set; } = "\n";
    public string Prefix { get; set; } = "";
    public bool HasHeader { get; set; }
    public string Ext { get; set; } = ".cpp";
    public string Language { get; set; } = "C++";
    public string Style { get; set; } = "block";
    public ProblemMetadata? Metadata { get; set; }

    // computed by UpdatePath()
    public string Key { get; set; } = "";
    public string FileBase { get; set; } = "";
    public string RelPath { get; set; } = "";

    /// <summary>The level written into the saved file.</summary>
    public string EffectiveLevel => Levels.Of(Difficulty, Level);

    // ------------------------------------------------------------------ building

    /// <summary>
    /// Combines the header of the code with (optionally) online metadata.
    /// <paramref name="extension"/> is the practice file's extension: it decides the saved file's
    /// extension and header style.
    /// </summary>
    public static async Task<SolutionInfo> FromCodeAsync(string code, string extension = ".cpp", bool fetch = false,
        Action<SolutionInfo>? overrides = null, CancellationToken ct = default)
    {
        var info = FromCode(code, extension, overrides);
        if (fetch && info.Link.Length > 0)
        {
            var md = await MetadataFetcher.FetchAsync(info.Link, 12, ct).ConfigureAwait(false);
            info.ApplyMetadata(md);
            info.UpdatePath();
        }
        return info;
    }

    /// <summary>Same as FromCodeAsync without the online lookup.</summary>
    public static SolutionInfo FromCode(string code, string extension = ".cpp", Action<SolutionInfo>? overrides = null)
    {
        var h = Header.Parse(code);
        var f = h.Fields;
        var lang = Languages.Of(extension);
        var info = new SolutionInfo
        {
            Name = f.Get(Header.Name),
            Link = f.Get(Header.Link),
            Platform = f.Get(Header.Platform),
            Id = f.Get(Header.Id),
            Difficulty = f.Get(Header.Difficulty),
            Level = Levels.NormalizeName(f.Get(Header.Level)),
            Starred = Levels.IsTruthy(f.Get(Header.Starred)),
            StarredSet = f.ContainsKey(Header.Starred),
            Topics = MetadataFetcher.MergeTopics(new[] { f.Get(Header.Topics) }),
            Notes = f.Get(Header.Notes),
            DateSolved = f.Get(Header.DateSolved),
            Body = h.Body,
            Newline = h.Newline,
            Prefix = h.Prefix,
            HasHeader = h.HasHeader,
            Ext = lang.Ext,
            Language = lang.Name,
            Style = lang.Style,
        };
        // "Level: 1500" (older headers used Level for the rating) counts as the difficulty
        if (info.Difficulty.Length == 0 && f.ContainsKey(Header.Level) && info.Level.Length == 0 && Levels.RatingOf(f.Get(Header.Level)) > 0)
            info.Difficulty = f.Get(Header.Level);
        info.LevelSet = info.Level.Length > 0;
        foreach (var kv in f) if (!Header.IsStandard(kv.Key)) info.Extra[kv.Key] = kv.Value;
        overrides?.Invoke(info);

        var pi = Platforms.Detect(info.Link);
        if (info.Platform.Length == 0 && info.Link.Length > 0) info.Platform = pi.Platform;
        if (info.Id.Length == 0) info.Id = pi.Id;
        if (info.DateSolved.Length == 0) { info.DateSolved = DateTime.Now.ToString("yyyy-MM-dd"); info.DateAuto = true; }
        info.UpdatePath();
        return info;
    }

    /// <summary>Fills what the header left empty from an online lookup; topics are merged.</summary>
    public void ApplyMetadata(ProblemMetadata md)
    {
        Metadata = md;
        if (!md.Ok) return;
        if (Name.Length == 0) Name = md.Name;
        if (Id.Length == 0) Id = md.Id;
        if (Difficulty.Length == 0) Difficulty = md.Difficulty;
        Topics = MetadataFetcher.MergeTopics(Topics, md.Topics);
    }

    /// <summary>A name that is safe in a file name: "A + B = C?" -> "A_B_C".</summary>
    public static string SafeFileName(string? text)
    {
        var s = Regex.Replace(text ?? "", "[\\\\/:*?\"<>|]", "");
        s = Regex.Replace(s, "['’]", "");
        s = Regex.Replace(s, @"[^\w\-]+", "_");
        s = s.Trim('_');
        if (s.Length > 80) s = s[..80].TrimEnd('_');
        return s;
    }

    /// <summary>(Re)computes Key, FileBase and RelPath ("Platform/Id_Name.ext") from the fields.</summary>
    public void UpdatePath()
    {
        var plat = SafeFileName(Platform.Length > 0 ? Platform : "Other");
        if (plat.Length == 0) plat = "Other";
        var safeName = SafeFileName(Name);
        var safeId = SafeFileName(Id);
        string b = safeId.Length > 0 && safeName.Length > 0 ? $"{safeId}_{safeName}"
                 : safeName.Length > 0 ? safeName
                 : safeId;
        var ext = Ext.Length > 0 ? Ext : ".cpp";
        Key = Platforms.ProblemKey(Link);
        FileBase = b;
        RelPath = b.Length > 0 ? $"{plat}/{b}{ext}" : "";
    }

    /// <summary>The full text of the saved file: a normalized header + the original code.</summary>
    public string ToFileText()
    {
        var fields = new HeaderFields
        {
            [Header.Name] = Name,
            [Header.Link] = Link,
            [Header.Platform] = Platform,
            [Header.Id] = Id,
            [Header.Difficulty] = Difficulty,
            [Header.Level] = EffectiveLevel,
            [Header.Topics] = string.Join(", ", Topics),
            [Header.DateSolved] = DateSolved,
        };
        if (Starred) fields[Header.Starred] = "yes";
        foreach (var kv in Extra) fields[kv.Key] = kv.Value;
        fields[Header.Notes] = Notes;
        var style = Style.Length > 0 ? Style : "block";
        return Prefix + Header.Format(fields, Newline, style) + Newline + Newline + Header.TrimLeadingBlankLines(Body);
    }
}
