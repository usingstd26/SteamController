using System.Runtime.InteropServices;
using SteamController.Managers;

[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

namespace SteamController
{
    internal static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            if (args is ["--register-startup"])
                return StartupTask.Configure(enable: true);
            if (args is ["--unregister-startup"])
                return StartupTask.Configure(enable: false);

            ApplicationConfiguration.Initialize();
            using var instance = new Mutex(initiallyOwned: true, @"Local\SteamDeckToolsMinimal.Controller", out bool isFirstInstance);
            if (!isFirstInstance)
                return 0;

            using var controller = new Controller();
            Application.Run(controller);
            return 0;
        }
    }
}
