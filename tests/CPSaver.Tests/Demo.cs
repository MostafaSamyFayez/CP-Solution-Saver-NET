using CPSaver.Core;

namespace CPSaver.Tests;

/// <summary>
/// Makes a demo setup (for screenshots and for trying the app without touching your real data):
///   dotnet run --project tests/CPSaver.Tests -- demo C:\temp\cp-demo
/// creates C:\temp\cp-demo\repo (about 60 saved solutions over the last months), \practice\main.cpp and
/// \data\config.json. Then start the app with  set CPSAVER_DATA_DIR=C:\temp\cp-demo\data
/// </summary>
public static class Demo
{
    record P(string Name, string Link, string Difficulty, string Topics, string Ext = ".cpp", bool Star = false);

    static readonly P[] Problems =
    {
        new("Watermelon", "https://codeforces.com/problemset/problem/4/A", "800", "brute force, math"),
        new("Way Too Long Words", "https://codeforces.com/problemset/problem/71/A", "800", "strings"),
        new("Team", "https://codeforces.com/problemset/problem/231/A", "800", "brute force, greedy"),
        new("Two Sum", "https://leetcode.com/problems/two-sum/", "Easy", "Array, Hash Table"),
        new("Bit++", "https://codeforces.com/problemset/problem/282/A", "800", "implementation"),
        new("Theatre Square", "https://codeforces.com/problemset/problem/1/A", "1000", "math"),
        new("Weird Algorithm", "https://cses.fi/problemset/task/1068", "", "Introductory Problems"),
        new("Valid Parentheses", "https://leetcode.com/problems/valid-parentheses/", "Easy", "String, Stack"),
        new("Product", "https://atcoder.jp/contests/abc086/tasks/abc086_a", "", "math", ".py"),
        new("String Task", "https://codeforces.com/problemset/problem/118/A", "1000", "implementation, strings"),
        new("Missing Number", "https://cses.fi/problemset/task/1083", "", "Introductory Problems"),
        new("Football", "https://codeforces.com/problemset/problem/96/A", "900", "implementation, strings"),
        new("Climbing Stairs", "https://leetcode.com/problems/climbing-stairs/", "Easy", "Math, Dynamic Programming, Memoization"),
        new("Next Round", "https://codeforces.com/problemset/problem/158/A", "800", "implementation"),
        new("Beautiful Matrix", "https://codeforces.com/problemset/problem/263/A", "800", "implementation"),
        new("Best Time to Buy and Sell Stock", "https://leetcode.com/problems/best-time-to-buy-and-sell-stock/", "Easy", "Array, Dynamic Programming"),
        new("Helpful Maths", "https://codeforces.com/problemset/problem/339/A", "800", "greedy, implementation, sortings, strings"),
        new("Petya and Strings", "https://codeforces.com/problemset/problem/112/A", "800", "implementation, strings"),
        new("Contains Duplicate", "https://leetcode.com/problems/contains-duplicate/", "Easy", "Array, Hash Table, Sorting", ".py"),
        new("Young Physicist", "https://codeforces.com/problemset/problem/69/A", "1000", "implementation, math"),
        new("Twins", "https://codeforces.com/problemset/problem/160/A", "900", "greedy, sortings"),
        new("Reverse Linked List", "https://leetcode.com/problems/reverse-linked-list/", "Easy", "Linked List, Recursion"),
        new("Soldier and Bananas", "https://codeforces.com/problemset/problem/546/A", "800", "brute force, implementation, math"),
        new("Sereja and Dima", "https://codeforces.com/problemset/problem/381/A", "800", "greedy, implementation, two pointers"),
        new("Apartments", "https://cses.fi/problemset/task/1084", "", "Sorting and Searching"),
        new("Worms", "https://codeforces.com/problemset/problem/474/B", "1200", "binary search, implementation"),
        new("Group Anagrams", "https://leetcode.com/problems/group-anagrams/", "Medium", "Array, Hash Table, String, Sorting"),
        new("Vanya and Lanterns", "https://codeforces.com/problemset/problem/492/B", "1200", "binary search, implementation, math, sortings"),
        new("3Sum", "https://leetcode.com/problems/3sum/", "Medium", "Array, Two Pointers, Sorting"),
        new("Restaurant Customers", "https://cses.fi/problemset/task/1619", "", "Sorting and Searching"),
        new("Pair of Topics", "https://codeforces.com/problemset/problem/1324/D", "1400", "binary search, data structures, sortings, two pointers"),
        new("Course Schedule", "https://leetcode.com/problems/course-schedule/", "Medium", "Depth-First Search, Breadth-First Search, Graph, Topological Sort", ".cpp", true),
        new("Maximum Median", "https://codeforces.com/problemset/problem/1201/C", "1400", "binary search, greedy, math, sortings"),
        new("Counting Rooms", "https://cses.fi/problemset/task/1192", "", "Graph Algorithms"),
        new("Longest Increasing Subsequence", "https://leetcode.com/problems/longest-increasing-subsequence/", "Medium", "Array, Binary Search, Dynamic Programming"),
        new("Given Length and Sum of Digits...", "https://codeforces.com/problemset/problem/489/C", "1400", "dp, greedy, implementation"),
        new("Merge k Sorted Lists", "https://leetcode.com/problems/merge-k-sorted-lists/", "Hard", "Linked List, Divide and Conquer, Heap (Priority Queue), Merge Sort"),
        new("Interesting drink", "https://codeforces.com/problemset/problem/706/B", "1100", "binary search, dp, implementation"),
        new("Shift only", "https://atcoder.jp/contests/abc081/tasks/abc081_b", "", "implementation", ".py"),
        new("Divisibility Problem", "https://codeforces.com/problemset/problem/1328/A", "800", "math"),
        new("Longest Substring Without Repeating Characters", "https://leetcode.com/problems/longest-substring-without-repeating-characters/", "Medium", "Hash Table, String, Sliding Window", ".cpp", true),
        new("K-th Not Divisible by n", "https://codeforces.com/problemset/problem/1352/C", "1200", "binary search, math"),
        new("Same Differences", "https://codeforces.com/problemset/problem/1520/D", "1200", "data structures, hashing, math"),
        new("Registration system", "https://codeforces.com/problemset/problem/4/C", "1300", "data structures, hashing, implementation"),
        new("Dice Combinations", "https://cses.fi/problemset/task/1633", "", "Dynamic Programming", ".cpp", true),
        new("T-primes", "https://codeforces.com/problemset/problem/230/B", "1300", "binary search, implementation, math, number theory"),
        new("Number of Islands", "https://leetcode.com/problems/number-of-islands/", "Medium", "Array, Depth-First Search, Breadth-First Search, Union Find, Matrix"),
        new("Books", "https://codeforces.com/problemset/problem/279/B", "1400", "binary search, brute force, implementation, two pointers"),
        new("Coins", "https://atcoder.jp/contests/abc087/tasks/abc087_b", "", "brute force"),
        new("Coin Change", "https://leetcode.com/problems/coin-change/", "Medium", "Array, Dynamic Programming, Breadth-First Search", ".cpp", true),
        new("Boredom", "https://codeforces.com/problemset/problem/455/A", "1500", "dp"),
        new("Winner", "https://codeforces.com/problemset/problem/2/A", "1500", "hashing, implementation"),
        new("Kefa and Park", "https://codeforces.com/problemset/problem/580/C", "1500", "dfs and similar, graphs, trees"),
        new("Product of Array Except Self", "https://leetcode.com/problems/product-of-array-except-self/", "Medium", "Array, Prefix Sum", ".py"),
        new("Number of Ways", "https://codeforces.com/problemset/problem/466/C", "1700", "binary search, brute force, data structures, dp, two pointers"),
        new("Trapping Rain Water", "https://leetcode.com/problems/trapping-rain-water/", "Hard", "Array, Two Pointers, Dynamic Programming, Stack, Monotonic Stack", ".cpp", true),
        new("Dijkstra?", "https://codeforces.com/problemset/problem/20/C", "1900", "graphs, shortest paths", ".cpp", true),
        new("Median of Two Sorted Arrays", "https://leetcode.com/problems/median-of-two-sorted-arrays/", "Hard", "Array, Binary Search, Divide and Conquer"),
    };

    const string CppBody = """
        #include <bits/stdc++.h>
        using namespace std;

        int main() {
            ios::sync_with_stdio(false);
            cin.tie(nullptr);

            int n;
            cin >> n;
            vector<long long> a(n);
            for (auto &x : a) cin >> x;

            long long answer = 0;
            for (int i = 0; i < n; i++) answer = max(answer, a[i]);
            cout << answer << '\n';
            return 0;
        }
        """;

    const string PyBody = """
        import sys
        input = sys.stdin.readline


        def main():
            n = int(input())
            a = list(map(int, input().split()))
            print(max(a))


        main()
        """;

    public static int Run(string root)
    {
        root = Path.GetFullPath(root);
        var repo = Path.Combine(root, "repo");
        var practice = Path.Combine(root, "practice");
        var data = Path.Combine(root, "data");
        if (Directory.Exists(repo) && Directory.EnumerateFileSystemEntries(repo).Any())
        {
            Console.WriteLine($"{repo} is not empty: choose another folder.");
            return 1;
        }
        Directory.CreateDirectory(repo); Directory.CreateDirectory(practice); Directory.CreateDirectory(data);
        Environment.SetEnvironmentVariable("CPSAVER_DATA_DIR", data);

        Git.Run(repo, "init", "-q", "-b", "main");
        Git.Run(repo, "config", "user.name", "Demo User");
        Git.Run(repo, "config", "user.email", "demo@example.com");

        // dates: the last 10 days in a row (a streak), busy recent weeks, sparser earlier months
        var rnd = new Random(7);
        var today = DateTime.Today;
        var n = Problems.Length;
        var dates = new DateTime[n];
        int[] recent = { 0, 1, 1, 2, 3, 4, 4, 5, 6, 7, 8, 9 };          // days ago, newest first
        for (int k = 0; k < n; k++)
        {
            int ago = k < recent.Length ? recent[k]
                : 12 + (int)Math.Round(Math.Pow((k - recent.Length + rnd.NextDouble()) / (n - recent.Length), 1.6) * 320);
            dates[n - 1 - k] = today.AddDays(-ago).AddMinutes(9 * 60 + rnd.Next(14 * 60));   // between 09:00 and 23:00
        }
        for (int i = 0; i < n; i++)
        {
            var p = Problems[i];
            var day = dates[i];
            var py = p.Ext == ".py";
            var lines = new List<string>
            {
                py ? "\"\"\"" : "/*",
                $"{(py ? "" : " * ")}Problem Name: {p.Name}",
                $"{(py ? "" : " * ")}Problem Link: {p.Link}",
            };
            if (p.Difficulty.Length > 0) lines.Add($"{(py ? "" : " * ")}Difficulty: {p.Difficulty}");
            lines.Add($"{(py ? "" : " * ")}Topics: {p.Topics}");
            lines.Add($"{(py ? "" : " * ")}Date Solved: {SolveDate.ToText(day)}");
            if (p.Star) lines.Add($"{(py ? "" : " * ")}Starred: yes");
            lines.Add(py ? "\"\"\"" : " */");
            var code = string.Join("\n", lines) + "\n\n" + (py ? PyBody : CppBody) + "\n";
            var info = SolutionInfo.FromCode(code, p.Ext);
            var r = Saver.Save(info, repo, new SaveOptions { Push = false, UpdateIndexes = true });
            Console.WriteLine((r.Success ? "  saved  " : "  FAILED ") + (r.Success ? r.RelPath : r.Error));
        }

        var main = Path.Combine(practice, "main.cpp");
        File.WriteAllText(main, """
            /*
             * Problem Name: Wrong Subtraction
             * Problem Link: https://codeforces.com/problemset/problem/977/A
             */

            #include <bits/stdc++.h>
            using namespace std;

            int main() {
                long long n;
                int k;
                cin >> n >> k;
                while (k--) {
                    if (n % 10 == 0) n /= 10;
                    else n--;
                }
                cout << n << '\n';
                return 0;
            }

            """.Replace("\r\n", "\n"));

        var cfg = new AppConfig
        {
            RepoPath = repo,
            MainCppPath = main,
            PracticeFiles = new List<string> { main },
            TutorialShown = true,
            PushAfterSave = false,
            AutoUpdateCheck = false,
            StartWithWindows = false,
            KeepLegacyVersion = true,
            Theme = "Light",
        };
        cfg.Save(Path.Combine(data, "config.json"));

        Console.WriteLine();
        Console.WriteLine($"Demo ready in {root}");
        Console.WriteLine($"  set CPSAVER_DATA_DIR={data}");
        return 0;
    }
}
