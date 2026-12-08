using System.Runtime.InteropServices;

namespace SteamController.Devices
{
    internal static class HidApi
    {
        private const string Library = "hidapi.dll";

        [StructLayout(LayoutKind.Sequential)]
        private struct DeviceInfo
        {
            public nint Path;
            public ushort VendorId;
            public ushort ProductId;
            public nint SerialNumber;
            public ushort ReleaseNumber;
            public nint Manufacturer;
            public nint Product;
            public ushort UsagePage;
            public ushort Usage;
            public int InterfaceNumber;
            public nint Next;
        }

        public static nint Open(ushort vendorId, ushort productId)
        {
            var list = hid_enumerate(vendorId, productId);
            try
            {
                for (var entry = list; entry != 0;)
                {
                    var info = Marshal.PtrToStructure<DeviceInfo>(entry);
                    var device = hid_open_path(info.Path);
                    if (device != 0)
                        return device;
                    entry = info.Next;
                }
            }
            finally
            {
                hid_free_enumeration(list);
            }

            return 0;
        }

        public static string Error(nint device) =>
            Marshal.PtrToStringUni(hid_error(device)) ?? "Unknown HID error.";

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        private static extern nint hid_enumerate(ushort vendorId, ushort productId);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        private static extern void hid_free_enumeration(nint list);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        private static extern nint hid_open_path(nint path);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        private static extern nint hid_error(nint device);

        [DllImport(Library, EntryPoint = "hid_close", CallingConvention = CallingConvention.Cdecl)]
        public static extern void Close(nint device);

        [DllImport(Library, EntryPoint = "hid_read_timeout", CallingConvention = CallingConvention.Cdecl)]
        public static extern int Read(nint device, [Out] byte[] report, nuint length, int timeout);

        [DllImport(Library, EntryPoint = "hid_send_feature_report", CallingConvention = CallingConvention.Cdecl)]
        public static extern int SendFeature(nint device, byte[] report, nuint length);

        [DllImport(Library, EntryPoint = "hid_get_feature_report", CallingConvention = CallingConvention.Cdecl)]
        public static extern int GetFeature(nint device, [In, Out] byte[] report, nuint length);
    }
}
