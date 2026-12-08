using SteamController.Devices;
using WindowsInput;

namespace SteamController.Profiles
{
    internal abstract class Profile
    {
        protected const short StickDeadzone = 5000;
        private static readonly TimeSpan OptionsHold = TimeSpan.FromSeconds(1);
        private const string ProfileSwitch = "DesktopHandheldToggle";

        public abstract string FullName { get; }
        public abstract Icon Icon { get; }
        public abstract void Run(Context context);

        protected static bool SwitchProfileOnOptionsHold(Context c)
        {
            var options = c.Steam.BtnOptions;
            if (!options.HoldOnce(OptionsHold, ProfileSwitch) && !options.Pressed(OptionsHold))
                return false;

            c.SelectHandheld(!c.HandheldRequested);
            return true;
        }

        protected static void ToggleKeyboard(Context c)
        {
            c.Keyboard.KeyPress(new[] { VirtualKeyCode.LCONTROL, VirtualKeyCode.LWIN }, VirtualKeyCode.VK_O);
        }

        protected static void EmulateScrollOnLPad(Context c)
        {
            if (c.Steam.BtnLPadTouch.Value)
            {
                c.Mouse.HorizontalScroll(c.Steam.LPadX.GetDeltaValue(4, DeltaValueMode.Delta, 10));
                c.Mouse.VerticalScroll(c.Steam.LPadY.GetDeltaValue(4, DeltaValueMode.Delta, 10));
            }
        }

        protected static void EmulateMouseOnRPad(Context c, bool useButtonTriggers)
        {
            c.Mouse[MouseController.Button.Right] = c.Steam.BtnLPadPress || (useButtonTriggers && c.Steam.BtnL2);
            c.Mouse[MouseController.Button.Left] = c.Steam.BtnRPadPress || (useButtonTriggers && c.Steam.BtnR2);
            if (c.Steam.BtnRPadTouch.Value)
            {
                c.Mouse.MoveBy(
                    c.Steam.RPadX.GetDeltaValue(150, DeltaValueMode.Delta, 10),
                    -c.Steam.RPadY.GetDeltaValue(150, DeltaValueMode.Delta, 10));
            }
        }
    }
}
