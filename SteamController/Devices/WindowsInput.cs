using System.Runtime.InteropServices;
using SteamController.Managers;

namespace SteamController.Devices
{
    internal static unsafe class WindowsInput
    {
        internal enum MouseFlags : uint
        {
            Move = 0x0001,
            LeftDown = 0x0002,
            LeftUp = 0x0004,
            RightDown = 0x0008,
            RightUp = 0x0010,
            Wheel = 0x0800,
            HorizontalWheel = 0x1000
        }

        public static void Mouse(MouseFlags flags, int x = 0, int y = 0, int steps = 0)
        {
            var input = new Input
            {
                Data = new InputData { Mouse = new MouseInput { X = x, Y = y, Flags = flags, Data = steps * 120 } }
            };
            Send(new ReadOnlySpan<Input>(in input));
        }

        public static void Key(Keys key, bool release)
        {
            var input = KeyboardInput(key, release);
            Send(new ReadOnlySpan<Input>(in input));
        }

        public static void Stroke(ReadOnlySpan<Keys> modifiers, Keys key)
        {
            Span<Input> inputs = stackalloc Input[modifiers.Length * 2 + 2];
            for (var i = 0; i < modifiers.Length; i++)
            {
                inputs[i] = KeyboardInput(modifiers[i], release: false);
                inputs[^(i + 1)] = KeyboardInput(modifiers[i], release: true);
            }
            inputs[modifiers.Length] = KeyboardInput(key, release: false);
            inputs[modifiers.Length + 1] = KeyboardInput(key, release: true);
            Send(inputs);
        }

        private static Input KeyboardInput(Keys key, bool release) => new()
        {
            Type = 1,
            Data = new InputData
            {
                Keyboard = new KeyInput
                {
                    Key = (ushort)key,
                    Scan = (ushort)MapVirtualKeyW((uint)key, 0),
                    Flags = (release ? 2u : 0) |
                        (key is Keys.Up or Keys.Down or Keys.Left or Keys.Right or Keys.LWin or Keys.Snapshot ? 1u : 0)
                }
            }
        };

        private static void Send(ReadOnlySpan<Input> events)
        {
            fixed (Input* input = events)
            {
                if (SendInput((uint)events.Length, input, sizeof(Input)) != (uint)events.Length)
                    SASManager.InputBlocked(Marshal.GetLastPInvokeError());
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Input
        {
            public uint Type;
            public InputData Data;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct InputData
        {
            [FieldOffset(0)] public MouseInput Mouse;
            [FieldOffset(0)] public KeyInput Keyboard;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MouseInput
        {
            public int X, Y, Data;
            public MouseFlags Flags;
            public uint Time;
            public nuint ExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KeyInput
        {
            public ushort Key, Scan;
            public uint Flags, Time;
            public nuint ExtraInfo;
        }

        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        private static extern uint SendInput(uint count, Input* inputs, int elementSize);

        [DllImport("user32.dll", ExactSpelling = true)]
        private static extern uint MapVirtualKeyW(uint code, uint mapType);
    }
}
