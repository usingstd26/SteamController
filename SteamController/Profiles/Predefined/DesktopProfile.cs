using SteamController.Devices;
using SteamController.Managers;

namespace SteamController.Profiles.Predefined
{
    internal sealed class DesktopProfile : Profile
    {
        private const string GuideShortcut = "DesktopGuideShortcut";
        private static readonly TimeSpan GuideHold = TimeSpan.FromMilliseconds(200);
        private static readonly TimeSpan CloseHold = TimeSpan.FromSeconds(1);

        public override string FullName => "Desktop";
        public override Icon Icon => Resources.Desktop;

        public override void Run(Context c)
        {
            if (SwitchProfileOnOptionsHold(c) || !SASManager.Valid)
                return;

            var steam = c.Steam;
            var keyboard = c.Keyboard;
            EmulateScrollOnLPad(c);
            EmulateMouseOnRPad(c, useButtonTriggers: true);
            c.Mouse.MoveBy(
                steam.RightThumbX.GetDeltaValue(1200, DeltaValueMode.AbsoluteTime, StickDeadzone),
                -steam.RightThumbY.GetDeltaValue(1200, DeltaValueMode.AbsoluteTime, StickDeadzone));

            if (steam.BtnSteam.Hold(GuideHold, GuideShortcut))
            {
                if (steam.BtnQuickAccess.HoldOnce(GuideHold, GuideShortcut))
                    keyboard.KeyPress([Keys.LControlKey, Keys.LShiftKey], Keys.Escape);
                if (steam.BtnOptions.Pressed())
                    keyboard.KeyPress(Keys.LWin, Keys.Tab);
                if (steam.BtnMenu.Pressed())
                    keyboard.KeyPress(Keys.F11);
                if (steam.BtnA.Pressed() || steam.BtnDpadRight.Pressed())
                    keyboard.KeyPress(Keys.Enter);
                if (steam.BtnB.HoldOnce(CloseHold, GuideShortcut))
                    keyboard.KeyPress(Keys.LMenu, Keys.F4);
                if (steam.BtnX.Pressed())
                    ToggleKeyboard(c);
                if (steam.BtnR1.Pressed())
                    keyboard.KeyPress(Keys.LWin, Keys.Snapshot);
                if (steam.BtnDpadDown.Pressed())
                    keyboard.KeyPress(Keys.Tab);
                if (steam.BtnDpadLeft.Pressed())
                    keyboard.KeyPress(Keys.Escape);
                if (steam.BtnDpadUp.Pressed())
                    keyboard.KeyPress([Keys.LControlKey, Keys.LMenu], Keys.U);
                if (steam.BtnRightStickPress.Pressed())
                    keyboard.KeyPress(Keys.LWin, Keys.D);
                return;
            }

            c.Mouse.HorizontalScroll(steam.LeftThumbX.GetDeltaValue(20, DeltaValueMode.AbsoluteTime, StickDeadzone));
            c.Mouse.VerticalScroll(steam.LeftThumbY.GetDeltaValue(20, DeltaValueMode.AbsoluteTime, StickDeadzone));
            keyboard[Keys.Left] = steam.BtnDpadLeft;
            keyboard[Keys.Right] = steam.BtnDpadRight;
            keyboard[Keys.Up] = steam.BtnDpadUp;
            keyboard[Keys.Down] = steam.BtnDpadDown;
            keyboard[Keys.Enter] = steam.BtnA;
            keyboard[Keys.Back] = steam.BtnB;
        }
    }
}
