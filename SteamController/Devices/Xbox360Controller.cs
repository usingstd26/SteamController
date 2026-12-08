using System.ComponentModel;
using Nefarius.ViGEm.Client;
using Nefarius.ViGEm.Client.Exceptions;
using Nefarius.ViGEm.Client.Targets;
using Nefarius.ViGEm.Client.Targets.Xbox360;

namespace SteamController.Devices
{
    internal sealed class Xbox360Controller
    {
        private const int MinimumButtonPressMs = 100;
        private ViGEmClient? client;
        private volatile IXbox360Controller? device;
        private bool isConnected;
        private long nextConnectAttempt;
        private bool busNotFound;
        private Dictionary<Xbox360Button, long> lastPressed = new();
        private Dictionary<Xbox360Button, long> pressed = new();

        public bool Valid => device is not null;
        public bool Connected { get; set; }

        internal void Tick()
        {
            var now = Environment.TickCount64;
            if (device is not null || now < nextConnectAttempt)
                return;
            nextConnectAttempt = now + 1000;

            try
            {
                client = new();
                var target = client.CreateXbox360Controller();
                target.AutoSubmitReport = false;
                device = target;
                busNotFound = false;
            }
            catch (VigemBusNotFoundException)
            {
                if (!busNotFound)
                    Log.TraceLine("Handheld: ViGEmBus is not installed.");
                busNotFound = true;
                Close();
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
            if (isConnected)
            {
                try { target?.Disconnect(); }
                catch (VigemTargetNotPluggedInException) { }
                catch (Exception e) when (IsDeviceError(e))
                {
                    Log.TraceException("Handheld", "Disconnect Xbox controller", e);
                }
            }

            isConnected = false;
            client?.Dispose();
            client = null;
            pressed.Clear();
            lastPressed.Clear();
        }

        internal void BeforeUpdate()
        {
            device?.ResetReport();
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
                            target.SetButtonState(button, true);
                    }

                    target.SubmitReport();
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
                    device?.SetButtonState(button, true);
            }
        }

        public short this[Xbox360Axis axis]
        {
            set => device?.SetAxisValue(axis, value);
        }

        public short this[Xbox360Slider slider]
        {
            set => device?.SetSliderValue(slider, (byte)(Math.Clamp(value, (short)0, short.MaxValue) * byte.MaxValue / short.MaxValue));
        }

        public void SetButtonWithMinimumPress(Xbox360Button button, bool value)
        {
            if (!value)
                return;
            device?.SetButtonState(button, true);
            pressed[button] = lastPressed.GetValueOrDefault(button, Environment.TickCount64 + MinimumButtonPressMs);
        }

        private static bool IsDeviceError(Exception e) => e is Win32Exception or VigemAllocFailedException
            or VigemBusAccessFailedException or VigemBusInvalidHandleException or VigemBusVersionMismatchException
            or VigemInvalidTargetException or VigemNoFreeSlotException or VigemNotSupportedException
            or VigemRemovalFailedException or VigemTargetNotPluggedInException or VigemTargetUninitializedException;
    }
}
