using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace SteamController.Devices
{
    internal static class DeviceInterfaces
    {
        private const uint Present = 2;
        private const uint DeviceInterface = 16;
        private const int NoMoreItems = 259;
        private const int InsufficientBuffer = 122;

        public static IEnumerable<string> Enumerate(Guid interfaceClass)
        {
            using var devices = SetupDiGetClassDevsW(in interfaceClass, 0, 0, Present | DeviceInterface);
            if (devices.IsInvalid)
                throw new Win32Exception();

            for (uint index = 0; ; index++)
            {
                var data = new InterfaceData { Size = (uint)Marshal.SizeOf<InterfaceData>() };
                if (!SetupDiEnumDeviceInterfaces(devices, 0, in interfaceClass, index, ref data))
                {
                    var error = Marshal.GetLastPInvokeError();
                    if (error == NoMoreItems)
                        yield break;
                    throw new Win32Exception(error);
                }

                yield return GetPath(devices, ref data);
            }
        }

        private static string GetPath(DeviceInfoSet devices, ref InterfaceData data)
        {
            if (!SetupDiGetDeviceInterfaceDetailW(devices, ref data, 0, 0, out var size, 0) &&
                Marshal.GetLastPInvokeError() != InsufficientBuffer)
                throw new Win32Exception();

            var detail = Marshal.AllocHGlobal(checked((int)size));
            try
            {
                // The x64 wide structure is eight bytes, but DevicePath starts immediately after cbSize.
                Marshal.WriteInt32(detail, 8);
                if (!SetupDiGetDeviceInterfaceDetailW(devices, ref data, detail, size, out _, 0))
                    throw new Win32Exception();
                return Marshal.PtrToStringUni(detail + sizeof(uint))!;
            }
            finally
            {
                Marshal.FreeHGlobal(detail);
            }
        }

        public static SafeFileHandle Open(string path, uint access, bool overlapped = false) =>
            CreateFileW(path, access, 3, 0, 3, overlapped ? 0x40000000u : 0, 0);

        [StructLayout(LayoutKind.Sequential)]
        private struct InterfaceData
        {
            public uint Size;
            public Guid InterfaceClass;
            public uint Flags;
            public nint Reserved;
        }

        private sealed class DeviceInfoSet : SafeHandleMinusOneIsInvalid
        {
            public DeviceInfoSet() : base(ownsHandle: true) { }
            protected override bool ReleaseHandle() => SetupDiDestroyDeviceInfoList(handle);
        }

        [DllImport("setupapi.dll", ExactSpelling = true, SetLastError = true)]
        private static extern DeviceInfoSet SetupDiGetClassDevsW(in Guid guid, nint enumerator, nint parent, uint flags);

        [DllImport("setupapi.dll", ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetupDiEnumDeviceInterfaces(DeviceInfoSet devices, nint info, in Guid guid, uint index, ref InterfaceData data);

        [DllImport("setupapi.dll", ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetupDiGetDeviceInterfaceDetailW(DeviceInfoSet devices, ref InterfaceData data, nint detail, uint size, out uint required, nint info);

        [DllImport("setupapi.dll", ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetupDiDestroyDeviceInfoList(nint devices);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
        private static extern SafeFileHandle CreateFileW(string path, uint access, uint share, nint security, uint disposition, uint flags, nint template);
    }
}
