using System.Runtime.InteropServices;

namespace SteamController.Devices
{
    internal sealed class HandheldPointer
    {
        private const uint ReloadSystemCursors = 0x57;
        private const int CursorSize = 32;
        private static readonly uint[] SystemCursorIds =
            [32512, 32513, 32514, 32515, 32516, 32642, 32643, 32644, 32645, 32646, 32648, 32649, 32650];
        private bool hidden;
        private long nextRestoreAttempt;

        public void Update(bool handheld, bool trackpad, bool gamepadPress)
        {
            switch (GetAction(handheld, trackpad, gamepadPress))
            {
                case true: Restore(); break;
                case false: Hide(); break;
            }
        }

        internal static bool? GetAction(bool handheld, bool trackpad, bool gamepadPress) =>
            !handheld || trackpad ? true : gamepadPress ? false : null;

        private void Hide()
        {
            if (hidden)
                return;

            // ShowCursor is thread-local; Xbox mode is a different process. Replace only
            // Windows' standard cursor shapes, without persisting a change to the theme.
            var andMask = new byte[CursorSize * CursorSize / 8];
            Array.Fill(andMask, byte.MaxValue);
            var xorMask = new byte[andMask.Length];
            foreach (var id in SystemCursorIds)
            {
                var cursor = CreateCursor(0, 0, 0, CursorSize, CursorSize, andMask, xorMask);
                if (cursor == 0 || !SetSystemCursor(cursor, id))
                {
                    var error = Marshal.GetLastPInvokeError();
                    if (cursor != 0)
                        DestroyCursor(cursor);
                    Log.TraceLine("Handheld pointer: could not hide system cursor {0} (error {1}).", id, error);
                    Restore();
                    return;
                }
                hidden = true;
            }
        }

        public void Restore()
        {
            if (!hidden)
                return;

            var now = Environment.TickCount64;
            if (now < nextRestoreAttempt)
                return;
            if (SystemParametersInfoW(ReloadSystemCursors, 0, 0, 0))
            {
                hidden = false;
                return;
            }

            nextRestoreAttempt = now + 1000;
            Log.TraceLine("Handheld pointer: could not restore the Windows cursor scheme (error {0}).", Marshal.GetLastPInvokeError());
        }

        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        private static extern nint CreateCursor(nint module, int xHotSpot, int yHotSpot, int width, int height, byte[] andMask, byte[] xorMask);

        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetSystemCursor(nint cursor, uint id);

        [DllImport("user32.dll", ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyCursor(nint cursor);

        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SystemParametersInfoW(uint action, uint param, nint data, uint flags);
    }
}
