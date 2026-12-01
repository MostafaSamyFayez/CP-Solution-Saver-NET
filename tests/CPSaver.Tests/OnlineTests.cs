using CPSaver.Core;
using static CPSaver.Tests.T;

namespace CPSaver.Tests;

/// <summary>Looks real problems up online (run with the "online" argument).</summary>
public static class OnlineTests
{
    public static void RunAll()
    {
        Run("Online lookups", () =>
        {
            var cf = MetadataFetcher.Fetch("https://codeforces.com/problemset/problem/4/A");
            Check("Codeforces 4A: name, rating, tags", cf.Ok && cf.Name == "Watermelon" && cf.Difficulty == "800" && cf.Topics.Contains("math"), cf.Message);
            var lc = MetadataFetcher.Fetch("https://leetcode.com/problems/two-sum/");
            Check("LeetCode two-sum: name, id, difficulty", lc.Ok && lc.Name == "Two Sum" && lc.Id == "0001" && lc.Difficulty == "Easy", lc.Message);
            var cses = MetadataFetcher.Fetch("https://cses.fi/problemset/task/1068");
            Check("CSES 1068: name", cses.Ok && cses.Name == "Weird Algorithm", cses.Message);
            var bad = MetadataFetcher.Fetch("https://codeforces.com/problemset/problem/999999/Z");
            Check("unknown problem -> clear message, no exception", !bad.Ok && bad.Message.Length > 0, bad.Message);
        });
    }
}
