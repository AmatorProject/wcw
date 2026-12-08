
using System.IO;

namespace WindowsCostumizeWizard.MW_Element.UC_Advansed
{
    internal static class WindowsInstallationDetector
    {
        public static bool ContainsWindows(string drive)
        {
            string windowsPath = Path.Combine(drive, "Windows");

            string system32 = Path.Combine(windowsPath, "System32");

            string config = Path.Combine(system32, "config");

            return Directory.Exists(windowsPath)
                && Directory.Exists(system32)
                && File.Exists(Path.Combine(system32, "ntoskrnl.exe"))
                && File.Exists(Path.Combine(config, "SOFTWARE"));
        }
    }
}
