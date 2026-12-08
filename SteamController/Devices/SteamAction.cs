using System.Buffers.Binary;

namespace SteamController.Devices
{
    internal abstract class SteamAction
    {
        internal abstract void Reset();
        internal abstract void Read(byte[] buffer);
    }

    internal sealed class SteamButton(int offset, byte mask) : SteamAction
    {
        private static readonly TimeSpan Debounce = TimeSpan.FromMilliseconds(10);
        private DateTime holdSince;
        private string? consumed;
        private bool lastValue;

        public bool Value { get; private set; }

        public static implicit operator bool(SteamButton button) => button.Hold(Debounce, null);
        public bool JustPressed() => !lastValue && Value;

        public bool Pressed(TimeSpan minimumDuration = default) =>
            lastValue && !Value && consumed is null && DateTime.UtcNow - holdSince >= minimumDuration;

        public bool Hold(TimeSpan duration, string? consumer)
        {
            if (!Value || (consumed is not null && consumed != consumer) || DateTime.UtcNow - holdSince < duration)
                return false;

            consumed = consumer;
            return true;
        }

        public bool HoldOnce(TimeSpan duration, string consumer)
        {
            if (!Hold(duration, null))
                return false;

            consumed = consumer;
            return true;
        }

        internal override void Read(byte[] buffer)
        {
            lastValue = Value;
            Value = (buffer[offset] & mask) != 0;
            if (JustPressed())
            {
                holdSince = DateTime.UtcNow;
                consumed = null;
            }
        }

        internal override void Reset()
        {
            Value = lastValue = false;
            consumed = null;
        }
    }

    internal enum DeltaValueMode
    {
        Delta,
        AbsoluteTime
    }

    internal sealed class SteamAxis(int offset) : SteamAction
    {
        private short lastValue;
        public short Value { get; private set; }
        public SteamButton? Touch { get; set; }
        public SteamAxis? OtherAxis { get; set; }
        public SteamController Controller { get; set; } = null!;

        public static implicit operator short(SteamAxis axis) => axis.Value;

        private static bool OutsideDeadzone(int value, int other, short deadzone) =>
            (long)value * value + (long)other * other > deadzone * deadzone;

        private bool OutsideDeadzone(short deadzone) => OutsideDeadzone(Value, OtherAxis?.Value ?? 0, deadzone);

        public bool BecameActive(short deadzone) =>
            OutsideDeadzone(deadzone) && !OutsideDeadzone(lastValue, OtherAxis?.lastValue ?? 0, deadzone);

        public short GetValue(short deadzone) => OutsideDeadzone(deadzone) ? Value : (short)0;

        public double GetDeltaValue(double range, DeltaValueMode mode, short deadzone)
        {
            if (!OutsideDeadzone(deadzone))
                return 0.0;

            int delta = mode == DeltaValueMode.Delta ? Value - lastValue : (int)(Value * Controller.DeltaTime);
            if (delta == 0)
                return 0.0;

            return (double)(delta - short.MinValue) / (short.MaxValue - short.MinValue) * (2 * range) - range;
        }

        internal override void Read(byte[] buffer)
        {
            lastValue = Value;
            Value = BinaryPrimitives.ReadInt16LittleEndian(buffer.AsSpan(offset, 2));
            if (Touch?.JustPressed() == true)
                lastValue = Value;
        }

        internal override void Reset() => Value = lastValue = 0;
    }
}
