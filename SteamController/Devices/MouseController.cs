using SteamController.Managers;
using WindowsInput;

namespace SteamController.Devices
{
    internal sealed class MouseController
    {
        [Flags]
        internal enum Button
        {
            Left = 1,
            Right = 2
        }

        private readonly InputSimulator simulator = new();
        private Button buttons, lastButtons;
        private double moveX, moveY, scrollX, scrollY;
        private bool moving, scrollingX, scrollingY;

        public bool this[Button button]
        {
            set
            {
                if (value)
                    buttons |= button;
            }
        }

        internal void BeforeUpdate()
        {
            lastButtons = buttons;
            buttons = 0;
            moving = scrollingX = scrollingY = false;
        }

        internal void Update()
        {
            var changed = buttons ^ lastButtons;
            if ((changed & Button.Left) != 0)
            {
                if ((buttons & Button.Left) != 0)
                    SASManager.SendInput(() => simulator.Mouse.LeftButtonDown());
                else
                    SASManager.SendInput(() => simulator.Mouse.LeftButtonUp());
            }
            if ((changed & Button.Right) != 0)
            {
                if ((buttons & Button.Right) != 0)
                    SASManager.SendInput(() => simulator.Mouse.RightButtonDown());
                else
                    SASManager.SendInput(() => simulator.Mouse.RightButtonUp());
            }

            int x = TakeWholeSteps(ref moveX, moving);
            int y = TakeWholeSteps(ref moveY, moving);
            if (x != 0 || y != 0)
                SASManager.SendInput(() => simulator.Mouse.MoveMouseBy(x, y));
            int horizontal = TakeWholeSteps(ref scrollX, scrollingX);
            int vertical = TakeWholeSteps(ref scrollY, scrollingY);
            if (horizontal != 0)
                SASManager.SendInput(() => simulator.Mouse.HorizontalScroll(horizontal));
            if (vertical != 0)
                SASManager.SendInput(() => simulator.Mouse.VerticalScroll(vertical));
        }

        private static int TakeWholeSteps(ref double value, bool active)
        {
            if (!active)
            {
                value = 0;
                return 0;
            }

            var steps = (int)value;
            value -= steps;
            return steps;
        }

        public void MoveBy(double x, double y)
        {
            moveX += x;
            moveY += y;
            moving = true;
        }

        public void VerticalScroll(double amount)
        {
            scrollY += amount;
            scrollingY = true;
        }

        public void HorizontalScroll(double amount)
        {
            scrollX += amount;
            scrollingX = true;
        }
    }
}
