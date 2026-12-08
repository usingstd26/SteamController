using SteamController.Devices;

namespace SteamController.Profiles
{
    internal abstract class Profile
    {
        internal const short StickDeadzone = 5000;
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
            c.Keyboard.KeyPress([Keys.LControlKey, Keys.LWin], Keys.O);
        }

        protected static void MapTrackpads(Context c, bool useButtonTriggers)
        {
            var steam = c.Steam;
            var mouse = c.Mouse;
            if (steam.BtnLPadTouch.Value)
            {
                mouse.HorizontalScroll(steam.LPadX.GetDeltaValue(4, DeltaValueMode.Delta, 10));
                mouse.VerticalScroll(steam.LPadY.GetDeltaValue(4, DeltaValueMode.Delta, 10));
            }

            mouse[MouseController.Button.Right] = steam.BtnLPadPress || (useButtonTriggers && steam.BtnL2);
            mouse[MouseController.Button.Left] = steam.BtnRPadPress || (useButtonTriggers && steam.BtnR2);
            if (steam.BtnRPadTouch.Value)
                mouse.MoveBy(steam.RPadX.GetDeltaValue(150, DeltaValueMode.Delta, 10),
                    -steam.RPadY.GetDeltaValue(150, DeltaValueMode.Delta, 10));
        }
    }
}
