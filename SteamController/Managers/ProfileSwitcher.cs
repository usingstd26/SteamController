using System.Runtime.InteropServices;

namespace SteamController.Managers
{
    internal sealed class ProfileSwitcher
    {
        private const string GamingExperienceApi = "api-ms-win-gaming-experience-l1-1-0.dll";
        private readonly bool xboxModeApiAvailable = CheckXboxModeApi();
        private bool? wasXboxModeActive;

        public void Tick(Context context)
        {
            if (xboxModeApiAvailable)
                UpdateProfile(context, IsGamingFullScreenExperienceActive());
        }

        internal void UpdateProfile(Context context, bool xboxModeActive)
        {
            if (wasXboxModeActive == xboxModeActive)
                return;

            context.SelectHandheld(xboxModeActive);
            wasXboxModeActive = xboxModeActive;
        }

        private static bool CheckXboxModeApi()
        {
            if (NativeLibrary.TryLoad(GamingExperienceApi, typeof(ProfileSwitcher).Assembly, DllImportSearchPath.System32, out var library))
            {
                var available = NativeLibrary.TryGetExport(library, nameof(IsGamingFullScreenExperienceActive), out _);
                NativeLibrary.Free(library);
                if (available)
                    return true;
            }

            Log.TraceLine("Xbox mode detection is unavailable on this Windows installation.");
            return false;
        }

        [DllImport(GamingExperienceApi, ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsGamingFullScreenExperienceActive();
    }
}
