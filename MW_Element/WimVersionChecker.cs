
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace WindowsCostumizeWizard
{
    public enum WindowsImageVersion
    {
        Unknown,
        Windows10,
        Windows11
    }

    public static class WimVersionChecker
    {
        public static async Task<WindowsImageVersion> CheckAsync(string wimPath)
        {
            if (!File.Exists(wimPath))
                return WindowsImageVersion.Unknown;

            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = "dism.exe",
                    Arguments = $"/English /Get-WimInfo /WimFile:\"{wimPath}\" /Index:1",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };

                using (var process = new Process())
                {
                    process.StartInfo = startInfo;
                    process.Start();

                    Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
                    Task<string> errorTask = process.StandardError.ReadToEndAsync();

                    await Task.Run(() => process.WaitForExit());

                    string output = await outputTask;
                    string error = await errorTask;

                    if (process.ExitCode != 0)
                        return WindowsImageVersion.Unknown;

                    // Шукаємо тільки Version : 10.0.xxxxx
                    Match match = Regex.Match(output, @"^\s*Version\s*:\s*10\.0\.(\d+)\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);

                    if (!match.Success)
                        return WindowsImageVersion.Unknown;

                    if (!int.TryParse(match.Groups[1].Value, out int build))
                        return WindowsImageVersion.Unknown;

                    return build >= 22000
                        ? WindowsImageVersion.Windows11
                        : WindowsImageVersion.Windows10;
                }
            }
            catch
            {
                return WindowsImageVersion.Unknown;
            }
        }
    }
}
