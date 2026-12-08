using SteamController.Managers;
using WindowsInput;

namespace SteamController.Devices
{
    internal sealed class KeyboardController
    {
        private readonly InputSimulator simulator = new();
        private Dictionary<VirtualKeyCode, long> keys = new();
        private Dictionary<VirtualKeyCode, long> lastKeys = new();

        public bool this[VirtualKeyCode key]
        {
            set
            {
                if (value)
                    keys.TryAdd(key, lastKeys.GetValueOrDefault(key, Environment.TickCount64 + 400));
            }
        }

        internal void BeforeUpdate()
        {
            (keys, lastKeys) = (lastKeys, keys);
            keys.Clear();
        }

        internal void Update()
        {
            foreach (var key in lastKeys.Keys)
                if (!keys.ContainsKey(key))
                    SASManager.SendInput(() => simulator.Keyboard.KeyUp(key));

            var now = Environment.TickCount64;
            foreach (var (key, repeatAt) in keys)
            {
                if (!lastKeys.ContainsKey(key))
                    SASManager.SendInput(() => simulator.Keyboard.KeyDown(key));
                if (repeatAt > now)
                    continue;

                SASManager.SendInput(() => simulator.Keyboard.KeyPress(key));
                keys[key] = now + 45;
            }
        }

        public void KeyPress(VirtualKeyCode key) =>
            SASManager.SendInput(() => simulator.Keyboard.KeyPress(key));

        public void KeyPress(VirtualKeyCode modifier, VirtualKeyCode key) =>
            SASManager.SendInput(() => simulator.Keyboard.ModifiedKeyStroke(modifier, key));

        public void KeyPress(VirtualKeyCode[] modifiers, VirtualKeyCode key) =>
            SASManager.SendInput(() => simulator.Keyboard.ModifiedKeyStroke(modifiers, key));
    }
}
