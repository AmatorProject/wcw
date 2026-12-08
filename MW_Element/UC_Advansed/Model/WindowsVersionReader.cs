
using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using Microsoft.Win32;

namespace WindowsCostumizeWizard.MW_Element.UC_Advansed
{
    internal static class WindowsVersionReader
    {
        // ОТРИМАННЯ НАЗВИ ПОТОЧНОЇ WINDOWS
        public static string GetOnlineVersion()
        {
            try
            {
                var process = new Process();

                process.StartInfo = new ProcessStartInfo
                {
                    FileName = "systeminfo.exe",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };

                process.Start();

                string output = process.StandardOutput.ReadToEnd();

                process.WaitForExit();

                foreach (string line in output.Split(
                    new[] { '\r', '\n' },
                    StringSplitOptions.RemoveEmptyEntries))
                {
                    if (line.StartsWith("OS Name:",
                        StringComparison.OrdinalIgnoreCase)
                        || line.StartsWith("Имя ОС:",
                        StringComparison.OrdinalIgnoreCase)
                        || line.StartsWith("Назва ОС:",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        int separator = line.IndexOf(':');

                        if (separator >= 0)
                            return NormalizeName(line.Substring(separator + 1));
                    }
                }

                // Резервне отримання назви з реєстру поточної Windows.
                using (RegistryKey key =
                    RegistryKey.OpenBaseKey(
                        RegistryHive.LocalMachine,
                        RegistryView.Registry64)
                    .OpenSubKey(
                        @"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    return NormalizeName(
                        key?.GetValue("ProductName") as string);
                }
            }
            catch
            {
                return "";
            }
        }

        // ОТРИМАННЯ НАЗВИ ОФЛАЙН WINDOWS
        public static string GetOfflineVersion(string drive)
        {
            string softwarePath = Path.Combine(
                drive,
                @"Windows\System32\Config\SOFTWARE");

            if (!File.Exists(softwarePath))
                return "";

            string hiveName = "OfflineOS_" +
                Guid.NewGuid().ToString("N");

            bool loaded = false;

            try
            {
                // Завантажуємо офлайн-реєстр.
                if (!RunReg(
                    $"load \"HKLM\\{hiveName}\" \"{softwarePath}\""))
                    return "";

                loaded = true;

                string productName = "";

                using (RegistryKey key =
                    RegistryKey.OpenBaseKey(
                        RegistryHive.LocalMachine,
                        RegistryView.Registry64)
                    .OpenSubKey(
                        hiveName +
                        @"\Microsoft\Windows NT\CurrentVersion"))
                {
                    productName = key?.GetValue("ProductName") as string;
                }

                return NormalizeName(productName);
            }
            catch
            {
                return "";
            }
            finally
            {
                // Обов'язково вивантажуємо офлайн-реєстр.
                if (loaded)
                    RunReg($"unload \"HKLM\\{hiveName}\"");
            }
        }

        // ЗАПУСК REG.EXE
        private static bool RunReg(string arguments)
        {
            try
            {
                using (var process = new Process())
                {
                    process.StartInfo = new ProcessStartInfo
                    {
                        FileName = "reg.exe",
                        Arguments = arguments,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };

                    process.Start();
                    process.WaitForExit();

                    return process.ExitCode == 0;
                }
            }
            catch
            {
                return false;
            }
        }

        // ОЧИЩЕННЯ НАЗВИ WINDOWS

        private static string NormalizeName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return "";

            int index = name.IndexOf("Windows", StringComparison.OrdinalIgnoreCase);

            if (index < 0)
                return "";

            return name.Substring(index).Trim();
        }
    }
}
