using System.Buffers.Binary;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace SteamController.Devices
{
    internal sealed class ViGEmBus(OverlappedDevice device) : IDisposable
    {
        private static readonly Guid BusInterface = new("96e42b22-f5e9-42f8-b043-ed0f932f014f");

        // Buffered write requests from the pinned ViGEmBus SDK's BusShared.h.
        private const uint PlugIn = 0x002aa004;
        private const uint Unplug = 0x002aa008;
        private const uint CheckVersion = 0x002aa00c;
        private const uint WaitReady = 0x002aa010;
        private const uint SubmitReport = 0x002aa808;
        private const int InvalidParameter = 87;
        private uint serial;

        public static ViGEmBus? Open()
        {
            Span<byte> version = stackalloc byte[8];
            WriteHeader(version, 1);
            foreach (var path in DeviceInterfaces.Enumerate(BusInterface))
            {
                var handle = DeviceInterfaces.Open(path, 0xc0000000, overlapped: true);
                if (handle.IsInvalid)
                {
                    var error = Marshal.GetLastPInvokeError();
                    handle.Dispose();
                    throw new Win32Exception(error);
                }

                var io = new OverlappedDevice(handle);
                try
                {
                    io.Control(CheckVersion, version);
                    return new ViGEmBus(io);
                }
                catch (Exception e) when (e is Win32Exception or TimeoutException)
                {
                    io.Dispose();
                    throw;
                }
            }
            return null;
        }

        public void Connect()
        {
            Span<byte> plug = stackalloc byte[16];
            Span<byte> ready = stackalloc byte[8];
            BinaryPrimitives.WriteUInt32LittleEndian(plug[8..], 0); // Xbox 360 wired
            BinaryPrimitives.WriteUInt16LittleEndian(plug[12..], 0x045e);
            BinaryPrimitives.WriteUInt16LittleEndian(plug[14..], 0x028e);

            for (uint candidate = 1; candidate <= 16; candidate++)
            {
                WriteHeader(plug, candidate);
                try
                {
                    device.Control(PlugIn, plug);
                }
                catch (Win32Exception e) when (e.NativeErrorCode == InvalidParameter)
                {
                    // This driver reports a serial already used by another client as invalid.
                    continue;
                }

                serial = candidate;
                WriteHeader(ready, serial);
                device.Control(WaitReady, ready, timeout: 5000);
                return;
            }
            throw new InvalidOperationException("No free ViGEmBus target serial was found.");
        }

        public void Disconnect()
        {
            if (serial == 0)
                return;

            Span<byte> unplug = stackalloc byte[8];
            WriteHeader(unplug, serial);
            device.Control(Unplug, unplug);
            serial = 0;
        }

        public void Submit(in Xbox360Report report)
        {
            Span<byte> packet = stackalloc byte[20];
            WriteReport(packet, serial, report);
            device.Control(SubmitReport, packet);
        }

        internal static void WriteReport(Span<byte> packet, uint target, in Xbox360Report report)
        {
            WriteHeader(packet, target);
            BinaryPrimitives.WriteUInt16LittleEndian(packet[8..], (ushort)report.Buttons);
            packet[10] = report.LeftTrigger;
            packet[11] = report.RightTrigger;
            BinaryPrimitives.WriteInt16LittleEndian(packet[12..], report.LeftThumbX);
            BinaryPrimitives.WriteInt16LittleEndian(packet[14..], report.LeftThumbY);
            BinaryPrimitives.WriteInt16LittleEndian(packet[16..], report.RightThumbX);
            BinaryPrimitives.WriteInt16LittleEndian(packet[18..], report.RightThumbY);
        }

        private static void WriteHeader(Span<byte> packet, uint value)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(packet, (uint)packet.Length);
            BinaryPrimitives.WriteUInt32LittleEndian(packet[4..], value);
        }

        public void Dispose() => device.Dispose();
    }

    [Flags]
    internal enum Xbox360Button : ushort
    {
        Up = 0x0001, Down = 0x0002, Left = 0x0004, Right = 0x0008,
        Start = 0x0010, Back = 0x0020, LeftThumb = 0x0040, RightThumb = 0x0080,
        LeftShoulder = 0x0100, RightShoulder = 0x0200, Guide = 0x0400,
        A = 0x1000, B = 0x2000, X = 0x4000, Y = 0x8000
    }

    internal struct Xbox360Report
    {
        public Xbox360Button Buttons;
        public byte LeftTrigger, RightTrigger;
        public short LeftThumbX, LeftThumbY, RightThumbX, RightThumbY;
    }
}
