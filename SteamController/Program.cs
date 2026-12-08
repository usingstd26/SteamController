using System.Runtime.InteropServices;
using SteamController.Managers;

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

            if (!NativeLibrary.TryLoad(Path.Combine(AppContext.BaseDirectory, "hidapi.dll"), out var hidapi))
            {
                MessageBox.Show("Could not load hidapi.dll. Keep it next to SteamController.exe and make sure the x64 Microsoft Visual C++ Redistributable is installed.",
                    Controller.Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }

            NativeLibrary.Free(hidapi);
            using var controller = new Controller();
            Application.Run(controller);
            return 0;
        }
    }
}
