using System.ComponentModel;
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
        private const int FirmwareUpdateInterval = 250;

        private HidApi? device;
        private readonly byte[] inputReport = new byte[InputReportSize];
        private readonly SteamAction[] actions;
        private long nextOpenAttempt;
        private long lastReportTime = Stopwatch.GetTimestamp();
        private int missedReports;
        private volatile bool updated;
        private bool? savedFirmwareMapping;
        private long nextButtonUpdate, nextMouseUpdate;

        public SteamController()
        {
            actions = InitializeActions();
        }

        public bool Updated => updated;
        public bool Attached => device is not null;
        public double DeltaTime { get; private set; }
        public bool FirmwareMappingEnabled { get; set; } = true;

        internal void BeforeUpdate()
        {
            FirmwareMappingEnabled = true;

            try
            {
                if (device is null)
                {
                    var now = Environment.TickCount64;
                    if (now < nextOpenAttempt)
                        return;
                    nextOpenAttempt = now + 1000;
                    device = HidApi.Open(VendorId, ProductId, InputReportSize);
                }
                if (device is null)
                    return;

                var size = device.Read(inputReport, ReadTimeout);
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
            catch (Win32Exception e)
            {
                Log.TraceException("Steam Deck HID", "Read", e);
                Close();
            }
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
            savedFirmwareMapping = null;
            device?.Dispose();
            device = null;
        }

        internal void Update()
        {
            if (device is null)
                return;

            try
            {
                var enabled = FirmwareMappingEnabled;
                var changed = savedFirmwareMapping != enabled;
                RefreshFirmwareMapping(device, changed, ref nextButtonUpdate,
                    enabled ? [0x85, 0x00] : [0x81, 0x00]);
                RefreshFirmwareMapping(device, changed, ref nextMouseUpdate,
                    enabled ? [0x8e, 0x00] : [0x87, 0x03, 0x08, 0x07]);
                savedFirmwareMapping = enabled;
            }
            catch (Win32Exception e)
            {
                Log.TraceException("Steam Deck HID", "Set firmware mapping", e);
                Close();
            }
        }

        private static void RefreshFirmwareMapping(HidApi device, bool changed, ref long nextUpdate, ReadOnlySpan<byte> command)
        {
            var now = Environment.TickCount64;
            if (!changed && now < nextUpdate)
                return;

            device.SendFeature(command);
            nextUpdate = now + FirmwareUpdateInterval;
        }

        internal void RestoreFirmwareMapping()
        {
            FirmwareMappingEnabled = true;
            Update();
            Close();
        }

        public void Dispose() => Close();
    }
}
