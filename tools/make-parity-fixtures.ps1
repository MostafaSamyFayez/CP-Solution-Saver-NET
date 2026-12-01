<#
    Generates tests/CPSaver.Tests/Fixtures/parity from the PowerShell version (2.x) of CP Solution Saver,
    so the C# port can be checked to produce exactly the same headers, files and indexes.
    Usage (needs PowerShell 7 and the old repo):  pwsh tools/make-parity-fixtures.ps1 -OldRepo ../CP-Solution-Saver
#>
param([Parameter(Mandatory)][string]$OldRepo)
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $OldRepo 'app/src/CPSaver.Core.psm1') -Force -DisableNameChecking
$out = Join-Path $PSScriptRoot '../tests/CPSaver.Tests/Fixtures/parity'
if (Test-Path $out) { Remove-Item $out -Recurse -Force }
New-Item -ItemType Directory -Path $out -Force | Out-Null
$today = (Get-Date).ToString('yyyy-MM-dd')
function Norm([string]$s) { $s.Replace($today, 'TODAY') }
function Save-Json($obj, $name) { [IO.File]::WriteAllText((Join-Path $out $name), ($obj | ConvertTo-Json -Depth 8), (New-Object System.Text.UTF8Encoding($false))) }

# ---- headers and saved-file text
$cases = @(
    @{ Name = 'aliases-crlf'; Ext = '.cpp'; Code = "/*`r`n * Name: Two Arrays`r`n * Link: https://codeforces.com/contest/1234/problem/a`r`n * Tags: greedy, Sortings`r`n * Rating: 1300`r`n * Time Complexity: O(n log n)`r`n * Notes: first line`r`n *   second line`r`n */`r`n`r`n#include <iostream>`r`nint main(){}`r`n" },
    @{ Name = 'plain-comment'; Ext = '.cpp'; Code = "/* just a comment */`nint main(){}" },
    @{ Name = 'python-docstring'; Ext = '.py'; Code = "`"`"`"`nProblem Name: Two Sum`nProblem Link: https://leetcode.com/problems/two-sum/description/`nTopics: array`n`"`"`"`n`nimport sys`nprint(1)`n" },
    @{ Name = 'python-hash'; Ext = '.py'; Code = "# Problem Name: Weird`n# Problem Link: https://cses.fi/problemset/task/1068`nn = int(input())`n" },
    @{ Name = 'slashes-include'; Ext = '.c'; Code = "// Problem Name: X`n// Problem Link: https://cses.fi/problemset/task/1069`n#include <stdio.h>`nint main(){}`n" },
    @{ Name = 'no-header'; Ext = '.cpp'; Code = "#include <iostream>`nint main(){}" },
    @{ Name = 'shebang'; Ext = '.py'; Code = "#!/usr/bin/env python3`n`"`"`"`nProblem Name: Shebang`nProblem Link: https://atcoder.jp/contests/abc300/tasks/abc300_a`nDifficulty: 100`n`"`"`"`nprint(2)`n" },
    @{ Name = 'level-as-rating'; Ext = '.cpp'; Code = "/*`n * Problem Name: X`n * Problem Link: https://x.com/1`n * Level: 1500`n */`n" },
    @{ Name = 'star-level-notes'; Ext = '.cpp'; Code = "/*`n * Problem Name: Starry | Pipe`n * Problem Link: https://cses.fi/problemset/task/1068`n * Level: medium`n * Starred: yes`n * Date Solved: 2026-02-01`n * Notes: idea one`n * Idea: continuation stays in notes`n * second line`n */`n`n`n#include <bits/stdc++.h>`nint main(){ return 0; }`n" },
    @{ Name = 'unknown-keys-order'; Ext = '.java'; Code = "/*`n * Memory: 256 MB`n * Problem Link: https://codeforces.com/gym/104114/problem/B`n * Problem Name: Gym B`n * Complexity: O(n)`n * Difficulty: Hard`n * Date Solved: 2025-12-31`n */`npublic class Main {}`n" },
    @{ Name = 'leetcode-easy'; Ext = '.cpp'; Code = "/*`n * Problem Name: Two Sum`n * Problem Link: https://leetcode.com/problems/two-sum/`n * Difficulty: Easy`n */`nclass Solution {};`n" },
    @{ Name = 'url-in-notes'; Ext = '.cpp'; Code = "/*`n * Problem Name: Url Notes`n * Problem Link: https://www.spoj.com/problems/PRIME1/`n * Notes: see`n * https://example.com/editorial`n * Topics: math; number theory, Math`n */`nint main(){}`n" },
    @{ Name = 'empty'; Ext = '.cpp'; Code = "" },
    @{ Name = 'bom-tabs'; Ext = '.cpp'; Code = ([string][char]0xFEFF) + "/*`n`t* Problem Name:   Tabbed   `n`t* Problem Link: https://www.codechef.com/problems/FLOW001`n`t* Platform: CodeChef`n*/`r`nint main(){}" },
    @{ Name = 'unicode-name'; Ext = '.cpp'; Code = "/*`n * Problem Name: R$([char]0xE9)sum$([char]0xE9) $([char]0x2014) Unicode$([char]0x2019)s A+B?`n * Problem Link: https://open.kattis.com/problems/hello`n */`nint main(){}`n" }
)
$hres = @()
foreach ($c in $cases) {
    $h = Read-CPHeader $c.Code
    $fields = @(); foreach ($k in $h.Fields.Keys) { $fields += ,@($k, [string]$h.Fields[$k]) }
    $info = New-CPSolutionInfo -Code $c.Code -Extension $c.Ext
    $hres += [ordered]@{
        Name = $c.Name; Ext = $c.Ext; Code = $c.Code
        HasHeader = [bool]$h.HasHeader; Style = $h.Style; Prefix = $h.Prefix; Body = $h.Body; Newline = $h.Newline; Fields = $fields
        Info = [ordered]@{ Name = $info.Name; Link = $info.Link; Platform = $info.Platform; Id = $info.Id; Difficulty = $info.Difficulty; Level = $info.Level
            Starred = [bool]$info.Starred; StarredSet = [bool]$info.StarredSet; LevelSet = [bool]$info.LevelSet; Topics = @($info.Topics); Notes = $info.Notes
            DateSolved = (Norm $info.DateSolved); DateAuto = [bool]$info.DateAuto; Key = $info.Key; FileBase = $info.FileBase; RelPath = $info.RelPath; Language = $info.Language; Style = $info.Style }
        FileText = (Norm (ConvertTo-CPSolutionText $info))
    }
}
Save-Json $hres 'headers.json'

# ---- platforms, keys, levels, safe names
$urls = @('https://codeforces.com/contest/1234/problem/A', 'https://codeforces.com/problemset/problem/4/A', 'http://www.codeforces.com/problemset/problem/4/a?locale=en',
  'https://codeforces.com/gym/104114/problem/B', 'https://codeforces.com/blog/entry/1', 'https://leetcode.com/problems/two-sum/description/', 'https://leetcode.cn/problems/Two-Sum',
  'https://atcoder.jp/contests/abc300/tasks/abc300_a', 'https://cses.fi/problemset/task/1068', 'https://cses.fi/alon/task/1001', 'https://www.spoj.com/problems/prime1/',
  'https://www.codechef.com/START100/problems/flow001', 'https://open.kattis.com/problems/Hello', 'https://www.hackerrank.com/challenges/Solve-Me-First/problem',
  'https://vjudge.net/problem/UVA-100', 'https://vjudge.net/contest/1', 'https://onlinejudge.org/index.php?x=1', 'https://www.eolymp.com/en/problems/1',
  'https://example.com/p/7/?x=1', 'http://example.com/p/7', 'https://example.com/p/7/description/', '', 'not a url')
$pres = @(); foreach ($u in $urls) { $p = Get-CPPlatformInfo $u; $pres += [ordered]@{ Url = $u; Platform = $p.Platform; Id = $p.Id; Slug = $p.Slug; ContestId = $p.ContestId; Index = $p.Index; Key = (Get-CPProblemKey $u) } }
Save-Json $pres 'platforms.json'
$diffs = @('800', '1199', '1200', '1799', '1800', '3500', 'Rating 1500', 'r900', 'rating: 2000', 'Easy', 'MEDIUM', ' hard ', 'beginner', 'Div2 B', '', '99', '12345', 'expert')
$lres = @(); foreach ($d in $diffs) { $lres += [ordered]@{ Difficulty = $d; Level = (Get-CPLevel $d); Rating = (Get-CPRatingNumber $d); SortKey = (Get-CPDifficultySortKey $d) } }
Save-Json $lres 'levels.json'
$names = @('Two Arrays', 'A + B = C?', "Don't Stop", ("R" + [char]0xE9 + "sum" + [char]0xE9 + " " + [char]0x2014 + " Unicode" + [char]0x2019 + "s A+B?"), '  __x__  ', 'a/b\c:d*e?f"g<h>i|j', ('x' * 100), '1234A', '', 'C++ (hard) [v2]')
$sres = @(); foreach ($n in $names) { $sres += [ordered]@{ Text = $n; Safe = (Get-CPSafeFileName $n) } }
Save-Json $sres 'safenames.json'

# ---- indexes for a sample repo
$repo = Join-Path $out 'repo'; New-Item -ItemType Directory -Path $repo | Out-Null
$mk = { param($name, $link, $diff, $date, $extra, $topics) "/*`n * Problem Name: $name`n * Problem Link: $link`n * Difficulty: $diff`n * Topics: $topics`n * Date Solved: $date`n$extra */`nint main(){}`n" }
$samples = @(
    @{ Path = 'Codeforces/4A_Watermelon.cpp'; Code = (& $mk 'Watermelon' 'https://codeforces.com/problemset/problem/4/A' '800' '2026-01-05' '' 'math, brute force') },
    @{ Path = 'Codeforces/1234A_Two_Arrays.cpp'; Code = (& $mk 'Two Arrays' 'https://codeforces.com/contest/1234/problem/A' '1300' '2026-01-05' " * Starred: yes`n" 'greedy, Sortings') },
    @{ Path = 'Codeforces/1A_Theatre_Square.cpp'; Code = (& $mk 'Theatre Square' 'https://codeforces.com/problemset/problem/1/A' '1000' '2026-02-10' '' 'math') },
    @{ Path = 'Codeforces/2000E_Hard_One.cpp'; Code = (& $mk 'Hard | One' 'https://codeforces.com/contest/2000/problem/E' '2100' '2026-03-01' '' 'dp, graphs') },
    @{ Path = 'LeetCode/0001_Two_Sum.cpp'; Code = (& $mk 'Two Sum' 'https://leetcode.com/problems/two-sum/' 'Easy' '2026-02-01' '' 'array, hash table') },
    @{ Path = 'LeetCode/0001_Two_Sum.py'; Code = "`"`"`"`nProblem Name: Two Sum`nProblem Link: https://leetcode.com/problems/two-sum/`nDifficulty: Easy`nDate Solved: 2026-02-03`n`"`"`"`nprint(1)`n" },
    @{ Path = 'LeetCode/0042_Trapping_Rain_Water.cpp'; Code = (& $mk 'Trapping Rain Water' 'https://leetcode.com/problems/trapping-rain-water/' 'Hard' '2026-03-01' " * Starred: yes`n" 'array, two pointers, dp') },
    @{ Path = 'CSES/1068_Weird_Algorithm.cpp'; Code = (& $mk 'Weird Algorithm' 'https://cses.fi/problemset/task/1068' '' '2026-02-10' " * Level: Medium`n" 'introductory') },
    @{ Path = 'CSES/1069_Repetitions.cpp'; Code = (& $mk 'Repetitions' 'https://cses.fi/problemset/task/1069' '' '2026-02-11' '' '') },
    @{ Path = 'AtCoder/abc300_a_N-choice_question.cpp'; Code = (& $mk 'N-choice question' 'https://atcoder.jp/contests/abc300/tasks/abc300_a' '100' '2026-01-20' '' 'implementation') },
    @{ Path = 'Other/Some Problem.cpp'; Code = "// no header here`nint main(){}`n" },
    @{ Path = 'Index/ignored.cpp'; Code = (& $mk 'Ignored' 'https://x.com/ignored' '' '2026-01-01' '' '') }
)
foreach ($s in $samples) { $f = Join-Path $repo $s.Path; New-Item -ItemType Directory -Path (Split-Path $f) -Force | Out-Null; [IO.File]::WriteAllText($f, $s.Code, (New-Object System.Text.UTF8Encoding($false))) }
(Get-Item (Join-Path $repo 'Other/Some Problem.cpp')).LastWriteTime = [datetime]'2026-01-15 12:00'
[IO.File]::WriteAllText((Join-Path $repo 'README.md'), "# My solutions`n`nHand-written intro stays.`n", (New-Object System.Text.UTF8Encoding($false)))
Copy-Item -LiteralPath $repo -Destination (Join-Path $out 'repo-input') -Recurse
Update-CPIndexes -RepoPath $repo | Out-Null
$exp = Join-Path $out 'expected'; New-Item -ItemType Directory -Path (Join-Path $exp 'Index') -Force | Out-Null
foreach ($f in @('README.md', 'Index/BY_PLATFORM.md', 'Index/BY_TOPIC.md', 'Index/BY_DIFFICULTY.md')) {
    [IO.File]::WriteAllText((Join-Path $exp $f), (Norm ([IO.File]::ReadAllText((Join-Path $repo $f)))), (New-Object System.Text.UTF8Encoding($false)))
}
$nums = @(); foreach ($s in (Get-CPAllSolutions $repo | Sort-Object RelPath)) { $nums += [ordered]@{ RelPath = $s.RelPath; Number = $s.Number; Level = $s.Level; Platform = $s.Platform; Name = $s.Name; DateSolved = $s.DateSolved; Starred = [bool]$s.Starred } }
Save-Json $nums 'solutions.json'
$rd = Get-CPReportData -RepoPath $repo -Today ([datetime]'2026-03-02')
Save-Json ([ordered]@{ Total = $rd.Total; Files = $rd.Files; Week = $rd.Week; Month = $rd.Month; ActiveDays = $rd.ActiveDays; CurrentStreak = $rd.CurrentStreak; LongestStreak = $rd.LongestStreak }) 'report.json'
Remove-Item $repo -Recurse -Force
Write-Host "Fixtures written to $out"
