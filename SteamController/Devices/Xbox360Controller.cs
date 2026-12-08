using System.ComponentModel;

namespace SteamController.Devices
{
    internal sealed class Xbox360Controller
    {
        private const int MinimumButtonPressMs = 100;
        private volatile ViGEmBus? device;
        private bool isConnected;
        private long nextConnectAttempt;
        private bool busNotFound;
        private Dictionary<Xbox360Button, long> lastPressed = new();
        private Dictionary<Xbox360Button, long> pressed = new();

        public bool Valid => device is not null;
        public bool Connected { get; set; }
        internal Xbox360Report Report;

        internal void Tick()
        {
            var now = Environment.TickCount64;
            if (device is not null || now < nextConnectAttempt)
                return;
            nextConnectAttempt = now + 1000;

            try
            {
                device = ViGEmBus.Open();
                if (device is null && !busNotFound)
                    Log.TraceLine("Handheld: ViGEmBus is not installed.");
                busNotFound = device is null;
            }
            catch (Exception e) when (IsDeviceError(e))
            {
                Log.TraceException("Handheld", "Create Xbox controller", e);
                Close();
            }
        }

        internal void Close()
        {
            var target = device;
            device = null;
            target?.Dispose();
            isConnected = false;
            nextConnectAttempt = Environment.TickCount64 + 1000;
            pressed.Clear();
            lastPressed.Clear();
        }

        internal void BeforeUpdate()
        {
            Report = default;
            (pressed, lastPressed) = (lastPressed, pressed);
            pressed.Clear();
            Connected = false;
        }

        internal void Update()
        {
            var target = device;
            if (target is null)
                return;

            try
            {
                if (Connected != isConnected)
                {
                    if (Connected)
                        target.Connect();
                    else
                        target.Disconnect();
                    isConnected = Connected;
                }

                if (isConnected)
                {
                    var now = Environment.TickCount64;
                    foreach (var (button, until) in lastPressed)
                    {
                        if (until > now && pressed.TryAdd(button, until))
                            Report.Buttons |= button;
                    }

                    target.Submit(Report);
                }
            }
            catch (Exception e) when (IsDeviceError(e))
            {
                Log.TraceException("Handheld", "Update Xbox controller", e);
                Close();
            }
        }

        public bool this[Xbox360Button button]
        {
            set
            {
                if (value)
                    Report.Buttons |= button;
            }
        }

        public static byte ScaleTrigger(short value) => (byte)(Math.Max(value, (short)0) * byte.MaxValue / short.MaxValue);

        public void SetButtonWithMinimumPress(Xbox360Button button, bool value)
        {
            if (!value)
                return;
            Report.Buttons |= button;
            pressed[button] = lastPressed.GetValueOrDefault(button, Environment.TickCount64 + MinimumButtonPressMs);
        }

        private static bool IsDeviceError(Exception e) => e is Win32Exception or TimeoutException or InvalidOperationException;
    }
}
