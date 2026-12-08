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

        private void UpdateLizardMouse(HidApi hid)
        {
            var now = Environment.TickCount64;
            if (savedLizardMouse == LizardMouse && now < nextMouseUpdate)
                return;

            hid.SendFeature(LizardMouse ? [0x8e, 0x00] : [0x87, 0x03, 0x08, 0x07]);
            savedLizardMouse = LizardMouse;
            nextMouseUpdate = now + FirmwareUpdateInterval;
        }

        private void UpdateLizardButtons(HidApi hid)
        {
            var now = Environment.TickCount64;
            if (savedLizardButtons == LizardButtons && now < nextButtonUpdate)
                return;

            hid.SendFeature(LizardButtons ? [0x85, 0x00] : [0x81, 0x00]);
            savedLizardButtons = LizardButtons;
            nextButtonUpdate = now + FirmwareUpdateInterval;
        }
    }
}
