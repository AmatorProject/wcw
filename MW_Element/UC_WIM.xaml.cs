using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using WindowsCostumizeWizard.Windowinfo;
using WindowsCostumizeWizard.WindowInfo;

namespace WindowsCostumizeWizard.MW_Element
{
    public partial class UC_WIM : UserControl, INotifyPropertyChanged
    {
        private ResourceDictionary RES => System.Windows.Application.Current.Resources;
        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string prop) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
        private string _statusText;

        public UC_WIM()
        {
            InitializeComponent();
            DataContext = this;
            txtAddresISO.Text = RES["Text_NoInstallWim"] as string;
            txtStatusProgresWim.Text = RES["Text_NoInstallWim"] as string;
            StatusText = "";
        }
        
        public string StatusText
        {
            get => _statusText;
            set
            {
                _statusText = value;
                OnPropertyChanged(nameof(StatusText));
            }
        }
        
        public void SetIndexWimState(bool enabled)
        {
            cbMountIndexWIM.IsEnabled = enabled;
            cbMountIndexWIM.Opacity = enabled ? 1.0 : 0.5;
            btnMountedWIM.IsEnabled = enabled;            
        }

        private void SetMountedState(bool mounted)
        {
            btnUnmountWimSave.IsEnabled = mounted;
            btnUnmountWimNoSave.IsEnabled = mounted;
        }

        public void LoadWimIndexes()
        {
            string extractPath = Path.Combine(wcwAppState.ExtractIsoPath);
            string wimPath = Path.Combine(extractPath, "sources", "install.wim");
            cbMountIndexWIM.Items.Clear();

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "dism.exe",
                    Arguments = $"/English /Get-WimInfo /WimFile:\"{wimPath}\"",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                };

                using (var proc = Process.Start(psi))
                {
                    string output = proc.StandardOutput.ReadToEnd();
                    proc.WaitForExit();
                    int index = -1;
                    
                    foreach (var line in output.Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        string trimmed = line.Trim();

                        if (trimmed.StartsWith("Index :"))
                            index = int.Parse(trimmed.Substring("Index :".Length).Trim());

                        else if (trimmed.StartsWith("Name :") && index != -1)
                        {
                            string name = trimmed.Substring("Name :".Length).Trim();

                            cbMountIndexWIM.Items.Add(new WimIndexItem
                            {
                                Index = index,
                                Name = name
                            });

                            index = -1;
                        }
                    }
                }

                if (cbMountIndexWIM.Items.Count > 0)
                    cbMountIndexWIM.SelectedIndex = 0;
            }

            catch
            {
                new WindowMessageInfoError(RES["Text_LoadErrorIndex"] as string)
                {
                    WindowStartupLocation = WindowStartupLocation.CenterOwner
                }.Show();
            }
        }

        public async Task RefreshSelectIndex()
        {
            try
            {
                string mountPath = wcwAppState.InstallWimPath;
                bool hasContent = Directory.Exists(mountPath) && Directory.GetDirectories(mountPath).Length > 0;

                if (!hasContent)
                    return;

                bool isValid = await MountedImageValidator.CheckAsync();
                MainWindow mw = Application.Current.MainWindow as MainWindow;

                if (isValid)
                {
                    SetMountedState(true);
                    SetIndexWimState(false);
                    StatusText = "100%";
                    txtStatusProgresWim.Text = StatusText;
                    btnScanImageWindow.IsEnabled = true;
                    btnCleanupImageWindow.IsEnabled = true;
                    btnCII.IsEnabled = false;
                    txtAddresISO.Text = wcwAppState.InstallWimPath;
                    btnOpenInstallWim.IsEnabled = true;

                    if (mw != null)
                    {
                        mw.ActiveButtonOffline(true);
                        mw.ActivateButtonAdv(true);
                        mw.ActivateButtonDI_ISO(false);
                        mw.btnWcwFolder.IsEnabled = false;
                        mw.ActiveOfflineImage();
                    }

                    int mountedIndex = wcwAppState.InstallIndex;

                    if (mountedIndex <= 0)
                        return;

                    for (int i = 0; i < cbMountIndexWIM.Items.Count; i++)
                    {
                        var item = cbMountIndexWIM.Items[i] as WimIndexItem;

                        if (item != null && item.Index == mountedIndex)
                        {
                            cbMountIndexWIM.SelectedIndex = i;
                            break;
                        }
                    }
                }

                else
                {
                    wcwAppState.InstallIndex = -1;
                    SetMountedState(true);
                    SetIndexWimState(false);
                    StatusText = "100%";
                    txtStatusProgresWim.Text = StatusText;
                    btnCII.IsEnabled = false;
                    txtAddresISO.Text = wcwAppState.InstallWimPath;
                    btnOpenInstallWim.IsEnabled = true;

                    if (mw != null)
                    {
                        mw.ActivateButtonDI_ISO(false);
                        mw.btnWcwFolder.IsEnabled = false;
                        mw.ActiveOnlineImage();
                    }

                    var infoWindow = new WindowMessageInfo(RES["Text_ValidInstallWim"] as string)
                    {
                        Owner = Application.Current.MainWindow,
                        WindowStartupLocation = WindowStartupLocation.CenterOwner
                    };

                    infoWindow.Closed += (s, args) =>
                    {
                        Application.Current.MainWindow?.Activate();
                        Application.Current.MainWindow?.Focus();
                    };

                    infoWindow.Show();
                }
            }

            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, RES["Text_ErrorAboutMountedImage"] as string, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OpenMountImage_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(wcwAppState.InstallWimPath))
                return;

            System.Diagnostics.Process.Start("explorer.exe", wcwAppState.InstallWimPath);
        }

        private async void MountIndex_Click(object sender, RoutedEventArgs e)
        {
            if (cbMountIndexWIM.SelectedItem == null)
                return;

            var item = (WimIndexItem)cbMountIndexWIM.SelectedItem;

            var blockMount = new WindowProgressBlock(RES["Text_BlockInstallWim"] as string)
            {
                Owner = Application.Current.MainWindow
            };

            try
            {
                blockMount.Show();
                Window.GetWindow(this).IsEnabled = false;
                string extractPath = wcwAppState.ExtractIsoPath;
                string wimPath = Path.Combine(extractPath, "sources", "install.wim");
                string mountDir = wcwAppState.InstallWimPath;
                string dismCommand = $"dism /English /Mount-Wim /WimFile:\"{wimPath}\" " + $"/index:{item.Index} /MountDir:\"{mountDir}\"";
                bool success = await RunProcessWithProgress("cmd.exe", dismCommand);

                if (!success)
                {
                    StatusText = "Mount failed";
                    txtStatusProgresWim.Text = StatusText;
                    return;
                }

                bool isValid = await SystemRoot.CheckAsync(wimPath, item.Index);

                if (Application.Current.MainWindow is MainWindow mw)
                {
                    if (isValid)
                    {
                        SetMountedState(true);
                        StatusText = "100%";
                        txtStatusProgresWim.Text = StatusText;
                        btnScanImageWindow.IsEnabled = true;
                        btnCleanupImageWindow.IsEnabled = true;
                        SetIndexWimState(false);
                        txtAddresISO.Text = wcwAppState.InstallWimPath;
                        btnOpenInstallWim.IsEnabled = true;
                        btnCII.IsEnabled = false;

                        mw.ActiveButtonOffline(true);
                        mw.ActiveOfflineImage();
                        mw.ActivateButtonAdv(true);
                        mw.ActivateButtonDI_ISO(false);
                        mw.btnWcwFolder.IsEnabled = false;
                    }

                    else
                    {
                        SetMountedState(true);
                        StatusText = "100%";
                        txtStatusProgresWim.Text = StatusText;
                        SetIndexWimState(false);
                        txtAddresISO.Text = wcwAppState.InstallWimPath;
                        btnOpenInstallWim.IsEnabled = true;
                        btnCII.IsEnabled = false;
                        mw.ActivateButtonDI_ISO(false);

                        var infoWindow = new WindowMessageInfo(RES["Text_ValidInstallWim"] as string)
                        {
                            Owner = Application.Current.MainWindow,
                            WindowStartupLocation = WindowStartupLocation.CenterOwner
                        };

                        infoWindow.Closed += (s, args) =>
                        {
                            Application.Current.MainWindow?.Activate();
                            Application.Current.MainWindow?.Focus();
                        };

                        infoWindow.Show();
                    }
                }
            }
            finally
            {
                blockMount.Close();
                Window.GetWindow(this).IsEnabled = true;
            }
        }

        private async Task<bool> RunProcessWithProgress(string exe, string args)
        {
            var tcs = new TaskCompletionSource<bool>();

            var psi = new ProcessStartInfo
            {
                FileName = exe,
                Arguments = "/c " + args,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            var process = new Process
            {
                StartInfo = psi
            };

            var fullOutput = new StringBuilder();

            process.OutputDataReceived += (s, e) =>
            {
                if (!string.IsNullOrWhiteSpace(e.Data))
                {
                    fullOutput.AppendLine(e.Data);
                    ParseProgress(e.Data);
                }
            };

            process.ErrorDataReceived += (s, e) =>
            {
                if (!string.IsNullOrWhiteSpace(e.Data))
                    fullOutput.AppendLine(e.Data);
            };

            try
            {
                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();

                await Task.Run(() => process.WaitForExit());

                bool success = process.ExitCode == 0;

                string[] lines = fullOutput.ToString()
                    .Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries);

                var filtered = new StringBuilder();

                foreach (string line in lines)
                {
                    string trimmed = line.Trim();

                    if (trimmed.Contains("[") && trimmed.Contains("]"))
                        continue;

                    if (trimmed.StartsWith("Error:") ||
                        (!trimmed.StartsWith("Deployment") &&
                         !trimmed.StartsWith("Microsoft") &&
                         !trimmed.StartsWith("Version:") &&
                         !trimmed.StartsWith("C:\\") &&
                         !string.IsNullOrWhiteSpace(trimmed)))
                    {
                        filtered.AppendLine(trimmed);
                    }
                }

                string endMessage = filtered.Length == 0
                    ? "The operation completed successfully."
                    : filtered.ToString().Trim();

                Application.Current.Dispatcher.Invoke(() =>
                {
                    var winEnd = new W_WindowEndMount
                    {
                        Owner = Application.Current.MainWindow,
                        InfoEndMount = endMessage,
                        Topmost = false,
                        ShowInTaskbar = false
                    };

                    winEnd.Show();
                    Application.Current.MainWindow.Activate();
                });

                process.Dispose();
                return success;
            }
            catch
            {
                return false;
            }
        }

        private void ParseProgress(string line)
        {
            var match = Regex.Match(line, @"(\d+(\.\d+)?)%");

            if (match.Success)
            {
                string percent = match.Groups[1].Value;

                Dispatcher.Invoke(() =>
                {
                    StatusText = $"Прогрес {percent}%...";
                    txtStatusProgresWim.Text = StatusText;
                });
            }
        }

        private void UnmountSave_Click(object sender, RoutedEventArgs e) => UnmountWim(true);

        private void UnmountNoSave_Click(object sender, RoutedEventArgs e) => UnmountWim(false);

        private async void UnmountWim(bool save)
        {
            var blockMount = new WindowProgressBlock(RES["Text_BlockUnmountWim"] as string)
            {
                Owner = Application.Current.MainWindow
            };

            try
            {
                blockMount.Show();
                Window.GetWindow(this).IsEnabled = false;
                string mountDir = wcwAppState.InstallWimPath;
                string arg = save ? "/Commit" : "/Discard";
                string cmdArgs = $"dism /English /Unmount-Wim /MountDir:\"{mountDir}\" {arg}";
                bool success = await RunProcessWithProgress("cmd.exe", cmdArgs);

                if (success)
                {
                    try
                    {
                        string tempAdiPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "temp_adi.txt");

                        if (File.Exists(tempAdiPath))
                        {
                            File.SetAttributes(tempAdiPath, FileAttributes.Normal);
                            File.Delete(tempAdiPath);
                        }
                    }
                    catch
                    {
                    }

                    SetMountedState(false);
                    btnScanImageWindow.IsEnabled = false;
                    btnCleanupImageWindow.IsEnabled = false;
                    StatusText = save ? RES["Text_UnmountDiscard"] as string : RES["Text_UnmountCommit"] as string;
                    btnOpenInstallWim.IsEnabled = false;
                    txtAddresISO.Text = RES["Text_NoInstallWim"] as string;

                    if (Application.Current.MainWindow is MainWindow mw)
                    {
                        mw.ActiveButtonOffline(false);
                        mw.ActiveOnlineImage();
                        mw.ActivateButtonAdv(false);
                        mw.CheckStatusIsoState();
                        mw.btnWcwFolder.IsEnabled = true;
                    }
                }

                else
                {
                    StatusText = "Unmount failed";
                }
            }
            finally
            {
                txtStatusProgresWim.Text = StatusText;
                blockMount.Close();
                Window.GetWindow(this).IsEnabled = true;

                if (Application.Current.MainWindow is MainWindow mw)
                {
                    mw.EnableFeaturesNetFx3();
                }
            }
        }

        private async void Cleanup_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(wcwAppState.InstallWimPath) || !Directory.Exists(wcwAppState.InstallWimPath))
            {
                MessageBox.Show(RES["TextErrorInstallWIM"] as string);
                return;
            }

            var block = new WindowProgressBlock(RES["Text_Cleanup"] as string)
            {
                Owner = Application.Current.MainWindow
            };
            block.Show();

            string args = $"/English /Cleanup-Image /Image:\"{wcwAppState.InstallWimPath}\" /StartComponentCleanup";
            bool success = await RunProcessWithProgress("dism.exe", args);
            StatusText = success ? RES["Text_СComplete"] as string : RES["Text_CFailed"] as string;
            txtStatusProgresWim.Text = StatusText;
            block.Close();
        }

        private void ScanImageWindow_Click(object sender, RoutedEventArgs e)
        {
            var win = new W_WindowScanImage
            {
                Owner = Application.Current.MainWindow
            };

            win.ShowDialog();
        }

        public void SetOscdimgState(bool enabled)
        {
            TextStatusOscdimg.Text = enabled
                ? "oscdimg ✔️"
                : "oscdimg ❌";
        }

        private void CreateImageIso_Click(object sender, RoutedEventArgs e)
        {
            var wcii = new W_CreateImageIso
            {
                Owner = Window.GetWindow(this)
            };

            wcii.ShowDialog();
        }

        private void AllInfoOscdimg_Click(object sender, RoutedEventArgs e)
        {
            string text = RES["Text_AllInfoOscdimg"] as string;
            var infoWindow = new WindowMessageInfo(text);
            infoWindow.Owner = Window.GetWindow(this);
            infoWindow.ShowDialog();
        }
    }
}