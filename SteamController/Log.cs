using System.Diagnostics;

namespace SteamController
{
    internal static class Log
    {
        internal static void TraceLine(string format, params object?[] args)
        {
            Trace.WriteLine(string.Format(format, args));
        }

        internal static void TraceException(string source, string operation, Exception error)
        {
            TraceLine("{0}: {1}: {2}", source, operation, error);
        }
    }
}
