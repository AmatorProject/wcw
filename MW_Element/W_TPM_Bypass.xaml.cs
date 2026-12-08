
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace WindowsCostumizeWizard.MW_Element
{
    public partial class W_TPM_Bypass : Window, INotifyPropertyChanged
    {
        private string MountPath => wcwAppState.BootWimPath;
        private string LogPath => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "TPM_Bypass.log");
        private readonly object _logLock = new object();
        private bool _isBusy;
        private bool _isMounted;
        private string _bypassConsoleText = "";
        private bool _hasProgressLine;
        private ResourceDictionary RES => System.Windows.Application.Current.Resources;

        public string BypassConsoleText
        {
            get => _bypassConsoleText;
            set
            {
                _bypassConsoleText = value;
                OnPropertyChanged(nameof(BypassConsoleText));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public W_TPM_Bypass()
        {
            InitializeComponent();
            DataContext = this;
            Loaded += W_TPM_Bypass_Loaded;

            _isMounted =
                wcwAppState.BootValidationResult == WimValidationResult.Ready &&
                wcwAppState.BootIndex > 0;

            if (_isMounted)
            {
                btnMountBoot.IsEnabled = false;
                btnClose.IsEnabled = false;
                btnUnmountBoot.IsEnabled = true;
                btnAddBypass.IsEnabled = true;
                LoadConsoleLog();
            }
            else
            {
                btnClose.IsEnabled = true;
                btnUnmountBoot.IsEnabled = false;
                btnAddBypass.IsEnabled = false;
            }
        }

        private async void W_TPM_Bypass_Loaded(object sender, RoutedEventArgs e)
        {
            string installWim = Path.Combine(wcwAppState.ExtractIsoPath, "sources", "install.wim");
            WindowsImageVersion version = await WimVersionChecker.CheckAsync(installWim);
            switch (version)
            {
                case WindowsImageVersion.Windows10:
                    txtWinInfoVersion.Text = RES["Text_Win10Info"] as string;
                    break;

                case WindowsImageVersion.Windows11:
                    txtWinInfoVersion.Text = RES["Text_Win11Info"] as string;
                    btnMountBoot.IsEnabled = !_isMounted;
                    break;

                default:
                    txtWinInfoVersion.Text = RES["Text_WinUnknownInfo"] as string;
                    break;
            }
        }


        private void LoadConsoleLog()
        {
            try
            {
                if (File.Exists(LogPath))
                {
                    BypassConsoleText = File.ReadAllText(LogPath, Encoding.UTF8);
                }
            }
            catch
            {
            }
        }

        private void WriteConsole(string text)
        {
            if (string.IsNullOrEmpty(text))
                return;

            string line = text.TrimEnd('\r', '\n');
            bool isProgress = Regex.IsMatch(line, @"\d+(?:\.\d+)?%");

            Dispatcher.Invoke(() =>
            {
                if (isProgress)
                {
                    if (_hasProgressLine)
                    {
                        int lastNewLine = BypassConsoleText.LastIndexOf(Environment.NewLine);

                        BypassConsoleText = lastNewLine >= 0
                                ? BypassConsoleText.Substring(0, lastNewLine + Environment.NewLine.Length) + line
                                : line;
                    }
                    else
                    {
                        BypassConsoleText += line;
                        _hasProgressLine = true;
                    }
                }
                else
                {
                    if (_hasProgressLine)
                    {
                        BypassConsoleText += Environment.NewLine;
                        _hasProgressLine = false;
                    }

                    BypassConsoleText += line + Environment.NewLine;
                }
            });

            if (!isProgress)
            {
                try
                {
                    lock (_logLock)
                    {
                        File.AppendAllText(LogPath, line + Environment.NewLine, Encoding.UTF8);
                    }
                }
                catch
                {
                }
            }
        }

        private void Console_TextChanged(object sender, TextChangedEventArgs e)
        {
            txtConsole.ScrollToEnd();
        }

        private async Task<(int ExitCode, string Output)> RunCommand(string fileName, string arguments)
        {
            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = fileName,
                    Arguments = arguments,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage),
                    StandardErrorEncoding = Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage)
                };

                using (var process = new Process())
                {
                    process.StartInfo = startInfo;
                    StringBuilder output = new StringBuilder();
                    process.OutputDataReceived += (s, e) =>
                    {
                        if (e.Data == null)
                            return;

                        lock (output)
                        {
                            output.AppendLine(e.Data);
                        }

                        WriteConsole(e.Data);
                    };

                    process.ErrorDataReceived += (s, e) =>
                    {
                        if (e.Data == null)
                            return;

                        lock (output)
                        {
                            output.AppendLine(e.Data);
                        }

                        WriteConsole(e.Data);
                    };

                    process.Start();
                    process.BeginOutputReadLine();
                    process.BeginErrorReadLine();
                    await Task.Run(() => process.WaitForExit());
                    process.WaitForExit();
                    string result;
                    
                    lock (output)
                    {
                        result = output.ToString();
                    }

                    return (process.ExitCode, result);
                }
            }
            catch
            {
                return (-1, "");
            }
        }

        private async Task<int> GetBootImageIndex(string bootWim)
        {
            var result = await RunCommand("dism.exe", $"/Get-WimInfo /WimFile:\"{bootWim}\"");

            if (result.ExitCode != 0)
                return -1;

            string[] blocks = Regex.Split(result.Output, @"(?=Index\s*:\s*\d+)", RegexOptions.IgnoreCase);

            foreach (string block in blocks)
            {
                Match indexMatch = Regex.Match(block, @"Index\s*:\s*(\d+)", RegexOptions.IgnoreCase);

                if (!indexMatch.Success)
                    continue;

                if (block.IndexOf("Microsoft Windows Setup", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return int.Parse(indexMatch.Groups[1].Value);
                }
            }

            return -1;
        }

        private async void MountBoot_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy || _isMounted)
                return;

            _isBusy = true;
            btnMountBoot.IsEnabled = false;
            btnUnmountBoot.IsEnabled = false;
            btnAddBypass.IsEnabled = false;
            btnClose.IsEnabled = false;
            bool mounted = false;

            try
            {
                string isoPath = wcwAppState.ExtractIsoPath;

                if (string.IsNullOrWhiteSpace(isoPath))
                    return;

                string bootWim = Path.Combine(isoPath, "sources", "boot.wim");

                if (!File.Exists(bootWim))
                    return;

                int imageIndex = await GetBootImageIndex(bootWim);

                if (imageIndex < 0)
                    return;

                Directory.CreateDirectory(MountPath);

                var result = await RunCommand("dism.exe", $"/Mount-Image /ImageFile:\"{bootWim}\" " + $"/Index:{imageIndex} " + $"/MountDir:\"{MountPath}\"");

                if (result.ExitCode != 0)
                    return;

                mounted = true;
                _isMounted = true;

                wcwAppState.HasBootContent = true;
                wcwAppState.BootIndex = imageIndex;
                wcwAppState.BootValidationResult = WimValidationResult.Ready;
            }

            finally
            {
                _isBusy = false;

                if (mounted)
                {
                    btnCheckBypass.IsEnabled = true;
                    btnMountBoot.IsEnabled = false;
                    btnUnmountBoot.IsEnabled = true;
                    btnAddBypass.IsEnabled = true;
                    btnClose.IsEnabled = false;
                }

                else
                {
                    btnMountBoot.IsEnabled = true;
                    btnUnmountBoot.IsEnabled = false;
                    btnAddBypass.IsEnabled = false;
                    btnClose.IsEnabled = true;
                }
            }
        }

        private async void UnmountBoot_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy || !_isMounted)
                return;

            _isBusy = true;
            btnCheckBypass.IsEnabled = false;
            btnMountBoot.IsEnabled = false;
            btnUnmountBoot.IsEnabled = false;
            btnAddBypass.IsEnabled = false;
            btnClose.IsEnabled = false;

            bool unmounted = false;

            try
            {
                var result = await RunCommand("dism.exe", $"/Unmount-Image /MountDir:\"{MountPath}\" /Commit");

                if (result.ExitCode != 0)
                    return;


                unmounted = true;
                _isMounted = false;

                try
                {
                    lock (_logLock)
                    {
                        if (File.Exists(LogPath))
                            File.Delete(LogPath);
                    }
                }
                catch (Exception ex)
                {
                    WriteConsole(RES["Text_TpmJurnal"] as string + ex.Message);
                }

                _hasProgressLine = false;
                wcwAppState.HasBootContent = false;
                wcwAppState.BootIndex = -1;
                wcwAppState.BootValidationResult = WimValidationResult.None;
            }

            finally
            {
                _isBusy = false;

                if (unmounted)
                {
                    btnMountBoot.IsEnabled = true;
                    btnUnmountBoot.IsEnabled = false;
                    btnAddBypass.IsEnabled = false;
                    btnClose.IsEnabled = true;
                }

                else
                {
                    btnMountBoot.IsEnabled = false;
                    btnUnmountBoot.IsEnabled = true;
                    btnAddBypass.IsEnabled = true;
                    btnClose.IsEnabled = false;
                }
            }
        }

        private async void AddBypass_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy || !_isMounted)
                return;

            _isBusy = true;
            btnMountBoot.IsEnabled = false;
            btnUnmountBoot.IsEnabled = false;
            btnAddBypass.IsEnabled = false;
            btnClose.IsEnabled = false;

            bool registryLoaded = false;

            try
            {
                string systemHive = Path.Combine(MountPath, "Windows", "System32", "Config", "SYSTEM");

                if (!File.Exists(systemHive))
                    return;

                var loadResult = await RunCommand("reg.exe", $"load HKLM\\WIM \"{systemHive}\"");

                if (loadResult.ExitCode != 0)
                    return;

                registryLoaded = true;

                var keyResult = await RunCommand("reg.exe", @"add HKLM\WIM\Setup\LabConfig /f");

                if (keyResult.ExitCode != 0)
                    return;

                string[] bypassValues =
                {
                    "BypassTPMCheck",
                    "BypassSecureBootCheck",
                    "BypassRAMCheck",
                    "BypassCPUCheck",
                    "BypassStorageCheck"
                };

                foreach (string value in bypassValues)
                {
                    var result = await RunCommand("reg.exe", $@"add HKLM\WIM\Setup\LabConfig /v {value} /t REG_DWORD /d 1 /f");

                    if (result.ExitCode != 0)
                        break;
                }
            }

            finally
            {
                if (registryLoaded)
                {
                    await RunCommand("reg.exe", @"unload HKLM\WIM");
                }

                _isBusy = false;
                btnMountBoot.IsEnabled = false;
                btnUnmountBoot.IsEnabled = true;
                btnAddBypass.IsEnabled = true;
                btnClose.IsEnabled = false;
            }
        }

        private async void CheckBypass_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy || !_isMounted)
                return;

            _isBusy = true;
            btnCheckBypass.IsEnabled = false;
            btnMountBoot.IsEnabled = false;
            btnUnmountBoot.IsEnabled = false;
            btnAddBypass.IsEnabled = false;
            btnClose.IsEnabled = false;
            bool registryLoaded = false;

            try
            {
                string systemHive = Path.Combine(MountPath, "Windows", "System32", "Config", "SYSTEM");

                if (!File.Exists(systemHive))
                    return;

                var loadResult = await RunCommand("reg.exe", $"load HKLM\\WIM \"{systemHive}\"");

                if (loadResult.ExitCode != 0)
                    return;

                registryLoaded = true;

                string[] values =
                {
                    "BypassTPMCheck",
                    "BypassSecureBootCheck",
                    "BypassRAMCheck",
                    "BypassCPUCheck",
                    "BypassStorageCheck"
                };

                foreach (string value in values)
                {
                    var result = await RunCommand("reg.exe", $@"query HKLM\WIM\Setup\LabConfig /v {value}");
                }
            }

            finally
            {
                if (registryLoaded)
                    await RunCommand("reg.exe", @"unload HKLM\WIM");

                _isBusy = false;
                btnCheckBypass.IsEnabled = true;
                btnMountBoot.IsEnabled = false;
                btnUnmountBoot.IsEnabled = true;
                btnAddBypass.IsEnabled = true;
                btnClose.IsEnabled = false;
            }
        }

        private void Minimize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void Maximize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState == WindowState.Maximized
                ? WindowState.Normal
                : WindowState.Maximized;
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy || _isMounted)
                return;

            Close();
        }

        private void Border_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                DragMove();
        }
    }
}
