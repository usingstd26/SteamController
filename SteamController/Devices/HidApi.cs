using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace SteamController.Devices
{
    internal sealed class HidApi : IDisposable
    {
        private const uint ReadWrite = 0xc0000000;
        private const ushort VendorUsagePage = 0xff00;
        private readonly OverlappedDevice device;
        private readonly byte[] nativeInput;
        private readonly byte[] feature;

        private HidApi(SafeFileHandle handle, Caps caps)
        {
            nativeInput = new byte[caps.InputReportLength];
            feature = new byte[caps.FeatureReportLength];
            device = new(handle);
        }

        public static HidApi? Open(ushort vendorId, ushort productId, int reportSize)
        {
            HidD_GetHidGuid(out var hidClass);
            foreach (var path in DeviceInterfaces.Enumerate(hidClass))
            {
                using var probe = DeviceInterfaces.Open(path, 0);
                if (probe.IsInvalid)
                    continue;

                var ids = new Attributes { Size = (uint)Marshal.SizeOf<Attributes>() };
                if (!HidD_GetAttributes(probe, ref ids) || ids.VendorId != vendorId || ids.ProductId != productId ||
                    !HidD_GetPreparsedData(probe, out var preparsed))
                    continue;

                Caps caps;
                try
                {
                    if (HidP_GetCaps(preparsed, out caps) != 0x00110000 ||
                        caps.UsagePage < VendorUsagePage ||
                        caps.InputReportLength < reportSize || caps.FeatureReportLength < 5)
                        continue;
                }
                finally
                {
                    HidD_FreePreparsedData(preparsed);
                }

                var handle = DeviceInterfaces.Open(path, ReadWrite, overlapped: true);
                if (!handle.IsInvalid)
                    return new HidApi(handle, caps);

                var error = Marshal.GetLastPInvokeError();
                handle.Dispose();
                Log.TraceLine("Steam Deck HID: open failed: {0}", new Win32Exception(error).Message);
            }
            return null;
        }

        public int Read(Span<byte> report, uint timeout)
        {
            var count = device.Read(nativeInput, timeout);
            if (count <= 0)
                return 0;

            // Windows prepends a zero report ID for unnumbered HID reports.
            var start = nativeInput[0] == 0 ? 1 : 0;
            var length = Math.Min(count - start, report.Length);
            nativeInput.AsSpan(start, length).CopyTo(report);
            return length;
        }

        public void SendFeature(ReadOnlySpan<byte> command)
        {
            feature.AsSpan().Clear();
            command.CopyTo(feature.AsSpan(1));
            if (!HidD_SetFeature(device.Handle, feature, (uint)feature.Length))
                throw new Win32Exception();
        }

        public void Dispose() => device.Dispose();

        [StructLayout(LayoutKind.Sequential)]
        private struct Attributes
        {
            public uint Size;
            public ushort VendorId;
            public ushort ProductId;
            public ushort Version;
        }

        [StructLayout(LayoutKind.Sequential, Size = 64)]
        private struct Caps
        {
            public ushort Usage;
            public ushort UsagePage;
            public ushort InputReportLength;
            public ushort OutputReportLength;
            public ushort FeatureReportLength;
        }

        [DllImport("hid.dll", ExactSpelling = true)]
        private static extern void HidD_GetHidGuid(out Guid guid);

        [DllImport("hid.dll", ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.U1)]
        private static extern bool HidD_GetAttributes(SafeFileHandle device, ref Attributes attributes);

        [DllImport("hid.dll", ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.U1)]
        private static extern bool HidD_GetPreparsedData(SafeFileHandle device, out nint preparsed);

        [DllImport("hid.dll", ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.U1)]
        private static extern bool HidD_FreePreparsedData(nint preparsed);

        [DllImport("hid.dll", ExactSpelling = true)]
        private static extern int HidP_GetCaps(nint preparsed, out Caps caps);

        [DllImport("hid.dll", ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.U1)]
        private static extern bool HidD_SetFeature(SafeFileHandle device, byte[] data, uint length);
    }
}
