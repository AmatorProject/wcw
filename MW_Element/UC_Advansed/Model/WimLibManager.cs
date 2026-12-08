using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace WindowsCostumizeWizard.MW_Element.UC_Advansed
{
    public static class WimLibManager
    {
        private static readonly object processLock = new object();
        private static Process activeProcess;

        public static async Task<int> CaptureAsync(string sourceDrive, string outputFile, string edition, string compression, Action<string> onOutput)
        {
            string wimLibPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wimlib", "wimlib-imagex.exe");

            if (!File.Exists(wimLibPath))
                throw new FileNotFoundException("Не знайдено wimlib-imagex.exe", wimLibPath);

            string outputFolder = Path.GetDirectoryName(outputFile);

            if (!string.IsNullOrEmpty(outputFolder))
                Directory.CreateDirectory(outputFolder);

            string sourcePath = sourceDrive.TrimEnd('\\', '/') + "\\.";

            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = wimLibPath,
                Arguments = "capture \"" + sourcePath + "\" \"" + outputFile + "\" \"" + edition + "\" --snapshot --compress=" + compression,
                WorkingDirectory = Path.GetDirectoryName(wimLibPath),
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            using (Process process = new Process())
            {
                process.StartInfo = startInfo;

                process.OutputDataReceived += (sender, e) =>
                {
                    if (e.Data != null)
                        onOutput?.Invoke(e.Data);
                };

                process.ErrorDataReceived += (sender, e) =>
                {
                    if (e.Data != null)
                        onOutput?.Invoke(e.Data);
                };

                if (!process.Start())
                    throw new Exception("Не вдалося запустити WimLib.");

                lock (processLock)
                {
                    activeProcess = process;
                }

                try
                {
                    process.BeginOutputReadLine();
                    process.BeginErrorReadLine();

                    await Task.Run(() => process.WaitForExit());

                    process.WaitForExit();

                    return process.ExitCode;
                }
                finally
                {
                    lock (processLock)
                    {
                        if (ReferenceEquals(activeProcess, process))
                            activeProcess = null;
                    }
                }
            }
        }

        public static void StopCapture()
        {
            lock (processLock)
            {
                if (activeProcess != null && !activeProcess.HasExited)
                    activeProcess.Kill();
            }
        }
    }
}