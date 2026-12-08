using System.Diagnostics;

namespace SteamController.Devices
{
    internal sealed partial class SteamController : IDisposable
    {
        private const ushort VendorId = 0x28de;
        private const ushort ProductId = 0x1205;
        private const int ReadTimeout = 50;
        private const int InputReportSize = 64;
        private const int MappedReportSize = 0x38;

        private nint device;
        private readonly byte[] inputReport = new byte[InputReportSize];
        private readonly SteamAction[] actions;
        private long nextOpenAttempt;
        private long lastReportTime = Stopwatch.GetTimestamp();
        private int missedReports;
        private volatile bool updated;

        public SteamController()
        {
            actions = InitializeActions();
        }

        public bool Updated => updated;
        public double DeltaTime { get; private set; }

        internal void BeforeUpdate()
        {
            LizardButtons = LizardMouse = true;

            if (device == 0)
            {
                var now = Environment.TickCount64;
                if (now < nextOpenAttempt)
                    return;
                nextOpenAttempt = now + 1000;
                device = HidApi.Open(VendorId, ProductId);
                if (device == 0)
                    return;
            }

            var size = HidApi.Read(device, inputReport, InputReportSize, ReadTimeout);
            if (size < 0)
            {
                Log.TraceLine("Steam Deck HID: Read failed: {0}", HidApi.Error(device));
                Close();
                return;
            }

            if (size < MappedReportSize)
            {
                if (size > 0)
                    Log.TraceLine("Steam Deck HID: Short input report ({0} bytes).", size);

                ResetInput();
                if (++missedReports >= 10)
                    Close();
                return;
            }

            ReadReport(inputReport);
            missedReports = 0;
        }

        private void ReadReport(byte[] report)
        {
            var now = Stopwatch.GetTimestamp();
            DeltaTime = Math.Min(Stopwatch.GetElapsedTime(lastReportTime, now).TotalSeconds, 0.1);
            lastReportTime = now;
            foreach (var action in actions)
                action.Read(report);
            updated = true;
        }

        private void ResetInput()
        {
            updated = false;
            foreach (var action in actions)
                action.Reset();
        }

        private void Close()
        {
            ResetInput();
            missedReports = 0;
            savedLizardButtons = savedLizardMouse = null;
            if (device != 0)
            {
                HidApi.Close(device);
                device = 0;
            }
        }

        internal void Update()
        {
            if (device != 0 && (!UpdateLizardButtons() || !UpdateLizardMouse()))
                Close();
        }

        internal void RestoreFirmwareMapping()
        {
            LizardButtons = LizardMouse = true;
            Update();
            Close();
        }

        public void Dispose() => Close();
    }
}
