namespace SteamController.Devices
{
    internal sealed class KeyboardController
    {
        private Dictionary<Keys, long> keys = new();
        private Dictionary<Keys, long> lastKeys = new();

        public bool this[Keys key]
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
                    WindowsInput.Key(key, release: true);

            var now = Environment.TickCount64;
            foreach (var (key, repeatAt) in keys)
            {
                if (!lastKeys.ContainsKey(key))
                    WindowsInput.Key(key, release: false);
                if (repeatAt > now)
                    continue;

                KeyPress(key);
                keys[key] = now + 45;
            }
        }

        public void KeyPress(Keys key) => WindowsInput.Stroke([], key);

        public void KeyPress(Keys modifier, Keys key) => WindowsInput.Stroke([modifier], key);

        public void KeyPress(ReadOnlySpan<Keys> modifiers, Keys key) => WindowsInput.Stroke(modifiers, key);
    }
}
