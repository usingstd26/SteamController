using System.ComponentModel;
using Microsoft.Win32;
using SteamController.Managers;

namespace SteamController
{
    internal sealed class Controller : ApplicationContext
    {
        public const string Title = "Steam Deck Controller";

        private readonly Container components = new();
        private readonly Context context = new();
        private readonly NotifyIcon notifyIcon;
        private readonly System.Windows.Forms.Timer stateTimer;

        public Controller()
        {
            var menu = new ContextMenuStrip(components);
            var enabled = new ToolStripMenuItem("&Enabled") { Checked = true };
            var desktop = new ToolStripMenuItem("&Desktop");
            var handheld = new ToolStripMenuItem("&Handheld");
            enabled.Click += (_, _) => context.Enabled = !context.Enabled;
            desktop.Click += (_, _) => context.SelectHandheld(false);
            handheld.Click += (_, _) => context.SelectHandheld(true);
            menu.Opening += (_, _) =>
            {
                enabled.Checked = context.Enabled;
                desktop.Checked = !context.HandheldRequested;
                handheld.Checked = context.HandheldRequested;
            };
            menu.Items.AddRange(new ToolStripItem[] { enabled, new ToolStripSeparator(), desktop, handheld, new ToolStripSeparator() });
            menu.Items.Add("E&xit", null, (_, _) => ExitThread());

            notifyIcon = new NotifyIcon(components) { ContextMenuStrip = menu };
            stateTimer = new System.Windows.Forms.Timer(components) { Interval = 250 };
            stateTimer.Tick += (_, _) => RefreshState();

            RefreshState();
            notifyIcon.Visible = true;
            context.Start();
            stateTimer.Start();
            SystemEvents.PowerModeChanged += PowerModeChanged;
        }

        private void RefreshState()
        {
            context.Tick();
            var profile = context.CurrentProfile;
            var status = !context.Enabled ? "Disabled" :
                !context.Steam.Updated ? "Waiting for Steam Deck controller" :
                context.HandheldRequested && !context.X360.Valid ? "Handheld needs ViGEmBus; using Desktop" :
                !SASManager.Valid ? "Windows is blocking keyboard and mouse input" :
                profile?.FullName;

            notifyIcon.Icon = profile?.Icon ?? Resources.Disabled;
            notifyIcon.Text = $"{Title}: {status}";
        }

        private void PowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.Suspend)
                context.Stop();
            else if (e.Mode == PowerModes.Resume)
                context.Start(1000);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                SystemEvents.PowerModeChanged -= PowerModeChanged;
                stateTimer.Stop();
                notifyIcon.Visible = false;
                context.Dispose();
                components.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
