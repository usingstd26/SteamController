using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace SteamController.Devices
{
    internal sealed unsafe class OverlappedDevice(SafeFileHandle handle) : IDisposable
    {
        private const int IoPending = 997;
        private const int OperationAborted = 995;
        private const int WaitTimeout = 258;
        private readonly EventWaitHandle completion = new(false, EventResetMode.ManualReset);

        public SafeFileHandle Handle => handle;

        public int Read(Span<byte> buffer, uint timeout)
        {
            completion.Reset();
            var request = new NativeOverlapped { EventHandle = completion.SafeWaitHandle.DangerousGetHandle() };
            fixed (byte* bytes = buffer)
            {
                if (ReadFile(handle, bytes, (uint)buffer.Length, out var received, &request))
                    return (int)received;
                return Wait(ref request, timeout);
            }
        }

        public void Control(uint code, ReadOnlySpan<byte> input, uint timeout = 1000)
        {
            completion.Reset();
            var request = new NativeOverlapped { EventHandle = completion.SafeWaitHandle.DangerousGetHandle() };
            fixed (byte* bytes = input)
            {
                if (!DeviceIoControl(handle, code, bytes, (uint)input.Length, 0, 0, out _, &request) && Wait(ref request, timeout) < 0)
                    throw new TimeoutException("The virtual controller driver did not respond.");
            }
        }

        private int Wait(ref NativeOverlapped request, uint timeout)
        {
            if (Marshal.GetLastPInvokeError() != IoPending)
                throw new Win32Exception();

            if (GetOverlappedResultEx(handle, ref request, out var received, timeout, false))
                return (int)received;

            var error = Marshal.GetLastPInvokeError();
            if (error != WaitTimeout)
                throw new Win32Exception(error);

            // Drain the canceled operation before releasing the pinned buffer and OVERLAPPED.
            CancelIoEx(handle, ref request);
            if (GetOverlappedResult(handle, ref request, out received, true))
                return (int)received;
            error = Marshal.GetLastPInvokeError();
            if (error != OperationAborted)
                throw new Win32Exception(error);
            return -1;
        }

        public void Dispose()
        {
            handle.Dispose();
            completion.Dispose();
        }

        [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool ReadFile(SafeFileHandle file, byte* buffer, uint size, out uint read, NativeOverlapped* request);

        [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DeviceIoControl(SafeFileHandle device, uint code, byte* input, uint inputSize, nint output, uint outputSize, out uint received, NativeOverlapped* request);

        [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetOverlappedResultEx(SafeFileHandle file, ref NativeOverlapped request, out uint received, uint timeout, [MarshalAs(UnmanagedType.Bool)] bool alertable);

        [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetOverlappedResult(SafeFileHandle file, ref NativeOverlapped request, out uint received, [MarshalAs(UnmanagedType.Bool)] bool wait);

        [DllImport("kernel32.dll", ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CancelIoEx(SafeFileHandle file, ref NativeOverlapped request);
    }
}
