using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WindowsCostumizeWizard.MW_Element
{
    public static class MountedImageValidator
    {
        public static async Task<bool> CheckAsync()
        {
            try
            {
                string mountPath = wcwAppState.InstallWimPath;
                string wimPath = Path.Combine(wcwAppState.ExtractIsoPath, "sources", "install.wim");

                var psi = new ProcessStartInfo
                {
                    FileName = "dism.exe",
                    Arguments = "/English /Get-MountedWimInfo",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8
                };

                string output;

                using (var process = new Process { StartInfo = psi })
                {
                    process.Start();

                    output = await process.StandardOutput.ReadToEndAsync();
                    await process.StandardError.ReadToEndAsync();
                    await Task.Run(() => process.WaitForExit());

                    if (process.ExitCode != 0)
                        return false;
                }

                string[] lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

                for (int i = 0; i < lines.Length; i++)
                {
                    if (!lines[i].Trim().StartsWith("Mount Dir :", StringComparison.OrdinalIgnoreCase))
                        continue;

                    string currentMount = lines[i].Split(':').Last().Trim();

                    if (!PathsEqual(currentMount, mountPath))
                        continue;

                    string imageFile = null;
                    int index = -1;
                    string status = null;

                    for (int j = i + 1; j < lines.Length && !lines[j].Trim().StartsWith("Mount Dir :", StringComparison.OrdinalIgnoreCase); j++)
                    {
                        string line = lines[j].Trim();

                        if (line.StartsWith("Image File :", StringComparison.OrdinalIgnoreCase))
                            imageFile = line.Substring("Image File :".Length).Trim();

                        if (line.StartsWith("Image Index :", StringComparison.OrdinalIgnoreCase))
                            int.TryParse(line.Substring("Image Index :".Length).Trim(), out index);

                        if (line.StartsWith("Status :", StringComparison.OrdinalIgnoreCase))
                            status = line.Substring("Status :".Length).Trim();
                    }

                    if (imageFile == null || !PathsEqual(imageFile, wimPath) ||
                        index <= 0 ||
                        !string.Equals(status, "Ok", StringComparison.OrdinalIgnoreCase))
                        return false;

                    wcwAppState.InstallIndex = index;
                    return await SystemRoot.CheckAsync(wimPath, index);
                }

                wcwAppState.InstallIndex = -1;
                return false;
            }
            catch
            {
                wcwAppState.InstallIndex = -1;
                return false;
            }
        }

        private static bool PathsEqual(string path1, string path2)
        {
            try
            {
                return string.Equals(
                    Path.GetFullPath(path1.Trim().Trim('"')).TrimEnd('\\'),
                    Path.GetFullPath(path2.Trim().Trim('"')).TrimEnd('\\'),
                    StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }
    }
}