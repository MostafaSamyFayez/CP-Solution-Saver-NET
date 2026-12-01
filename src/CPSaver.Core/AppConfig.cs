using System.Text.Json;
using System.Text.Json.Nodes;

namespace CPSaver.Core;

/// <summary>
/// Settings, stored as %APPDATA%\CPSolutionSaver\config.json. The key names are the ones the
/// PowerShell version (2.x) wrote, so an existing config is read as it is. Keys this version does
/// not know are kept when saving.
/// </summary>
public sealed class AppConfig
{
    /// <summary>The active practice file (kept for older versions; see PracticeFiles).</summary>
    public string MainCppPath { get; set; } = "";
    /// <summary>One practice file per language, e.g. main.cpp, main.c, main.py.</summary>
    public List<string> PracticeFiles { get; set; } = new();
    public string RepoPath { get; set; } = "";
    /// <summary>Language name -> template name used by "Reset after saving".</summary>
    public Dictionary<string, string> DefaultTemplates { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public bool AutoFetch { get; set; } = true;
    public bool PushAfterSave { get; set; } = true;
    public bool ResetAfterSave { get; set; } = true;
    public bool CloseAfterSave { get; set; } = true;
    public bool UpdateIndexes { get; set; } = true;
    /// <summary>"dialog" (message in the middle of the screen) or "notification".</summary>
    public string QuickSaveNotify { get; set; } = "dialog";
    public int BackupsToKeep { get; set; } = 30;
    public bool TutorialShown { get; set; }
    public bool AutoUpdateCheck { get; set; } = true;
    public int LevelMediumFrom { get; set; } = 1200;
    public int LevelHardFrom { get; set; } = 1800;
    public string BrowserSort { get; set; } = "Num DESC";
    public bool CodeViewerDark { get; set; }
    public bool CodeViewerLineNumbers { get; set; } = true;
    public string LastUpdateCheck { get; set; } = "";
    public string SkippedVersion { get; set; } = "";
    /// <summary>App theme: "System", "Light" or "Dark" (new in 3.0).</summary>
    public string Theme { get; set; } = "System";
    /// <summary>Start with Windows (new in 3.0; the installer used to make a Startup shortcut).</summary>
    public bool StartWithWindows { get; set; } = true;
    /// <summary>"Keep it" was chosen when asked to remove version 2 (PowerShell): do not ask again (new in 3.0).</summary>
    public bool KeepLegacyVersion { get; set; }
    public int ConfigVersion { get; set; } = 4;

    /// <summary>Keys from the file that this version does not use (written back unchanged).</summary>
    private JsonObject _unknown = new();

    private static readonly string[] KnownKeys =
    {
        nameof(MainCppPath), nameof(PracticeFiles), nameof(RepoPath), nameof(DefaultTemplates), nameof(AutoFetch),
        nameof(PushAfterSave), nameof(ResetAfterSave), nameof(CloseAfterSave), nameof(UpdateIndexes), nameof(QuickSaveNotify),
        nameof(BackupsToKeep), nameof(TutorialShown), nameof(AutoUpdateCheck), nameof(LevelMediumFrom), nameof(LevelHardFrom),
        nameof(BrowserSort), nameof(CodeViewerDark), nameof(CodeViewerLineNumbers), nameof(LastUpdateCheck), nameof(SkippedVersion),
        nameof(Theme), nameof(StartWithWindows), nameof(KeepLegacyVersion), nameof(ConfigVersion), "TemplatePath",
    };

    // ------------------------------------------------------------------ load / save

    public static AppConfig Load(string? path = null)
    {
        path ??= AppPaths.ConfigPath;
        var cfg = new AppConfig();
        int oldVersion = 4;
        if (File.Exists(path))
        {
            try
            {
                var text = File.ReadAllText(path).TrimStart('﻿');
                if (JsonNode.Parse(text) is JsonObject obj)
                {
                    oldVersion = 1;
                    cfg.ReadFrom(obj);
                    if (obj.TryGetPropertyValue(nameof(ConfigVersion), out var v) && v is not null) oldVersion = ToInt(v, 1);
                }
            }
            catch (Exception)
            {
                // unreadable config: start from the defaults (the file is replaced on the next save)
            }
        }
        if (oldVersion < 4)
        {
            // 2.2: reset after saving and the centered message became the defaults
            cfg.ResetAfterSave = true;
            cfg.QuickSaveNotify = "dialog";
            cfg.ConfigVersion = 4;
        }
        // older configs only had MainCppPath
        var list = new List<string>();
        foreach (var f in cfg.PracticeFiles.Append(cfg.MainCppPath))
            if (!string.IsNullOrWhiteSpace(f) && !list.Any(x => string.Equals(x, f, StringComparison.OrdinalIgnoreCase))) list.Add(f);
        cfg.PracticeFiles = list;
        var active = cfg.ActivePracticeFile();
        if (active is not null) cfg.MainCppPath = active;
        Levels.UseConfig(cfg);
        return cfg;
    }

    public void Save(string? path = null)
    {
        path ??= AppPaths.ConfigPath;
        var obj = new JsonObject();
        foreach (var kv in _unknown) obj[kv.Key] = kv.Value?.DeepClone();
        obj[nameof(MainCppPath)] = MainCppPath;
        obj[nameof(PracticeFiles)] = new JsonArray(PracticeFiles.Select(p => (JsonNode?)JsonValue.Create(p)).ToArray());
        obj[nameof(RepoPath)] = RepoPath;
        var dt = new JsonObject();
        foreach (var kv in DefaultTemplates) dt[kv.Key] = kv.Value;
        obj[nameof(DefaultTemplates)] = dt;
        obj[nameof(AutoFetch)] = AutoFetch;
        obj[nameof(PushAfterSave)] = PushAfterSave;
        obj[nameof(ResetAfterSave)] = ResetAfterSave;
        obj[nameof(CloseAfterSave)] = CloseAfterSave;
        obj[nameof(UpdateIndexes)] = UpdateIndexes;
        obj[nameof(QuickSaveNotify)] = QuickSaveNotify;
        obj[nameof(BackupsToKeep)] = BackupsToKeep;
        obj[nameof(TutorialShown)] = TutorialShown;
        obj[nameof(AutoUpdateCheck)] = AutoUpdateCheck;
        obj[nameof(LevelMediumFrom)] = LevelMediumFrom;
        obj[nameof(LevelHardFrom)] = LevelHardFrom;
        obj[nameof(BrowserSort)] = BrowserSort;
        obj[nameof(CodeViewerDark)] = CodeViewerDark;
        obj[nameof(CodeViewerLineNumbers)] = CodeViewerLineNumbers;
        obj[nameof(LastUpdateCheck)] = LastUpdateCheck;
        obj[nameof(SkippedVersion)] = SkippedVersion;
        obj[nameof(Theme)] = Theme;
        obj[nameof(StartWithWindows)] = StartWithWindows;
        obj[nameof(KeepLegacyVersion)] = KeepLegacyVersion;
        obj[nameof(ConfigVersion)] = ConfigVersion;
        TextFile.Write(path, obj.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
    }

    private void ReadFrom(JsonObject obj)
    {
        foreach (var (key, node) in obj)
        {
            if (!KnownKeys.Contains(key, StringComparer.OrdinalIgnoreCase)) { _unknown[key] = node?.DeepClone(); continue; }
            if (node is null) continue;
            switch (key.ToLowerInvariant())
            {
                case "maincpppath": MainCppPath = ToStr(node); break;
                case "practicefiles":
                    PracticeFiles = node is JsonArray arr
                        ? arr.Where(n => n is not null).Select(n => ToStr(n!)).Where(s => s.Length > 0).ToList()
                        : new List<string> { ToStr(node) }.Where(s => s.Length > 0).ToList();
                    break;
                case "repopath": RepoPath = ToStr(node); break;
                case "defaulttemplates":
                    DefaultTemplates = new(StringComparer.OrdinalIgnoreCase);
                    if (node is JsonObject d) foreach (var (k, v) in d) if (v is not null) DefaultTemplates[k] = ToStr(v);
                    break;
                case "autofetch": AutoFetch = ToBool(node, AutoFetch); break;
                case "pushaftersave": PushAfterSave = ToBool(node, PushAfterSave); break;
                case "resetaftersave": ResetAfterSave = ToBool(node, ResetAfterSave); break;
                case "closeaftersave": CloseAfterSave = ToBool(node, CloseAfterSave); break;
                case "updateindexes": UpdateIndexes = ToBool(node, UpdateIndexes); break;
                case "quicksavenotify": QuickSaveNotify = ToStr(node); break;
                case "backupstokeep": BackupsToKeep = ToInt(node, BackupsToKeep); break;
                case "tutorialshown": TutorialShown = ToBool(node, TutorialShown); break;
                case "autoupdatecheck": AutoUpdateCheck = ToBool(node, AutoUpdateCheck); break;
                case "levelmediumfrom": LevelMediumFrom = ToInt(node, LevelMediumFrom); break;
                case "levelhardfrom": LevelHardFrom = ToInt(node, LevelHardFrom); break;
                case "browsersort": BrowserSort = ToStr(node); break;
                case "codeviewerdark": CodeViewerDark = ToBool(node, CodeViewerDark); break;
                case "codeviewerlinenumbers": CodeViewerLineNumbers = ToBool(node, CodeViewerLineNumbers); break;
                case "lastupdatecheck": LastUpdateCheck = ToStr(node); break;
                case "skippedversion": SkippedVersion = ToStr(node); break;
                case "theme": Theme = ToStr(node); break;
                case "startwithwindows": StartWithWindows = ToBool(node, StartWithWindows); break;
                case "keeplegacyversion": KeepLegacyVersion = ToBool(node, KeepLegacyVersion); break;
                case "configversion": ConfigVersion = ToInt(node, ConfigVersion); break;
                case "templatepath": _unknown[key] = node.DeepClone(); break;   // 2.0 legacy, kept for older versions
            }
        }
    }

    private static string ToStr(JsonNode n) =>
        n is JsonValue v && v.TryGetValue<string>(out var s) ? s : n.ToJsonString().Trim('"');

    private static bool ToBool(JsonNode n, bool fallback)
    {
        if (n is JsonValue v)
        {
            if (v.TryGetValue<bool>(out var b)) return b;
            if (v.TryGetValue<string>(out var s)) return s.Trim().ToLowerInvariant() is "true" or "1" or "yes";
            if (v.TryGetValue<int>(out var i)) return i != 0;
        }
        return fallback;
    }

    private static int ToInt(JsonNode n, int fallback)
    {
        if (n is JsonValue v)
        {
            if (v.TryGetValue<int>(out var i)) return i;
            if (v.TryGetValue<double>(out var d)) return (int)d;
            if (v.TryGetValue<string>(out var s) && int.TryParse(s.Trim(), out var p)) return p;
        }
        return fallback;
    }

    // ------------------------------------------------------------------ practice files

    private IEnumerable<string> AllPracticePaths() =>
        PracticeFiles.Append(MainCppPath).Where(p => !string.IsNullOrWhiteSpace(p));

    /// <summary>The practice file saved most recently (the one you just worked on), or null.</summary>
    public string? ActivePracticeFile() =>
        AllPracticePaths().Where(File.Exists)
            .Select(p => new FileInfo(p))
            .OrderByDescending(f => f.LastWriteTimeUtc)
            .Select(f => f.FullName)
            .FirstOrDefault();

    /// <summary>The configured practice file for an extension (.cpp, .c, .py ...), or null.</summary>
    public string? PracticeFileFor(string extension)
    {
        var lang = Languages.Of(extension);
        return AllPracticePaths().FirstOrDefault(p => Languages.Of(p).Name == lang.Name);
    }

    /// <summary>Problems with the settings (an empty list = ready to save).</summary>
    public List<string> Validate()
    {
        var problems = new List<string>();
        if (!AllPracticePaths().Any(File.Exists))
            problems.Add($"No practice file found (main.cpp / main.c / main.py): '{string.Join("', '", AllPracticePaths())}'");
        switch (Git.RepoFolderKind(RepoPath))
        {
            case RepoKind.None: problems.Add("Choose a folder for your solutions (an empty folder is fine - it becomes a new repo)."); break;
            case RepoKind.Files: problems.Add($"Solutions folder is not a git repository and is not empty: '{RepoPath}'"); break;
        }
        return problems;
    }
}
