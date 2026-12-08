namespace SteamController.Devices
{
    internal sealed partial class SteamController
    {
        public readonly SteamButton BtnA = new(0x08, 0x80);
        public readonly SteamButton BtnB = new(0x08, 0x20);
        public readonly SteamButton BtnX = new(0x08, 0x40);
        public readonly SteamButton BtnY = new(0x08, 0x10);
        public readonly SteamButton BtnL1 = new(0x08, 0x08);
        public readonly SteamButton BtnR1 = new(0x08, 0x04);
        public readonly SteamButton BtnL2 = new(0x08, 0x02);
        public readonly SteamButton BtnR2 = new(0x08, 0x01);
        public readonly SteamButton BtnL5 = new(0x09, 0x80);
        public readonly SteamButton BtnOptions = new(0x09, 0x40);
        public readonly SteamButton BtnSteam = new(0x09, 0x20);
        public readonly SteamButton BtnMenu = new(0x09, 0x10);
        public readonly SteamButton BtnDpadDown = new(0x09, 0x08);
        public readonly SteamButton BtnDpadLeft = new(0x09, 0x04);
        public readonly SteamButton BtnDpadRight = new(0x09, 0x02);
        public readonly SteamButton BtnDpadUp = new(0x09, 0x01);
        public readonly SteamButton BtnLeftStickPress = new(0x0a, 0x40);
        public readonly SteamButton BtnRPadTouch = new(0x0a, 0x10);
        public readonly SteamButton BtnLPadTouch = new(0x0a, 0x08);
        public readonly SteamButton BtnRPadPress = new(0x0a, 0x04);
        public readonly SteamButton BtnLPadPress = new(0x0a, 0x02);
        public readonly SteamButton BtnR5 = new(0x0a, 0x01);
        public readonly SteamButton BtnRightStickPress = new(0x0b, 0x04);
        public readonly SteamButton BtnR4 = new(0x0d, 0x04);
        public readonly SteamButton BtnL4 = new(0x0d, 0x02);
        public readonly SteamButton BtnQuickAccess = new(0x0e, 0x04);

        public readonly SteamAxis LPadX = new(0x10);
        public readonly SteamAxis LPadY = new(0x12);
        public readonly SteamAxis RPadX = new(0x14);
        public readonly SteamAxis RPadY = new(0x16);
        public readonly SteamAxis LeftTrigger = new(0x2c);
        public readonly SteamAxis RightTrigger = new(0x2e);
        public readonly SteamAxis LeftThumbX = new(0x30);
        public readonly SteamAxis LeftThumbY = new(0x32);
        public readonly SteamAxis RightThumbX = new(0x34);
        public readonly SteamAxis RightThumbY = new(0x36);

        private SteamButton[] gamepadButtons = [];

        public bool TrackpadActive => BtnLPadTouch.Value || BtnRPadTouch.Value || BtnLPadPress.Value || BtnRPadPress.Value;

        public bool GamepadInputStarted(short deadzone) =>
            gamepadButtons.Any(static button => button.JustPressed()) ||
            LeftThumbX.BecameActive(deadzone) || RightThumbX.BecameActive(deadzone) ||
            LeftTrigger.BecameActive(1024) || RightTrigger.BecameActive(1024);

        private SteamAction[] InitializeActions()
        {
            LPadX.Touch = LPadY.Touch = BtnLPadTouch;
            RPadX.Touch = RPadY.Touch = BtnRPadTouch;
            LeftThumbX.OtherAxis = LeftThumbY;
            LeftThumbY.OtherAxis = LeftThumbX;
            RightThumbX.OtherAxis = RightThumbY;
            RightThumbY.OtherAxis = RightThumbX;

            SteamAxis[] axes = [LPadX, LPadY, RPadX, RPadY, LeftTrigger, RightTrigger, LeftThumbX, LeftThumbY, RightThumbX, RightThumbY];
            foreach (var axis in axes)
                axis.Controller = this;

            gamepadButtons = [
                BtnA, BtnB, BtnX, BtnY, BtnL1, BtnR1, BtnL2, BtnR2, BtnL5, BtnOptions, BtnSteam, BtnMenu,
                BtnDpadDown, BtnDpadLeft, BtnDpadRight, BtnDpadUp, BtnLeftStickPress,
                BtnR5, BtnRightStickPress, BtnR4, BtnL4, BtnQuickAccess
            ];
            return [.. gamepadButtons, BtnLPadTouch, BtnRPadTouch, BtnLPadPress, BtnRPadPress, .. axes];
        }
    }
}
