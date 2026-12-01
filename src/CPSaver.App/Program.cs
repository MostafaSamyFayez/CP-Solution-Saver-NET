using CPSaver.App.Services;
using Velopack;

namespace CPSaver.App;

/// <summary>
/// Entry point. Velopack runs first: the installer and updater start the exe with special arguments
/// (install / update / uninstall hooks) and those must finish quickly without any window.
/// </summary>
public static class Program
{
    /// <summary>True on the first start after installing: the welcome tour is shown.</summary>
    public static bool FirstRunAfterInstall { get; private set; }

    [STAThread]
    public static void Main(string[] args)
    {
        VelopackApp.Build()
            .OnAfterInstallFastCallback(_ => AutoStart.Set(true))          // start with Windows (can be turned off in Settings)
            .OnAfterUpdateFastCallback(_ => AutoStart.RefreshPath())
            .OnBeforeUninstallFastCallback(_ => AutoStart.Set(false))      // leave nothing behind in the registry
            .OnFirstRun(_ => FirstRunAfterInstall = true)
            .Run();

        var app = new App();
        app.InitializeComponent();
        app.Run();
    }
}
