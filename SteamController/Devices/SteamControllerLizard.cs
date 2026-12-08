namespace SteamController.Devices
{
    internal sealed partial class SteamController
    {
        private const int FirmwareUpdateInterval = 250;

        public bool LizardMouse { get; set; } = true;
        public bool LizardButtons { get; set; } = true;

        private bool? savedLizardMouse;
        private bool? savedLizardButtons;
        private long nextMouseUpdate;
        private long nextButtonUpdate;

        private bool UpdateLizardMouse()
        {
            var now = Environment.TickCount64;
            if (savedLizardMouse == LizardMouse && now < nextMouseUpdate)
                return true;

            savedLizardMouse = LizardMouse;
            nextMouseUpdate = now + FirmwareUpdateInterval;
            return LizardMouse ? SendFeature(0x8e, 0x00) : SendFeature(0x87, 0x03, 0x08, 0x07);
        }

        private bool UpdateLizardButtons()
        {
            var now = Environment.TickCount64;
            if (savedLizardButtons == LizardButtons && now < nextButtonUpdate)
                return true;

            savedLizardButtons = LizardButtons;
            nextButtonUpdate = now + FirmwareUpdateInterval;
            return LizardButtons ? SendFeature(0x85, 0x00) : SendFeature(0x81, 0x00);
        }

        private bool SendFeature(params byte[] command)
        {
            // HIDAPI requires a leading zero report ID for unnumbered feature reports.
            var report = new byte[InputReportSize + 1];
            command.CopyTo(report, 1);
            if (HidApi.SendFeature(device, report, (nuint)report.Length) >= 0)
            {
                Array.Clear(report);
                if (HidApi.GetFeature(device, report, (nuint)report.Length) >= 0)
                    return true;
            }

            Log.TraceLine("Steam Deck HID: Firmware mapping failed: {0}", HidApi.Error(device));
            return false;
        }
    }
}
