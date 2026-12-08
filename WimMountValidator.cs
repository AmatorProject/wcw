using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace WindowsCostumizeWizard
{
    public enum WimImageType
    {
        Install,
        Boot
    }

    public enum WimValidationResult
    {
        None,
        Ready,
        NeedsRepair,
        NotMounted
    }

    public static class WimMountValidator
    {
        public static WimValidationResult Validate(WimImageType imageType, out int imageIndex)
        {
            imageIndex = -1;
            string mountPath;
            string expectedImagePath;

            if (imageType == WimImageType.Install)
            {
                mountPath = wcwAppState.InstallWimPath;
                expectedImagePath = Path.Combine(wcwAppState.ExtractIsoPath, "sources", "install.wim");
            }

            else
            {
                mountPath = Path.Combine(wcwAppState.WorkDirectory, "BootWim");
                expectedImagePath = Path.Combine(wcwAppState.ExtractIsoPath, "sources", "boot.wim");
            }

            string output;

            try
            {
                using (Process process = new Process())
                {
                    process.StartInfo = new ProcessStartInfo
                    {
                        FileName = "dism.exe",
                        Arguments = "/English /Get-MountedWimInfo",
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        StandardOutputEncoding = Encoding.UTF8
                    };

                    process.Start();
                    string standardOutput = process.StandardOutput.ReadToEnd();
                    string standardError = process.StandardError.ReadToEnd();
                    process.WaitForExit();

                    if (process.ExitCode != 0)
                        return WimValidationResult.NotMounted;

                    output = standardOutput;
                }
            }
            catch
            {
                return WimValidationResult.NotMounted;
            }

            Dictionary<string, string> mountInfo = FindMountInfo(output, mountPath);

            if (mountInfo == null)
                return WimValidationResult.NotMounted;

            mountInfo.TryGetValue("Image File", out string imageFile);
            mountInfo.TryGetValue("Status", out string status);
            mountInfo.TryGetValue("Image Index", out string indexText);

            if (!PathsEqual(imageFile, expectedImagePath))
                return WimValidationResult.NeedsRepair;

            if (status != "Ok" && status != "Yes")
                return WimValidationResult.NeedsRepair;

            if (!int.TryParse(indexText, out imageIndex) || imageIndex < 1)
            {
                imageIndex = -1;
                return WimValidationResult.NeedsRepair;
            }

            return WimValidationResult.Ready;
        }

        private static Dictionary<string, string> FindMountInfo(string output, string requiredMountPath)
        {
            string[] blocks = output.Split(new[] { "\r\n\r\n", "\n\n" }, StringSplitOptions.RemoveEmptyEntries);

            foreach (string block in blocks)
            {
                Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

                foreach (string line in block.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries))
                {
                    int separator = line.IndexOf(':');

                    if (separator < 0)
                        continue;

                    string key = line.Substring(0, separator).Trim();
                    string value = line.Substring(separator + 1).Trim();

                    values[key] = value;
                }

                if (values.TryGetValue("Mount Dir", out string mountDir) &&  PathsEqual(mountDir, requiredMountPath))
                {
                    return values;
                }
            }

            return null;
        }

        private static bool PathsEqual(string path1, string path2)
        {
            if (string.IsNullOrWhiteSpace(path1) ||
                string.IsNullOrWhiteSpace(path2))
                return false;

            try
            {
                string normalized1 = Path.GetFullPath(path1)
                    .TrimEnd(Path.DirectorySeparatorChar,
                             Path.AltDirectorySeparatorChar);

                string normalized2 = Path.GetFullPath(path2)
                    .TrimEnd(Path.DirectorySeparatorChar,
                             Path.AltDirectorySeparatorChar);

                return string.Equals(normalized1, normalized2, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }
    }
}