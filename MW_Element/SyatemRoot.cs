
using System;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;

namespace WindowsCostumizeWizard.MW_Element
{
    public static class SystemRoot
    {
        public static async Task<bool> CheckAsync(string wimPath, int index)
        {
            string arguments = $"/English /Get-ImageInfo /ImageFile:\"{wimPath}\" /Index:{index}";

            var startInfo = new ProcessStartInfo
            {
                FileName = "dism.exe",
                Arguments = arguments,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8
            };

            using (var process = new Process { StartInfo = startInfo })
            {
                process.Start();

                string output = await process.StandardOutput.ReadToEndAsync();
                string error = await process.StandardError.ReadToEndAsync();

                await Task.Run(() => process.WaitForExit());

                if (process.ExitCode != 0)
                    return false;

                foreach (string line in output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string trimmed = line.Trim();

                    if (trimmed.StartsWith("System Root", StringComparison.OrdinalIgnoreCase))
                    {
                        string[] parts = trimmed.Split(new[] { ':' }, 2);

                        return parts.Length == 2 && parts[1].Trim().Equals("WINDOWS", StringComparison.OrdinalIgnoreCase);
                    }
                }

                return false;
            }
        }
    }
}
