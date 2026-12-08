using System.Runtime.InteropServices;

namespace SteamController.Managers
{
    internal static class SASManager
    {
        private static volatile bool valid;
        internal static bool Valid => valid;

        public static void Tick()
        {
            valid = GetCursorPos(out _);
        }

        internal static void SendInput(Action send)
        {
            try
            {
                send();
            }
            catch (InvalidOperationException e)
            {
                if (valid)
                    Log.TraceException("Windows input", "SendInput", e);
                valid = false;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X, Y;
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetCursorPos(out POINT lpPoint);
    }
}
