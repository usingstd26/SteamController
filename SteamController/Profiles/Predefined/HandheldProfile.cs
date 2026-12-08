using Nefarius.ViGEm.Client.Targets.Xbox360;
using SteamController.Devices;
using SteamController.Managers;
using WindowsInput;

namespace SteamController.Profiles.Predefined
{
    internal sealed class HandheldProfile : Profile
    {
        private static readonly TimeSpan TouchpadHold = TimeSpan.FromSeconds(2);
        private const string TouchpadToggle = "TouchpadToggle";
        private const string RearShortcut = "HandheldRearShortcut";
        private volatile bool touchpadsEnabled = true;

        public override string FullName => touchpadsEnabled ? "Handheld" : "Handheld without touchpads";
        public override Icon Icon => Resources.Handheld;

        public override void Run(Context c)
        {
            if (SwitchProfileOnOptionsHold(c))
                return;

            var steam = c.Steam;
            var xbox = c.X360;
            xbox.SetButtonWithMinimumPress(Xbox360Button.Guide, steam.BtnSteam.Value);
            xbox.SetButtonWithMinimumPress(Xbox360Button.Start, steam.BtnOptions.Pressed());
            xbox[Xbox360Button.Back] = steam.BtnMenu;

            if (steam.BtnLPadPress.Hold(TouchpadHold, null) && steam.BtnRPadPress.HoldOnce(TouchpadHold, TouchpadToggle))
            {
                steam.BtnLPadPress.Hold(TouchpadHold, TouchpadToggle);
                touchpadsEnabled = !touchpadsEnabled;
            }

            if (SASManager.Valid)
            {
                if (touchpadsEnabled)
                {
                    EmulateScrollOnLPad(c);
                    EmulateMouseOnRPad(c, useButtonTriggers: false);
                }

                RunKeyboardShortcuts(c);
            }

            xbox[Xbox360Button.Up] = steam.BtnDpadUp;
            xbox[Xbox360Button.Down] = steam.BtnDpadDown;
            xbox[Xbox360Button.Left] = steam.BtnDpadLeft;
            xbox[Xbox360Button.Right] = steam.BtnDpadRight;
            xbox[Xbox360Button.A] = steam.BtnA;
            xbox[Xbox360Button.B] = steam.BtnB;
            xbox[Xbox360Button.X] = steam.BtnX;
            xbox[Xbox360Button.Y] = steam.BtnY;
            xbox[Xbox360Axis.LeftThumbX] = steam.LeftThumbX.GetValue(StickDeadzone);
            xbox[Xbox360Axis.LeftThumbY] = steam.LeftThumbY.GetValue(StickDeadzone);
            xbox[Xbox360Axis.RightThumbX] = steam.RightThumbX.GetValue(StickDeadzone);
            xbox[Xbox360Axis.RightThumbY] = steam.RightThumbY.GetValue(StickDeadzone);
            xbox[Xbox360Button.LeftThumb] = steam.BtnLeftStickPress;
            xbox[Xbox360Button.RightThumb] = steam.BtnRightStickPress;
            xbox[Xbox360Slider.LeftTrigger] = steam.LeftTrigger;
            xbox[Xbox360Slider.RightTrigger] = steam.RightTrigger;
            xbox[Xbox360Button.LeftShoulder] = steam.BtnL1;
            xbox[Xbox360Button.RightShoulder] = steam.BtnR1;
        }

        private static void RunKeyboardShortcuts(Context c)
        {
            var steam = c.Steam;
            var keyboard = c.Keyboard;

            if (steam.BtnQuickAccess.JustPressed())
                keyboard.KeyPress(VirtualKeyCode.LWIN, VirtualKeyCode.VK_G);
            if (steam.BtnR5.JustPressed())
                keyboard.KeyPress(VirtualKeyCode.LWIN, VirtualKeyCode.F11);

            var openTaskView = steam.BtnL5.JustPressed();
            if (steam.BtnL4.Value || steam.BtnR4.Value)
            {
                if (RearShortcutPressed(steam.BtnDpadUp))
                    ToggleKeyboard(c);
                if (RearShortcutPressed(steam.BtnDpadDown))
                    keyboard.KeyPress(new[] { VirtualKeyCode.LCONTROL, VirtualKeyCode.SHIFT }, VirtualKeyCode.ESCAPE);
                if (RearShortcutPressed(steam.BtnDpadLeft))
                    keyboard.KeyPress(VirtualKeyCode.LWIN, VirtualKeyCode.VK_D);

                openTaskView |= RearShortcutPressed(steam.BtnDpadRight);

                if (RearShortcutPressed(steam.BtnA))
                    keyboard.KeyPress(new[] { VirtualKeyCode.LWIN, VirtualKeyCode.LMENU }, VirtualKeyCode.SNAPSHOT);
                if (RearShortcutPressed(steam.BtnB))
                    keyboard.KeyPress(VirtualKeyCode.LWIN, VirtualKeyCode.VK_N);
                if (RearShortcutPressed(steam.BtnX))
                    keyboard.KeyPress(VirtualKeyCode.LWIN, VirtualKeyCode.VK_P);
                if (RearShortcutPressed(steam.BtnY))
                    keyboard.KeyPress(new[] { VirtualKeyCode.LWIN, VirtualKeyCode.LMENU }, VirtualKeyCode.VK_R);
            }

            if (openTaskView)
                keyboard.KeyPress(VirtualKeyCode.LWIN, VirtualKeyCode.TAB);
        }

        private static bool RearShortcutPressed(SteamButton button) =>
            button.JustPressed() && button.HoldOnce(TimeSpan.Zero, RearShortcut);
    }
}
