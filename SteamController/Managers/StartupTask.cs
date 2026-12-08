using System.Runtime.InteropServices;
using System.Xml.Linq;

namespace SteamController.Managers
{
    internal static class StartupTask
    {
        private const string TaskName = "Steam Deck Controller - Sign-in";
        private const string UsersGroup = "S-1-5-32-545";
        private const int CreateOrUpdate = 6;
        private const int GroupLogon = 4;
        private const int FileNotFound = unchecked((int)0x80070002);

        public static int Configure(bool enable)
        {
            try
            {
                var schedulerType = Type.GetTypeFromProgID("Schedule.Service", throwOnError: true)
                    ?? throw new InvalidOperationException("Windows Task Scheduler is unavailable.");
                dynamic scheduler = Activator.CreateInstance(schedulerType)
                    ?? throw new InvalidOperationException("Could not start Windows Task Scheduler.");
                try
                {
                    scheduler.Connect();
                    dynamic folder = scheduler.GetFolder(@"\");
                    try
                    {
                        if (enable)
                        {
                            var executable = Environment.ProcessPath
                                ?? throw new InvalidOperationException("Could not locate the controller executable.");
                            object task = folder.RegisterTask(TaskName, CreateDefinition(executable), CreateOrUpdate,
                                UsersGroup, null, GroupLogon, null);
                            Marshal.FinalReleaseComObject(task);
                        }
                        else
                        {
                            try { folder.DeleteTask(TaskName, 0); }
                            catch (Exception e) when (e.HResult == FileNotFound) { }
                        }
                    }
                    finally
                    {
                        Marshal.FinalReleaseComObject((object)folder);
                    }
                }
                finally
                {
                    Marshal.FinalReleaseComObject((object)scheduler);
                }

                return 0;
            }
            catch (Exception e) when (e is COMException or UnauthorizedAccessException or InvalidOperationException)
            {
                Log.TraceException("Windows startup", enable ? "Register task" : "Delete task", e);
                return 1;
            }
        }

        internal static string CreateDefinition(string executable)
        {
            XNamespace ns = "http://schemas.microsoft.com/windows/2004/02/mit/task";
            return new XElement(ns + "Task",
                new XAttribute("version", "1.2"),
                new XElement(ns + "RegistrationInfo",
                    new XElement(ns + "Description", "Starts Steam Deck Controller when a user signs in to Windows.")),
                new XElement(ns + "Triggers", new XElement(ns + "LogonTrigger")),
                new XElement(ns + "Principals",
                    new XElement(ns + "Principal",
                        new XAttribute("id", "SignedInUser"),
                        new XElement(ns + "GroupId", UsersGroup),
                        new XElement(ns + "RunLevel", "LeastPrivilege"))),
                new XElement(ns + "Settings",
                    new XElement(ns + "MultipleInstancesPolicy", "Parallel"),
                    new XElement(ns + "DisallowStartIfOnBatteries", false),
                    new XElement(ns + "StopIfGoingOnBatteries", false),
                    new XElement(ns + "StartWhenAvailable", true),
                    new XElement(ns + "RunOnlyIfNetworkAvailable", false),
                    new XElement(ns + "ExecutionTimeLimit", "PT0S")),
                new XElement(ns + "Actions",
                    new XAttribute("Context", "SignedInUser"),
                    new XElement(ns + "Exec",
                        new XElement(ns + "Command", executable),
                        new XElement(ns + "WorkingDirectory", Path.GetDirectoryName(executable)))))
                .ToString(SaveOptions.DisableFormatting);
        }
    }
}
