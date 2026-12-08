using SteamController.Devices;
using SteamController.Managers;
using WindowsInput;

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
                    keyboard.KeyPress(new[] { VirtualKeyCode.LCONTROL, VirtualKeyCode.SHIFT }, VirtualKeyCode.ESCAPE);
                if (steam.BtnOptions.Pressed())
                    keyboard.KeyPress(VirtualKeyCode.LWIN, VirtualKeyCode.TAB);
                if (steam.BtnMenu.Pressed())
                    keyboard.KeyPress(VirtualKeyCode.F11);
                if (steam.BtnA.Pressed() || steam.BtnDpadRight.Pressed())
                    keyboard.KeyPress(VirtualKeyCode.RETURN);
                if (steam.BtnB.HoldOnce(CloseHold, GuideShortcut))
                    keyboard.KeyPress(VirtualKeyCode.LMENU, VirtualKeyCode.F4);
                if (steam.BtnX.Pressed())
                    ToggleKeyboard(c);
                if (steam.BtnR1.Pressed())
                    keyboard.KeyPress(VirtualKeyCode.LWIN, VirtualKeyCode.SNAPSHOT);
                if (steam.BtnDpadDown.Pressed())
                    keyboard.KeyPress(VirtualKeyCode.TAB);
                if (steam.BtnDpadLeft.Pressed())
                    keyboard.KeyPress(VirtualKeyCode.ESCAPE);
                if (steam.BtnDpadUp.Pressed())
                    keyboard.KeyPress(new[] { VirtualKeyCode.LCONTROL, VirtualKeyCode.LMENU }, VirtualKeyCode.VK_U);
                if (steam.BtnRightStickPress.Pressed())
                    keyboard.KeyPress(VirtualKeyCode.LWIN, VirtualKeyCode.VK_D);
                return;
            }

            c.Mouse.HorizontalScroll(steam.LeftThumbX.GetDeltaValue(20, DeltaValueMode.AbsoluteTime, StickDeadzone));
            c.Mouse.VerticalScroll(steam.LeftThumbY.GetDeltaValue(20, DeltaValueMode.AbsoluteTime, StickDeadzone));
            keyboard[VirtualKeyCode.LEFT] = steam.BtnDpadLeft;
            keyboard[VirtualKeyCode.RIGHT] = steam.BtnDpadRight;
            keyboard[VirtualKeyCode.UP] = steam.BtnDpadUp;
            keyboard[VirtualKeyCode.DOWN] = steam.BtnDpadDown;
            keyboard[VirtualKeyCode.RETURN] = steam.BtnA;
            keyboard[VirtualKeyCode.BACK] = steam.BtnB;
        }
    }
}
