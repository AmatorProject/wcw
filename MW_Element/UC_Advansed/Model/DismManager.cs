using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace WindowsCostumizeWizard.MW_Element.UC_Advansed
{
    public static class DismManager
    {
        private static readonly object processLock = new object();
        private static Process activeProcess;

        public static async Task<int> CaptureImageAsync(string sourceDrive, string outputFile, string edition, string compression, Action<string> onOutput)
        {
            string dismPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "System32", "dism.exe");

            if (!File.Exists(dismPath))
                throw new FileNotFoundException("Не знайдено dism.exe", dismPath);

            string outputFolder = Path.GetDirectoryName(outputFile);

            if (!string.IsNullOrEmpty(outputFolder))
                Directory.CreateDirectory(outputFolder);

            string captureDir = sourceDrive.TrimEnd('\\', '/') + "\\";

            if (string.Equals(compression, "recovery", StringComparison.OrdinalIgnoreCase))
            {
                string tempFile = Path.Combine(outputFolder, Path.GetFileNameWithoutExtension(outputFile) + ".capture-temp.wim");

                try
                {
                    if (File.Exists(tempFile))
                        File.Delete(tempFile);

                    string captureArguments =
                        "/Capture-Image" +
                        " /ImageFile:\"" + tempFile + "\"" +
                        " /CaptureDir:" + captureDir +
                        " /Name:\"" + edition + "\"" +
                        " /Compress:MAX" +
                        " /CheckIntegrity" +
                        " /Verify";

                    int captureExitCode = await RunDismAsync(dismPath, captureArguments, onOutput);

                    if (captureExitCode != 0)
                        return captureExitCode;

                    string exportArguments =
                        "/Export-Image" +
                        " /SourceImageFile:\"" + tempFile + "\"" +
                        " /SourceIndex:1" +
                        " /DestinationImageFile:\"" + outputFile + "\"" +
                        " /Compress:recovery" +
                        " /CheckIntegrity" +
                        " /Verify";

                    return await RunDismAsync(
                        dismPath,
                        exportArguments,
                        onOutput);
                }
                finally
                {
                    if (File.Exists(tempFile))
                        File.Delete(tempFile);
                }
            }

            string arguments =
                "/Capture-Image" +
                " /ImageFile:\"" + outputFile + "\"" +
                " /CaptureDir:" + captureDir +
                " /Name:\"" + edition + "\"" +
                " /Compress:" + compression +
                " /CheckIntegrity" +
                " /Verify";

            return await RunDismAsync(dismPath, arguments, onOutput);
        }

        private static async Task<int> RunDismAsync(string dismPath, string arguments, Action<string> onOutput)
        {
            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = dismPath,
                Arguments = arguments,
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
                    throw new Exception("Не вдалося запустити DISM.");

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