using SteamController.Devices;
using SteamController.Managers;
using SteamController.Profiles;
using SteamController.Profiles.Predefined;

namespace SteamController
{
    internal sealed class Context : IDisposable
    {
        private readonly DesktopProfile desktop = new();
        private readonly HandheldProfile handheld = new();
        private readonly ProfileSwitcher profileSwitcher = new();
        private readonly HandheldPointer pointer = new();
        private readonly ManualResetEvent stop = new(false);
        private Thread? thread;
        private volatile bool enabled = true;
        private volatile bool handheldRequested;

        public Devices.SteamController Steam { get; } = new();
        public Xbox360Controller X360 { get; } = new();
        public KeyboardController Keyboard { get; } = new();
        public MouseController Mouse { get; } = new();

        public bool Enabled { get => enabled; set => enabled = value; }
        public bool HandheldRequested => handheldRequested;
        public Profile? CurrentProfile => !Enabled ? null :
            HandheldRequested && X360.Valid ? handheld : desktop;

        public void SelectHandheld(bool active)
        {
            handheldRequested = active;
        }

        public void Tick()
        {
            SASManager.Tick();
            profileSwitcher.Tick(this);
        }

        public void Start(int delayMs = 0)
        {
            if (thread is not null)
                return;

            stop.Reset();
            thread = new Thread(() => Run(delayMs));
            thread.Start();
        }

        public void Stop()
        {
            stop.Set();
            thread?.Join();
            thread = null;
        }

        private void Run(int delayMs)
        {
            try
            {
                if (stop.WaitOne(delayMs))
                    return;

                while (!stop.WaitOne(0))
                {
                    Update();
                    if (!Steam.Updated || !Enabled)
                        stop.WaitOne(100);
                }
            }
            finally
            {
                pointer.Restore();
                Keyboard.BeforeUpdate();
                Mouse.BeforeUpdate();
                Keyboard.Update();
                Mouse.Update();
                X360.Close();
                Steam.RestoreFirmwareMapping();
            }
        }

        private void Update()
        {
            if (Enabled && HandheldRequested)
                X360.Tick();

            Steam.BeforeUpdate();
            X360.BeforeUpdate();
            Keyboard.BeforeUpdate();
            Mouse.BeforeUpdate();

            try
            {
                MapInputs();
            }
            finally
            {
                Steam.Update();
                X360.Update();
                Keyboard.Update();
                Mouse.Update();
            }
        }

        private void MapInputs()
        {
            var profile = CurrentProfile;
            X360.Connected = profile is HandheldProfile;
            var canMap = X360.Connected || (profile is not null && SASManager.Valid);
            Steam.LizardButtons = Steam.LizardMouse = !canMap;
            if (Steam.Updated)
                profile?.Run(this);

            pointer.Update(
                profile is HandheldProfile && HandheldRequested && Steam.Attached && SASManager.Valid,
                Steam.Updated && Steam.TrackpadActive,
                Steam.Updated && Steam.GamepadInputStarted(Profile.StickDeadzone));
        }

        public void Dispose()
        {
            Stop();
            Steam.Dispose();
            stop.Dispose();
        }
    }
}
