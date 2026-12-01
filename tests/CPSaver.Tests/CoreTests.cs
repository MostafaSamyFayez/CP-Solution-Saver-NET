using CPSaver.Core;
using static CPSaver.Tests.T;

namespace CPSaver.Tests;

/// <summary>The behaviour tests of the PowerShell version, ported. They use temporary repos and a local "remote".</summary>
public static class CoreTests
{
    private const string Code =
        "/*\r\n * Name: Two Arrays\r\n * Link: https://codeforces.com/contest/1234/problem/a\r\n * Tags: greedy, Sortings\r\n * Rating: 1300\r\n" +
        " * Time Complexity: O(n log n)\r\n * Notes: first line\r\n *   second line\r\n */\r\n\r\n#include <iostream>\r\nint main(){}\r\n";

    private static SolutionInfo Info(string code, string ext = ".cpp") => SolutionInfo.FromCode(code, ext);
    private static SaveResult Save(SolutionInfo info, string repo, bool push = false, bool indexes = true, bool keepBoth = false) =>
        Saver.Save(info, repo, new SaveOptions { Push = push, UpdateIndexes = indexes, KeepBoth = keepBoth });
    private static string Read(string path) => File.ReadAllText(path);

    public static void RunAll(string tmp)
    {
        string remote = Path.Combine(tmp, "remote.git"), repo = Path.Combine(tmp, "solutions");

        Run("1 Header parsing", () =>
        {
            var h = Header.Parse(Code);
            Check("aliases map to standard keys", h.Fields.Get("Problem Name") == "Two Arrays" && h.Fields.Get("Difficulty") == "1300" && h.Fields.Get("Topics") == "greedy, Sortings");
            Check("extra field kept", h.Fields.Get("Time Complexity") == "O(n log n)");
            Check("multi-line notes", h.Fields.Get("Notes").Contains("first line") && h.Fields.Get("Notes").Contains("second line"));
            Check("body after header", h.Body.TrimStart().StartsWith("#include"));
            Check("ordinary comment is not a header", !Header.Parse("/* just a comment */\nint main(){}").HasHeader);
        });

        Run("2 Platform detection", () =>
        {
            var cases = new (string Url, string Platform, string Id)[]
            {
                ("https://codeforces.com/contest/1234/problem/A", "Codeforces", "1234A"),
                ("https://codeforces.com/problemset/problem/4/A", "Codeforces", "4A"),
                ("https://codeforces.com/gym/104114/problem/B", "Codeforces", "104114B"),
                ("https://leetcode.com/problems/two-sum/description/", "LeetCode", ""),
                ("https://atcoder.jp/contests/abc300/tasks/abc300_a", "AtCoder", "abc300_a"),
                ("https://cses.fi/problemset/task/1068", "CSES", "1068"),
                ("https://www.spoj.com/problems/PRIME1/", "SPOJ", "PRIME1"),
                ("https://www.codechef.com/problems/FLOW001", "CodeChef", "FLOW001"),
                ("https://example.com/p/1", "Other", ""),
            };
            foreach (var c in cases) { var p = Platforms.Detect(c.Url); Check($"{c.Platform} {c.Id}", p.Platform == c.Platform && p.Id == c.Id, $"got {p.Platform} {p.Id}"); }
        });

        Run("3 Saving into a temporary repo", () =>
        {
            Git(tmp, "init", "-q", "--bare", remote);
            Git(tmp, "clone", "-q", remote, repo);
            Git(repo, "config", "user.email", "test@example.com"); Git(repo, "config", "user.name", "tester");
            Git(repo, "symbolic-ref", "HEAD", "refs/heads/main");
            File.WriteAllText(Path.Combine(repo, "README.md"), "# My solutions\n\nHand-written intro stays.\n");
            Git(repo, "add", "-A"); Git(repo, "commit", "-q", "-m", "init"); Git(repo, "push", "-q", "-u", "origin", "main");

            var info = Info(Code);
            Equal("file path from id + name", "Codeforces/1234A_Two_Arrays.cpp", info.RelPath);
            var r = Save(info, repo, push: true);
            Check("save succeeded", r.Success, string.Join(" / ", r.Log));
            Check("pushed", r.Pushed);
            var saved = Read(Path.Combine(repo, "Codeforces/1234A_Two_Arrays.cpp"));
            Check("saved header normalized", saved.Contains("Problem Name: Two Arrays") && saved.Contains("Platform: Codeforces") && saved.Contains("Problem ID: 1234A") && System.Text.RegularExpressions.Regex.IsMatch(saved, @"Date Solved: \d{4}-\d\d-\d\d"));
            Check("code kept", saved.Contains("#include <iostream>"));
            Equal("commit message", "Add Codeforces 1234A - Two Arrays", Git(repo, "log", "-1", "--format=%s"));
            Equal("remote has commit", "Add Codeforces 1234A - Two Arrays", Git(remote, "log", "-1", "--format=%s", "main"));
            var readme = Read(Path.Combine(repo, "README.md"));
            Check("README keeps intro + has stats", readme.Contains("Hand-written intro stays") && readme.Contains("CPSAVER:STATS:START") && readme.Contains("**1** problems solved"));
            var byTopic = Read(Path.Combine(repo, "Index/BY_TOPIC.md"));
            Check("topic index has greedy and sortings", byTopic.Contains("## greedy") && byTopic.Contains("## sortings"));
            Check("difficulty index has the Medium level (1300)", Read(Path.Combine(repo, "Index/BY_DIFFICULTY.md")).Contains("## Medium"));
        });

        var code2 = Code.Replace("Two Arrays", "Two Arrays (renamed)").Replace("int main(){}", "int main(){ return 0; }");
        Run("4 Same problem again", () =>
        {
            var r2 = Save(Info(code2), repo, push: true);
            Check("same link updates the existing file", r2.IsUpdate && r2.RelPath == "Codeforces/1234A_Two_Arrays.cpp", "got " + r2.RelPath);
            Check("commit says Update", Git(repo, "log", "-1", "--format=%s").StartsWith("Update Codeforces 1234A"));
            var r3 = Save(Info(code2), repo, push: true, keepBoth: true);
            Equal("keep both -> _v2", "Codeforces/1234A_Two_Arrays_v2.cpp", r3.RelPath);
            var r4 = Save(Info(code2), repo, push: true);
            Check("identical save -> nothing to commit", r4.Success && r4.Commit.Length == 0);
        });

        Run("5 LeetCode without id, untagged", () =>
        {
            var lc = "/*\n * Problem Name: Two Sum\n * Problem Link: https://leetcode.com/problems/two-sum/\n * Difficulty: Easy\n */\nclass Solution {};\n";
            var r5 = Save(Info(lc), repo);
            Equal("LeetCode path", "LeetCode/Two_Sum.cpp", r5.RelPath);
            Check("Easy group present", Read(Path.Combine(repo, "Index/BY_DIFFICULTY.md")).Contains("## Easy"));
            Check("untagged topic group", Read(Path.Combine(repo, "Index/BY_TOPIC.md")).Contains("## untagged"));
            Equal("all solutions scanned", 3, SolutionRepo.GetAll(repo).Count);
        });

        var main = Path.Combine(tmp, "main.cpp");
        Run("6 Template + header upgrade", () =>
        {
            var tpl = Path.Combine(tmp, "template.cpp");
            File.WriteAllText(main, "/*\n * Problem Name: \n * Problem Link: \n * Notes: \n */\nint main(){}");
            Check("missing fields added", Templates.AddHeaderFields(main));
            var m = Read(main);
            Check("header has Topics + Difficulty, code kept", m.Contains("Topics:") && m.Contains("Difficulty:") && m.Contains("int main"));
            Templates.ResetPracticeFile(main, null, tpl);
            Check("reset writes the template", Read(main).Contains("Problem Name:") && File.Exists(tpl));
        });

        var cfg = new AppConfig { RepoPath = repo, ResetAfterSave = false, AutoFetch = false };
        cfg.PracticeFiles.Add(main);
        Run("8 Quick save (no window)", () =>
        {
            File.WriteAllText(main, "/*\n * Problem Name: Repetitions\n * Problem Link: https://cses.fi/problemset/task/1069\n * Difficulty: Easy\n * Topics: strings\n */\nint main(){}");
            var q = QuickSave.RunAsync(cfg).GetAwaiter().GetResult();
            Check("quick save succeeded", q.Success, string.Join(" / ", q.Summary));
            var sum = string.Join(" ", q.Summary);
            Check("quick save title + summary", q.Title == "Saved: Repetitions" && sum.Contains("CSES/1069_Repetitions.cpp (new)") && sum.Contains("Pushed to GitHub"), q.Title + " / " + sum);
            Equal("quick save pushed", "Add CSES 1069 - Repetitions", Git(remote, "log", "-1", "--format=%s", "main"));
            Check("quick save log file", File.Exists(q.LogFile));
            var q2 = QuickSave.RunAsync(cfg).GetAwaiter().GetResult();
            Check("quick save again -> already saved", q2.Success && q2.Title.StartsWith("Already saved"));
            File.WriteAllText(main, "int main(){}");
            var q3 = QuickSave.RunAsync(cfg).GetAwaiter().GetResult();
            Check("quick save without header -> clear error (link required)", !q3.Success && string.Join(" ", q3.Summary).Contains("No problem link"));
        });

        Run("9 Browse + load into main.cpp", () =>
        {
            var rep = SolutionRepo.GetAll(repo).First(s => s.Name == "Repetitions");
            Check("solutions list has notes/fullpath fields", File.Exists(rep.FullPath) && rep.Notes is not null);
            File.WriteAllText(main, "// my unsaved work");
            var bk = PracticeFiles.Import(cfg, rep.RelPath);
            Check("main.cpp now holds the loaded solution", Read(main).Contains("Problem Name: Repetitions"));
            Check("old main.cpp backed up", bk is not null && File.Exists(bk) && Read(bk).Contains("my unsaved work"));
            for (int i = 0; i < 4; i++) { PracticeFiles.Backup(main, 3); Thread.Sleep(20); }
            Equal("backups pruned to the newest 3", 3, Directory.GetFiles(AppPaths.BackupDir).Length);
        });

        Run("10 Languages, link identity, dates, templates, settings", () =>
        {
            var py = "\"\"\"\nProblem Name: Two Sum\nProblem Link: https://leetcode.com/problems/two-sum/description/\nTopics: array\n\"\"\"\n\nimport sys\nprint(1)\n";
            var hp = Header.Parse(py);
            Check("python docstring header parsed", hp.HasHeader && hp.Fields.Get("Problem Name") == "Two Sum" && hp.Body.TrimStart().StartsWith("import sys"));
            var hh = Header.Parse("# Problem Name: Weird\n# Problem Link: https://cses.fi/problemset/task/1068\nn = int(input())\n");
            Check("python # comment header parsed", hh.HasHeader && hh.Fields.Get("Problem Link").Contains("1068") && hh.Body.StartsWith("n = int"));
            var hc = Header.Parse("// Problem Name: X\n// Problem Link: https://cses.fi/problemset/task/1069\n#include <stdio.h>\nint main(){}\n");
            Check("// header keeps #include in the body", hc.HasHeader && hc.Body.StartsWith("#include <stdio.h>"));
            Check("no header in plain C++ (#include is not a comment)", !Header.Parse("#include <iostream>\nint main(){}").HasHeader);
            var ipy = Info(py, ".py");
            Check("python file path", ipy.RelPath == "LeetCode/Two_Sum.py" && ipy.Language == "Python", "got " + ipy.RelPath);
            var rpy = Save(ipy, repo);
            var savedPy = Read(Path.Combine(repo, "LeetCode/Two_Sum.py"));
            Check("python saved with \"\"\" header, code kept", rpy.Success && savedPy.StartsWith("\"\"\"") && savedPy.Contains("Problem Name: Two Sum") && savedPy.Contains("import sys"));
            Check("python saved next to the C++ solution of the same problem", File.Exists(Path.Combine(repo, "LeetCode/Two_Sum.cpp")) && string.Join(" ", rpy.Log).Contains("another language"));
            var ic = Info("/*\n * Problem Name: Missing Number\n * Problem Link: https://cses.fi/problemset/task/1083\n */\n#include <stdio.h>\nint main(void){return 0;}\n", ".c");
            Equal("C file path", "CSES/1083_Missing_Number.c", ic.RelPath);
            Check("problem key: contest and problemset links are the same problem", Platforms.ProblemKey("https://codeforces.com/contest/4/problem/A") == Platforms.ProblemKey("http://www.codeforces.com/problemset/problem/4/a?locale=en"));
            Check("problem key: leetcode /description", Platforms.ProblemKey("https://leetcode.com/problems/two-sum/description/") == Platforms.ProblemKey("https://leetcode.com/problems/two-sum"));
            Check("problem key: other sites ignore query / trailing slash", Platforms.ProblemKey("https://example.com/p/7/?x=1") == Platforms.ProblemKey("http://example.com/p/7"));
            var cf2 = "/*\n * Problem Name: Two Arrays (other spelling)\n * Problem Link: https://codeforces.com/problemset/problem/1234/A\n */\nint main(){}\n";
            var rk = Save(Info(cf2), repo);
            Check("same problem via a different link spelling updates the same file", rk.IsUpdate && rk.RelPath == "Codeforces/1234A_Two_Arrays.cpp", "got " + rk.RelPath);
            var same = "/*\n * Problem Name: Watermelon\n * Problem Link: https://codeforces.com/problemset/problem/4/A\n */\nint main(){ return 4; }\n";
            var s1 = Save(Info(same), repo);
            var s2 = Save(Info(same.Replace("problemset/problem/4/A", "contest/4/problem/A")), repo);
            Check("same code, link written differently -> nothing new (first link kept)", s1.Commit.Length > 0 && s2.Success && s2.Commit.Length == 0 && Read(Path.Combine(repo, s1.RelPath)).Contains("problemset/problem/4/A"));
            var nolink = Save(Info("/*\n * Problem Name: No Link\n */\nint main(){}"), repo, indexes: false);
            Check("saving without a link is refused", !nolink.Success && string.Join(" ", nolink.Log).Contains("link is required"));
            var dcode = "/*\n * Problem Name: Distinct Numbers\n * Problem Link: https://cses.fi/problemset/task/1621\n */\nint main(){ return 0; }\n";
            var d1 = Info(dcode); d1.DateSolved = "2026-01-01"; d1.DateAuto = true;
            var r1 = Save(d1, repo);
            var r2 = Save(Info(dcode), repo);
            Check("same code on another day -> nothing new (first date kept)", r1.Commit.Length > 0 && r2.Success && r2.Commit.Length == 0 && Read(Path.Combine(repo, r1.RelPath)).Contains("Date Solved: 2026-01-01"));
            var r3 = Save(Info(dcode.Replace("return 0;", "return 0; /* faster */")), repo);
            Check("changed code -> update, first date still kept", r3.Commit.StartsWith("Update") && Read(Path.Combine(repo, r3.RelPath)).Contains("Date Solved: 2026-01-01"));
            var tpls = Templates.List(".cpp");
            Check("C++ templates installed (Basic first)", tpls.Count >= 6 && tpls[0].Name == "C++ - Basic", string.Join(", ", tpls.Select(t => t.Name)));
            Check("Python and C templates installed", Templates.List(".py").Count >= 3 && Templates.List(".c").Count >= 2);
            var pyT = Read(Templates.List(".py")[0].Path);
            Check("python template header is a docstring", pyT.StartsWith("\"\"\"") && Header.Parse(pyT).HasHeader);
            var tcfg = new AppConfig();
            Equal("default reset template = Basic", "C++ - Basic.cpp", Path.GetFileName(Templates.DefaultPathFor(tcfg, ".cpp")));
            tcfg.DefaultTemplates["C++"] = "C++ - Multiple test cases";
            Equal("chosen reset template used", "C++ - Multiple test cases.cpp", Path.GetFileName(Templates.DefaultPathFor(tcfg, ".cpp")));
            var mainPy = Path.Combine(tmp, "main.py"); File.WriteAllText(mainPy, "print(42)");
            Templates.ResetPracticeFile(mainPy, tcfg);
            Check("reset main.py uses the Python template", Read(mainPy).Contains("def main"));
            // old settings migrate
            var old = Path.Combine(tmp, "old-config.json");
            File.WriteAllText(old, $"{{ \"MainCppPath\": {System.Text.Json.JsonSerializer.Serialize(main)}, \"RepoPath\": {System.Text.Json.JsonSerializer.Serialize(repo)}, \"ResetAfterSave\": false, \"QuickSaveNotify\": \"notification\", \"ConfigVersion\": 3, \"SomeFutureKey\": [1,2] }}");
            var mc = AppConfig.Load(old);
            Check("old settings migrate: reset on, message box", mc.ResetAfterSave && mc.QuickSaveNotify == "dialog" && mc.PracticeFiles.Count == 1);
            mc.PracticeFiles = new() { main, mainPy };
            File.SetLastWriteTime(main, DateTime.Now.AddMinutes(-5)); File.SetLastWriteTime(mainPy, DateTime.Now);
            Equal("active practice file = most recently saved", Path.GetFullPath(mainPy), mc.ActivePracticeFile());
            mc.DefaultTemplates["Python"] = "Python - Fast input";
            mc.Save(old);
            var mc2 = AppConfig.Load(old);
            Check("practice files + default templates survive save/load", mc2.PracticeFiles.Count == 2 && mc2.ResetAfterSave && mc2.DefaultTemplates["Python"] == "Python - Fast input");
            Check("keys this version does not know are kept", Read(old).Contains("SomeFutureKey"));
            mc2.AutoFetch = false;
            File.WriteAllText(mainPy, "\"\"\"\nProblem Name: Weird Algorithm\nProblem Link: https://cses.fi/problemset/task/1068\n\"\"\"\nn = int(input())\n");
            File.SetLastWriteTime(mainPy, DateTime.Now.AddSeconds(5));
            mc2.DefaultTemplates.Remove("Python");
            var qp = QuickSave.RunAsync(mc2).GetAwaiter().GetResult();
            Check("quick save picks main.py and saves CSES/1068_Weird_Algorithm.py", qp.Success && qp.RelPath == "CSES/1068_Weird_Algorithm.py", string.Join(" / ", qp.Summary));
            Check("quick save reset main.py to the Python template", Read(mainPy).Contains("def main") && string.Join(" ", qp.Summary).Contains("main.py reset"));
            var bk2 = PracticeFiles.Import(mc2, "CSES/1068_Weird_Algorithm.py");
            Check("loading a .py solution goes into main.py", Read(mainPy).Contains("Weird Algorithm") && bk2 is not null);
        });

        Run("13 Local-only repo (git init, no GitHub, no commits yet)", () =>
        {
            var local = Path.Combine(tmp, "local-only"); Directory.CreateDirectory(local);
            Git(local, "init", "-q"); Git(local, "config", "user.email", "test@example.com"); Git(local, "config", "user.name", "tester");
            var lr = Save(Info(Code), local, push: true);
            Check("first save into an empty git init folder succeeds", lr.Success, string.Join(" / ", lr.Log));
            Check("nothing pushed, commit kept locally", !lr.Pushed && string.Join(" ", lr.Log).Contains("kept locally"));
            Equal("commit is in the local history", "Add Codeforces 1234A - Two Arrays", Git(local, "log", "-1", "--format=%s"));
            Check("README + indexes created", File.Exists(Path.Combine(local, "README.md")) && File.Exists(Path.Combine(local, "Index/BY_TOPIC.md")));
            var lr2 = Save(Info(Code), local, push: true);
            Check("saving the same code again = no change", lr2.Success && string.Join(" ", lr2.Log).Contains("No changes"));
            Equal("listed in solved problems", 1, SolutionRepo.GetAll(local).Count);
            Check("no GitHub link -> no web page offered", CPSaver.Core.Git.RepoWebUrl(local) is null && CPSaver.Core.Git.FileWebUrl(local, "a/b.cpp") is null);
            Check("result says not connected", lr.NoRemote);
            var noId = Path.Combine(tmp, "no-identity"); Directory.CreateDirectory(noId); Git(noId, "init", "-q");
            var emptyCfg = Path.Combine(tmp, "empty.gitconfig"); File.WriteAllText(emptyCfg, "");
            WithGitConfig(emptyCfg, () =>
            {
                var nr = Save(Info(Code), noId);
                Check("missing git name/email -> clear message", !nr.Success && string.Join(" ", nr.Log).Contains("git config --global user.name"));
                Check("missing git name/email -> nothing written", !Directory.Exists(Path.Combine(noId, "Codeforces")));
            });
        });

        Run("14 First-time setup helpers", () =>
        {
            var fresh = Path.Combine(tmp, "brand-new"); Directory.CreateDirectory(fresh);
            Equal("empty folder detected", RepoKind.Empty, CPSaver.Core.Git.RepoFolderKind(fresh));
            var tmpMain = Path.Combine(tmp, "cfgtest-main.cpp"); File.WriteAllText(tmpMain, "// x");
            var vc = new AppConfig { RepoPath = fresh }; vc.PracticeFiles.Add(tmpMain);
            Equal("empty folder is a valid setting", 0, vc.Validate().Count);
            var fr = Save(Info(Code), fresh, push: true);
            Check("save into an empty folder creates the repo and commits", fr.Success && Directory.Exists(Path.Combine(fresh, ".git")) && string.Join(" ", fr.Log).Contains("Created a new local git repo"), string.Join(" / ", fr.Log));
            Equal("new repo uses branch main", "main", Git(fresh, "rev-parse", "--abbrev-ref", "HEAD"));
            Equal("repo detected", RepoKind.Repo, CPSaver.Core.Git.RepoFolderKind(fresh));
            var withFiles = Path.Combine(tmp, "has-files"); Directory.CreateDirectory(withFiles); File.WriteAllText(Path.Combine(withFiles, "x.txt"), "x");
            Check("folder with files is not used silently", CPSaver.Core.Git.RepoFolderKind(withFiles) == RepoKind.Files && !Save(Info(Code), withFiles).Success);
            CPSaver.Core.Git.InitRepo(withFiles);
            Check("InitRepo keeps existing files", Directory.Exists(Path.Combine(withFiles, ".git")) && File.Exists(Path.Combine(withFiles, "x.txt")));
            var gh = Path.Combine(tmp, "github-stand-in.git"); Git(tmp, "init", "-q", "--bare", gh);
            Throws("connect rejects a non-link", () => GitHub.Connect(fresh, "not a link"));
            bool up = false; try { up = GitHub.Connect(fresh, gh); } catch (Exception ex) { Console.WriteLine("    " + ex.Message); }
            Check("connect uploads what was saved locally", up && Git(gh, "log", "-1", "--format=%s", "main") == "Add Codeforces 1234A - Two Arrays");
            var later = Save(Info(Code.Replace("int main(){}", "int main(){ return 1; }")), fresh, push: true);
            Check("after connecting, saves push", later.Success && later.Pushed, string.Join(" / ", later.Log));
            var gcfg = Path.Combine(tmp, "id.gitconfig"); File.WriteAllText(gcfg, "");
            var noId = Path.Combine(tmp, "no-identity");
            WithGitConfig(gcfg, () =>
            {
                Check("no identity detected", !CPSaver.Core.Git.Identity(noId).Ok);
                Throws("bad email rejected", () => CPSaver.Core.Git.SetIdentity("A", "not-an-email"));
                Throws("empty email -> friendly message", () => CPSaver.Core.Git.SetIdentity("A", ""), ex => ex.Message.StartsWith("Enter a valid email"));
                CPSaver.Core.Git.SetIdentity("Test User", "test@example.com");
                var id = CPSaver.Core.Git.Identity(noId);
                Check("identity saved and read back", id.Ok && id.Name == "Test User" && id.Email == "test@example.com");
                var nr2 = Save(Info(Code), noId);
                Check("save works once the identity is set", nr2.Success, string.Join(" / ", nr2.Log));
            });
            var proj = Path.Combine(tmp, "proj"); var projSrc = Path.Combine(proj, "src"); Directory.CreateDirectory(projSrc);
            File.WriteAllText(Path.Combine(projSrc, "main.cpp"), "// x");
            File.WriteAllText(Path.Combine(proj, "save_solution.bat"), "@echo off\r\nstart \"\" \"C:\\x\\CPSaverLauncher.exe\" open");
            File.WriteAllText(Path.Combine(proj, "quick_save.bat"), "@echo off\r\nstart \"\" wscript.exe \"C:\\x\\CPSaver.vbs\" -Quick");
            File.WriteAllText(Path.Combine(proj, "solved_problems.bat"), "@echo off\r\necho this one is the user's own");
            var lcfg = new AppConfig(); lcfg.PracticeFiles.Add(Path.Combine(projSrc, "main.cpp"));
            var gone = PracticeFiles.RemoveOldLaunchers(lcfg);
            Check("old launchers of version 2 removed", gone.Count == 2 && !File.Exists(Path.Combine(proj, "save_solution.bat")) && !File.Exists(Path.Combine(proj, "quick_save.bat")));
            Check("a .bat the user wrote is kept", File.Exists(Path.Combine(proj, "solved_problems.bat")));
            var tourPath = Path.Combine(tmp, "tour.json");
            var tc = AppConfig.Load(tourPath);
            Check("new install shows the tour once", !tc.TutorialShown);
            tc.TutorialShown = true; tc.Save(tourPath);
            Check("tour remembered as shown", AppConfig.Load(tourPath).TutorialShown);
        });

        Run("16 Level, stars, numbers, report", () =>
        {
            Check("level from rating", Levels.Of("800") == "Easy" && Levels.Of("1500") == "Medium" && Levels.Of("1800") == "Hard");
            Check("level from words", Levels.Of("medium") == "Medium" && Levels.Of("EASY") == "Easy");
            Check("level written by hand wins", Levels.Of("900", "Hard") == "Hard");
            Check("unknown difficulty = no level", Levels.Of("") == "" && Levels.Of("Div2 B") == "");
            Levels.MediumFrom = 1000; Levels.HardFrom = 1400;
            Check("cut-offs from the settings", Levels.Of("1100") == "Medium" && Levels.Of("1400") == "Hard");
            Levels.MediumFrom = 1200; Levels.HardFrom = 1800;
            Equal("difficulty sort: level, then rating", "Easy,800,1300,Hard,1900,",
                string.Join(",", new[] { "1900", "Easy", "1300", "800", "", "Hard" }.OrderBy(d => Levels.SortKey(d), StringComparer.Ordinal)));
            var lv = Path.Combine(tmp, "levels"); CPSaver.Core.Git.InitRepo(lv);
            Git(lv, "config", "user.email", "t@e.com"); Git(lv, "config", "user.name", "t");
            string Mk(string name, string link, string diff, string date, string extra) =>
                $"/*\n * Problem Name: {name}\n * Problem Link: {link}\n * Difficulty: {diff}\n * Date Solved: {date}\n{extra} */\nint main(){{}}\n";
            var r1 = Save(Info(Mk("Old One", "https://codeforces.com/problemset/problem/1/A", "1500", "2026-01-05", "")), lv);
            var r2 = Save(Info(Mk("Starry", "https://cses.fi/problemset/task/1068", "", "2026-02-01", " * Level: Medium\n * Starred: yes\n")), lv);
            var r3 = Save(Info(Mk("Newest", "https://leetcode.com/problems/two-sum/", "Easy", "2026-03-01", "")), lv);
            var py = "\"\"\"\nProblem Name: Old One\nProblem Link: https://codeforces.com/contest/1/problem/A\nDifficulty: 1500\nDate Solved: 2026-04-01\n\"\"\"\nprint(1)\n";
            var r4 = Save(Info(py, ".py"), lv);
            Check("saves with level and star", r1.Success && r2.Success && r3.Success && r4.Success);
            Check("level written into the header", Read(Path.Combine(lv, r1.RelPath)).Contains("Level: Medium"));
            var sols = SolutionRepo.GetAll(lv);
            var oldOnes = sols.Where(s => s.Name == "Old One").ToList();
            Check("numbers follow the solve order", sols.First(s => s.Name == "Starry").Number == 2 && sols.First(s => s.Name == "Newest").Number == 3);
            Check("same problem in two languages shares a number", oldOnes.Count == 2 && oldOnes.All(s => s.Number == 1));
            var starry = sols.First(s => s.Name == "Starry");
            Check("star and hand-written level read back", starry.Starred && starry.Level == "Medium");
            var r2b = Save(Info(Mk("Starry", "https://cses.fi/problemset/task/1068", "", "2026-02-01", "").Replace("int main(){}", "int main(){ return 0; }")), lv);
            starry = SolutionRepo.GetAll(lv).First(s => s.Name == "Starry");
            Check("re-save keeps the star and the level", r2b.Success && r2b.IsUpdate && starry.Starred && starry.Level == "Medium");
            var us = Saver.SetStarred(lv, starry.RelPath, false, false, true);
            Check("unstar from the list commits", us.Success && !SolutionRepo.GetAll(lv).First(s => s.Name == "Starry").Starred && Git(lv, "log", "-1", "--format=%s").StartsWith("Unstar "));
            var ss = Saver.SetStarred(lv, r3.RelPath, true, false, true);
            var readme = Read(Path.Combine(lv, "README.md"));
            Check("README lists starred problems and levels", ss.Success && readme.Contains("### Starred") && readme.Contains("By level:"));
            var byDiff = Read(Path.Combine(lv, "Index/BY_DIFFICULTY.md"));
            Check("difficulty index grouped by level, with numbers", byDiff.Contains("## Medium") && byDiff.Contains("| # | Problem"));
            Equal("old headers: \"Level: 1500\" counts as the difficulty", "1500", Info("/*\n * Problem Name: X\n * Problem Link: https://x.com/1\n * Level: 1500\n */\n").Difficulty);
            var pyStar = Saver.SetStarred(lv, r4.RelPath, true, false, false);
            var pyText = Read(Path.Combine(lv, r4.RelPath));
            Check("starring a Python solution keeps its \"\"\" header (fixed in 3.0)", pyStar.Success && pyText.StartsWith("\"\"\"") && pyText.Contains("Starred: yes") && !pyText.Contains("/*"));
            var rd = ReportData.Build(lv, new DateTime(2026, 3, 2));
            Check("report data: problems counted once", rd.Total == 3 && rd.Files == 4, $"total {rd.Total}, files {rd.Files}");
            Check("report data: streaks", rd.LongestStreak >= 1 && rd.CurrentStreak == 1, $"longest {rd.LongestStreak}, current {rd.CurrentStreak}");
            var lines = Saver.RebuildIndexes(lv, false);
            Check("rebuild index commits the changed indexes", lines.Contains("Committed: Rebuild solution indexes") && Git(lv, "log", "-1", "--format=%s") == "Rebuild solution indexes", string.Join(" / ", lines));
            lines = Saver.RebuildIndexes(lv, false);
            Check("rebuild index again: already up to date", lines.Any(l => l.Contains("already up to date")), string.Join(" / ", lines));
        });
    }

    /// <summary>Runs <paramref name="body"/> with git reading only <paramref name="globalConfig"/> (no system config).</summary>
    private static void WithGitConfig(string globalConfig, Action body)
    {
        var oldG = Environment.GetEnvironmentVariable("GIT_CONFIG_GLOBAL");
        var oldS = Environment.GetEnvironmentVariable("GIT_CONFIG_NOSYSTEM");
        Environment.SetEnvironmentVariable("GIT_CONFIG_GLOBAL", globalConfig);
        Environment.SetEnvironmentVariable("GIT_CONFIG_NOSYSTEM", "1");
        try { body(); }
        finally
        {
            Environment.SetEnvironmentVariable("GIT_CONFIG_GLOBAL", oldG);
            Environment.SetEnvironmentVariable("GIT_CONFIG_NOSYSTEM", oldS);
        }
    }
}
