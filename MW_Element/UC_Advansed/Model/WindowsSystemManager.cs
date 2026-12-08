
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;

using WindowsCostumizeWizard.MW_Element.UC_Advansed.Models;

namespace WindowsCostumizeWizard.MW_Element.UC_Advansed
{
    public static class WindowsSystemManager
    {
        public static ObservableCollection<WindowsSystemModel> GetSystemDrives()
        {
            var drives = new ObservableCollection<WindowsSystemModel>();

            string currentWindows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);

            string currentDrive = Path.GetPathRoot(currentWindows);

            string currentVersion = WindowsVersionReader.GetOnlineVersion();

            foreach (DriveInfo drive in DriveInfo.GetDrives())
            {
                try
                {
                    if (!drive.IsReady)
                        continue;

                    string version = "";

                    // Поточна запущена Windows.
                    if (string.Equals(
                        drive.Name,
                        currentDrive,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        version = currentVersion;
                    }
                    // Інші диски: пошук офлайн Windows.
                    else if (WindowsInstallationDetector.ContainsWindows(drive.Name))
                    {
                        version = WindowsVersionReader.GetOfflineVersion(drive.Name);
                    }

                    // Якщо Windows не знайдена або версію не отримано — пропускаємо.
                    if (string.IsNullOrWhiteSpace(version))
                        continue;

                    string name = drive.VolumeLabel;

                    if (string.IsNullOrWhiteSpace(name))
                        name = drive.DriveType.ToString();

                    drives.Add(new WindowsSystemModel
                    {
                        IsLocalSystem = string.Equals(drive.Name, currentDrive, StringComparison.OrdinalIgnoreCase),
                        DriveLetter = drive.Name.TrimEnd('\\'),
                        NameDisc = name,
                        NameSystem = version,
                        SizeAvailableSpace = $"{FormatSize(drive.AvailableFreeSpace)} {Application.Current.Resources["txt_InfoDate"] as string} {FormatSize(drive.TotalSize)}",
                        Icon = "/Resources/DriveSystem.png",
                        DriveUsagePercent = (double)(drive.TotalSize - drive.AvailableFreeSpace) / drive.TotalSize * 100,
                        DriveFreePercent = (double)drive.AvailableFreeSpace / drive.TotalSize * 100,});
                }
                catch
                {
                    // Недоступний диск пропускаємо.
                }
            }

            return drives;
        }

        private static string FormatSize(long bytes)
        {
            string[] units = { "B", "KB", "MB", "GB", "TB" };

            double size = bytes;
            int unit = 0;

            while (size >= 1024 && unit < units.Length - 1)
            {
                size /= 1024;
                unit++;
            }

            return $"{size:F2} {units[unit]}";
        }
    }
}
