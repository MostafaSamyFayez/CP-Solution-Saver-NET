using CPSaver.Core;
using CPSaver.Tests;

// Self-test for CP Solution Saver's core. Uses temporary repos and a local "remote", so nothing
// touches your real solutions repo, settings or GitHub.
//   dotnet run --project tests/CPSaver.Tests            (offline)
//   dotnet run --project tests/CPSaver.Tests -- online  (also the Codeforces/LeetCode lookups)
//   dotnet run --project tests/CPSaver.Tests -- demo <folder>  (a demo repo + settings, see Demo.cs)

if (args.Length >= 2 && args[0].Equals("demo", StringComparison.OrdinalIgnoreCase)) return Demo.Run(args[1]);

var online = args.Any(a => a.Equals("online", StringComparison.OrdinalIgnoreCase) || a.Equals("--online", StringComparison.OrdinalIgnoreCase));
var tmp = Path.Combine(Path.GetTempPath(), "cpsaver-test-" + Guid.NewGuid().ToString("N")[..8]);
Directory.CreateDirectory(tmp);
Environment.SetEnvironmentVariable("CPSAVER_DATA_DIR", Path.Combine(tmp, "appdata"));   // keep backups/logs out of %APPDATA%
// git needs a name + email to commit; on a PC (or CI machine) without one, use a test identity
if (!Git.Identity(tmp).Ok)
{
    var id = Path.Combine(tmp, "test-identity.gitconfig");
    File.WriteAllText(id, "[user]\n\tname = CP Saver Tests\n\temail = tests@example.com\n");
    Environment.SetEnvironmentVariable("GIT_CONFIG_GLOBAL", id);
}
Console.WriteLine($"CP Solution Saver core tests  ({Git.Version()}, .NET {Environment.Version})");
try
{
    ParityTests.RunAll(tmp);
    CoreTests.RunAll(tmp);
    ExtraTests.RunAll(tmp);
    if (online) OnlineTests.RunAll();
}
finally
{
    try { ForceDelete(tmp); } catch { }
}

Console.WriteLine();
if (T.Fail > 0)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine("Failures:");
    foreach (var f in T.Failures) Console.WriteLine("  - " + f);
    Console.ResetColor();
}
Console.ForegroundColor = T.Fail == 0 ? ConsoleColor.Green : ConsoleColor.Red;
Console.WriteLine($"{T.Pass} passed, {T.Fail} failed");
Console.ResetColor();
return T.Fail == 0 ? 0 : 1;

static void ForceDelete(string dir)
{
    // git makes its object files read-only
    foreach (var f in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories)) File.SetAttributes(f, FileAttributes.Normal);
    Directory.Delete(dir, true);
}
