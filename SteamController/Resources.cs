namespace SteamController
{
    internal static class Resources
    {
        public static readonly Icon Desktop = LoadIcon("monitor.ico");
        public static readonly Icon Handheld = LoadIcon("microsoft-xbox-controller.ico");
        public static readonly Icon Disabled = LoadIcon("monitor-off.ico");

        private static Icon LoadIcon(string name)
        {
            var path = $"SteamController.Resources.{name}";
            using var stream = typeof(Resources).Assembly.GetManifestResourceStream(path)
                ?? throw new InvalidOperationException($"Missing embedded icon: {path}");
            using var icon = new Icon(stream);
            return (Icon)icon.Clone();
        }
    }
}