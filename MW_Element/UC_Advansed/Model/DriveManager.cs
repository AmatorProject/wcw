
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using WindowsCostumizeWizard.MW_Element.UC_Advansed.Models;

namespace WindowsCostumizeWizard.MW_Element.UC_Advansed
{
    public static class DriveManager
    {
        public static ObservableCollection<DriveInfoModel> GetDrives()
        {
            var drives = new ObservableCollection<DriveInfoModel>();

            foreach (DriveInfo drive in DriveInfo.GetDrives())
            {
                try
                {
                    if (!drive.IsReady)
                        continue;

                    string name = drive.VolumeLabel;

                    if (string.IsNullOrWhiteSpace(name))
                        name = drive.DriveType.ToString();

                    drives.Add(new DriveInfoModel
                    {
                        DriveLetter = drive.Name.TrimEnd('\\'),
                        NameDisc = name,
                        SizeAvailableSpace = $"{FormatSize(drive.AvailableFreeSpace)} {Application.Current.Resources["txt_InfoDate"] as string} {FormatSize(drive.TotalSize)}",
                        Icon = "/Resources/Drive.png",
                        DriveUsagePercent = (double)(drive.TotalSize - drive.AvailableFreeSpace) / drive.TotalSize * 100,
                        DriveFreePercent = (double)drive.AvailableFreeSpace / drive.TotalSize * 100,
                    });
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
