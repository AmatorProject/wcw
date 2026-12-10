using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WindowsCostumizeWizard.MW_Element.UC_Advansed.Models;
using WindowsCostumizeWizard.Windowinfo;
using static System.Net.Mime.MediaTypeNames;

namespace WindowsCostumizeWizard.MW_Element.UC_Advansed
{
    public partial class W_CreateWim : Window
    {
        private int dismProgressLineStart = -1;
        private ResourceDictionary RES => System.Windows.Application.Current.Resources;
        private WindowsSystemModel selectedSystem;
        public string txtInstruction { set; get; }

        public W_CreateWim(string text = "")
        {
            InitializeComponent();
            txtInstructionBat.Text = (RES["Text_InstructionBat"] as string).Replace("\\n", "\n");
            DataContext = this;
            ContentRendered += W_CreateWim_ContentRendered;
            string wimlibPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wimlib", "wimlib-imagex.exe");

            if (File.Exists(wimlibPath))
            {
                tiWimlib.IsEnabled = true;
                tiWimlib.Opacity = 1.0;
            }
        }

        private async void W_CreateWim_ContentRendered(object sender, EventArgs e)
        {
            ContentRendered -= W_CreateWim_ContentRendered;

            await LoadDisksAsync();
        }

        private async Task LoadDisksAsync()
        {
            WindowProgressBlock progress = new WindowProgressBlock(RES["Text_BlockWindowDisk"] as string)
            {
                Owner = this,
                WindowStartupLocation = WindowStartupLocation.CenterOwner
            };

            bool showNoCreateWim = false;

            progress.Loaded += async (s, e) =>
            {
                try
                {
                    var result = await Task.Run(() =>
                    {
                        var systems = WindowsSystemManager.GetSystemDrives();
                        var disks = DriveManager.GetDrives();

                        foreach (DriveInfoModel disk in disks)
                            disk.CanSelect = false;

                        return new
                        {
                            Systems = systems,
                            Disks = disks
                        };
                    });

                    SystemDisсList.ItemsSource = result.Systems;
                    DisсList.ItemsSource = result.Disks;

                    LoadDrives();

                    WindowsSystemModel localSystem = result.Systems.FirstOrDefault(x => x.IsLocalSystem);

                    if (localSystem != null)
                        localSystem.CanSelect = tiWimlib.IsSelected;

                    showNoCreateWim = result.Disks.Count <= 1;
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, RES["Text_ErrorLoadingDisk"] as string, MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    progress.Close();
                }
            };

            progress.ShowDialog();

            if (showNoCreateWim)
            {
                W_NoCreateWim window = new W_NoCreateWim(RES["Text_InfoNoSeparateVolume"] as string)
                {
                    Owner = this,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner
                };

                window.ShowDialog();
            }
        }

        private void UpdateListViewState()
        {
            bool canSelect = !tiWinRE.IsSelected;
            SystemDisсList.IsEnabled = canSelect;
            DisсList.IsEnabled = canSelect;
            SystemDisсList.Opacity = canSelect ? 1.0 : 0.4;
            DisсList.Opacity = canSelect ? 1.0 : 0.4;
        }

        private void TabControl_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!ReferenceEquals(e.Source, sender))
                return;

            UpdateListViewState();

            if (SystemDisсList.ItemsSource == null)
                return;

            foreach (WindowsSystemModel system in SystemDisсList.Items)
            {
                system.IsSelected = false;

                if (system.IsLocalSystem)
                    system.CanSelect = tiWimlib.IsSelected;
            }

            foreach (DriveInfoModel disk in DisсList.Items)
            {
                disk.IsSelected = false;
                disk.CanSelect = false;
            }

            selectedSystem = null;
            IndexName.IsEnabled = false;
            btnCreateWimlib.IsEnabled = false;
            btnCreateDism.IsEnabled = false;
        }

        private void SystemRadioButton_Checked(object sender, RoutedEventArgs e)
        {
            RadioButton radioButton = sender as RadioButton;

            if (radioButton == null)
                return;

            selectedSystem = radioButton.DataContext as WindowsSystemModel;

            if (selectedSystem == null)
                return;

            IndexName.Text = selectedSystem.NameSystem;

            foreach (DriveInfoModel disk in DisсList.Items)
            {
                disk.IsSelected = false;
                disk.CanSelect = disk.DriveLetter != selectedSystem.DriveLetter;
            }

            IndexName.IsEnabled = false;
            btnCreateWimlib.IsEnabled = false;
            btnCreateDism.IsEnabled = false;
        }

        private void TargetRadioButton_Checked(object sender, RoutedEventArgs e)
        {
            if (selectedSystem == null)
                return;

            IndexName.IsEnabled = true;

            if (tiWimlib.IsSelected)
            {
                btnCreateWimlib.IsEnabled = true;
                btnCreateDism.IsEnabled = false;
            }
            else if (tiDism.IsSelected)
            {
                btnCreateDism.IsEnabled = true;
                btnCreateWimlib.IsEnabled = false;
            }
        }

        private async void CreateImageDism_Click(object sender, RoutedEventArgs e)
        {
            WindowsSystemModel source = SystemDisсList.Items
                .Cast<WindowsSystemModel>()
                .FirstOrDefault(x => x.IsSelected);

            DriveInfoModel target = DisсList.Items
                .Cast<DriveInfoModel>()
                .FirstOrDefault(x => x.IsSelected);

            string edition = IndexName.Text.Trim();

            if (string.IsNullOrWhiteSpace(edition))
            {
                MessageBox.Show(RES["Text_ErrorNameEdition"] as string);
                return;
            }

            string sourceDrive = NormalizeDrive(source.DriveLetter);
            string targetDrive = NormalizeDrive(target.DriveLetter);

            string backupRoot = Path.Combine(targetDrive, "Backup Windows Wim (dism)");

            string driveName = sourceDrive.TrimEnd('\\', '/').TrimEnd(':');

            string safeEdition = string.Join("_", edition.Split(Path.GetInvalidFileNameChars()));

            string folderName = driveName + " " + safeEdition + " (" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss") + ")";

            string outputFolder = Path.Combine(backupRoot, folderName);
            string outputFile = Path.Combine(outputFolder, "install.wim");

            W_Confirmation confirmation = new W_Confirmation(sourceDrive, edition, backupRoot);

            confirmation.Owner = this;

            if (confirmation.ShowDialog() != true)
                return;

            string compression = GetDismCompression();

            await CreationDism(sourceDrive, outputFile, edition, compression);
        }

        private string GetDismCompression()
        {
            if (rbDismFast.IsChecked == true)
                return "fast";

            if (rbDismMax.IsChecked == true)
                return "max";

            if (rbDismRecovery.IsChecked == true)
                return "recovery";

            return "max";
        }

        private async Task CreationDism(string sourceDrive, string outputFile, string edition, string compression)
        {
            ElementState(false);

            btnStopDism.IsEnabled = true;
            ConsoleInfoDism.Clear();
            dismProgressLineStart = -1;

            try
            {
                int exitCode = await DismManager.CaptureImageAsync(sourceDrive, outputFile, edition, compression, line => AppendDismOutput(line));
            }
            catch (Exception ex)
            {
                AppendDismOutput(RES["Text_ErrorRuntime"] as string + ex.Message);
            }
            finally
            {
                ElementState(true);
                btnStopDism.IsEnabled = false;
            }
        }

        private void AppendDismOutput(string line)
        {
            Dispatcher.Invoke(() =>
            {
                string trimmed = line.Trim();

                bool isProgress = Regex.IsMatch(trimmed, @"^\[.*\d+(\.\d+)?%.*\]$");

                if (isProgress)
                {
                    if (dismProgressLineStart < 0)
                    {
                        ConsoleInfoDism.AppendText(line);
                        dismProgressLineStart = ConsoleInfoDism.Text.Length - line.Length;
                    }

                    else
                    {
                        ConsoleInfoDism.Select(dismProgressLineStart, ConsoleInfoDism.Text.Length - dismProgressLineStart);

                        ConsoleInfoDism.SelectedText = line;
                    }
                }
                else if (string.IsNullOrWhiteSpace(line) && dismProgressLineStart >= 0)
                {
                    return;
                }
                else
                {
                    if (dismProgressLineStart >= 0)
                    {
                        ConsoleInfoDism.AppendText(Environment.NewLine);
                        dismProgressLineStart = -1;
                    }

                    ConsoleInfoDism.AppendText(line + Environment.NewLine);
                }

                ConsoleInfoDism.ScrollToEnd();
            });
        }

        private void btnStopDism_Click(object sender, RoutedEventArgs e)
        {
            DismManager.StopCapture();
        }

        // Start
        private void LoadDrives()
        {
            cbDrives.Items.Clear();

            // Отримуємо букви дисків, на яких встановлені Windows
            var systemDrives = SystemDisсList.Items
                .Cast<WindowsSystemModel>()
                .Select(x => NormalizeDrive(x.DriveLetter))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (DriveInfo drive in DriveInfo.GetDrives())
            {
                try
                {
                    if (!drive.IsReady)
                        continue;

                    // Пропускаємо диски із встановленою Windows
                    if (systemDrives.Contains(drive.RootDirectory.FullName))
                        continue;

                    string driveName = string.IsNullOrWhiteSpace(drive.VolumeLabel)
                        ? "Локальний диск"
                        : drive.VolumeLabel;

                    string freeSpace = FormatSize(drive.AvailableFreeSpace);

                    cbDrives.Items.Add(new
                    {
                        RootDirectory = drive.RootDirectory.FullName,
                        DisplayName = $"{drive.Name} | {driveName} | {RES["Text_Free"] as string} {freeSpace}"
                    });
                }
                catch
                {
                    // Пропускаємо диски, інформацію про які не вдалося прочитати
                }
            }

            if (cbDrives.Items.Count > 0)
                cbDrives.SelectedIndex = 0;
        }

        private string FormatSize(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };

            double size = bytes;
            int order = 0;

            while (size >= 1024 && order < sizes.Length - 1)
            {
                order++;
                size /= 1024;
            }

            return $"{size:0.##} {sizes[order]}";
        }

        private void CopyFiles_Click(object sender, RoutedEventArgs e)
        {
            if (cbDrives.SelectedValue == null)
                return;

            string destination = cbDrives.SelectedValue.ToString();

            string[] files =
            {
                "bs_ua.bat",
                "bs_en.bat"
            };

            try
            {
                var assembly = GetType().Assembly;
                var resourceNames = assembly.GetManifestResourceNames();

                foreach (string file in files)
                {
                    string resourceName = resourceNames.First(x => x.EndsWith(".Resources." + file, StringComparison.OrdinalIgnoreCase));

                    using (Stream resource = assembly.GetManifestResourceStream(resourceName))
                    {
                        string targetPath = Path.Combine(destination, file);

                        using (FileStream output = new FileStream(targetPath, FileMode.Create, FileAccess.Write))
                        {
                            resource.CopyTo(output);
                        }
                    }
                }

                tbCopyInfo.Text = $"{RES["Text_InfoCopyBat"]} {destination}";
                btnRestartWinRE.IsEnabled = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"{RES["Text_ErrorCopyBat"] as string}\n\n{ex.Message}", RES["Text_ErrorTitle"] as string, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        // End


        private async void CreateImageWimlib_Click(object sender, RoutedEventArgs e)
        {
            WindowsSystemModel source = SystemDisсList.Items
                .Cast<WindowsSystemModel>()
                .FirstOrDefault(x => x.IsSelected);

            DriveInfoModel target = DisсList.Items
                .Cast<DriveInfoModel>()
                .FirstOrDefault(x => x.IsSelected);

            string edition = IndexName.Text.Trim();

            if (string.IsNullOrWhiteSpace(edition))
            {
                MessageBox.Show(RES["Text_ErrorNameEdition"] as string);
                return;
            }

            string sourceDrive = NormalizeDrive(source.DriveLetter);
            string targetDrive = NormalizeDrive(target.DriveLetter);

            string backupRoot = Path.Combine(targetDrive, "Backup Windows Wim (wimlib)");

            string driveName = sourceDrive.TrimEnd('\\', '/').TrimEnd(':');

            string safeEdition = string.Join("_",
                edition.Split(Path.GetInvalidFileNameChars()));

            string folderName = driveName + " " + safeEdition + " (" +
                DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss") + ")";

            string outputFolder = Path.Combine(backupRoot, folderName);
            string outputFile = Path.Combine(outputFolder, "install.wim");

            W_Confirmation confirmation =
                new W_Confirmation(sourceDrive, edition, backupRoot);

            confirmation.Owner = this;

            if (confirmation.ShowDialog() != true)
                return;

            string compression = GetWimlibCompression();

            await CreationWimlib(sourceDrive, outputFile, edition, compression);
        }

        private void StopWimlib_Click(object sender, RoutedEventArgs e)
        {
            WimLibManager.StopCapture();
        }

        private string GetWimlibCompression()
        {
            if (rbWimlibExpress.IsChecked == true)
                return "XPRESS";

            if (rbWimlibLzx.IsChecked == true)
                return "LZX";

            if (rbWimlibLzms.IsChecked == true)
                return "LZMS";

            return "LZX";
        }

        private async Task CreationWimlib(string sourceDrive, string outputFile, string edition, string compression)
        {
            ElementState(false);
            btnStopWimlib.IsEnabled = true;
            ConsoleInfoWimlib.Clear();

            try
            {
                int exitCode = await WimLibManager.CaptureAsync(sourceDrive, outputFile, edition, compression, line =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        ConsoleInfoWimlib.AppendText(line + Environment.NewLine);
                        ConsoleInfoWimlib.ScrollToEnd();
                    });
                });
            }
            catch (Exception ex)
            {
                ConsoleInfoWimlib.AppendText(RES["Text_Error0"] as string + ex.Message + Environment.NewLine);
            }
            finally
            {
                ElementState(true);
                btnStopWimlib.IsEnabled = false;
            }
        }

        private void ElementState(bool enabled)
        {
            btnCreateWimlib.IsEnabled = enabled;
            btnClose.IsEnabled = enabled;
            SystemDisсList.IsEnabled = enabled;
            SystemDisсList.Opacity = enabled ? 1.0 : 0.1;
            DisсList.IsEnabled = enabled;
            DisсList.Opacity = enabled ? 1.0 : 0.1;
            IndexName.IsEnabled = enabled;
            tiWimlib.IsEnabled = enabled;
            tiWimlib.Opacity = enabled ? 1.0 : 0.5;
            tiDism.IsEnabled = enabled;
            tiDism.Opacity = enabled ? 1.0 : 0.5;
            btnCreateDism.IsEnabled = enabled;
        }

        private async Task RestartToWinRE()
        {
            try
            {
                int exitCode = await Task.Run(() =>
                {
                    using (Process process = new Process())
                    {
                        process.StartInfo = new ProcessStartInfo
                        {
                            FileName = "cmd.exe",
                            Arguments = "/c \"reagentc /boottore && shutdown /r /t 0\"",
                            UseShellExecute = true,
                            WindowStyle = ProcessWindowStyle.Normal
                        };

                        process.Start();
                        process.WaitForExit();
                        return process.ExitCode;
                    }
                });

                if (exitCode != 0)
                {
                    WindowProgramInfo window = new WindowProgramInfo
                    {
                        InfoText = RES["Text_InfoWinRE"] as string
                    };

                    window.ShowDialog();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, RES["Text_Error0"] as string, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void RestartWinRE_Click(object sender, RoutedEventArgs e)
        {
            await RestartToWinRE();
        }

        private string NormalizeDrive(string driveLetter)
        {
            string drive = driveLetter.Trim().TrimEnd('\\', '/');

            if (drive.Length == 1)
                drive += ":";

            return drive + "\\";
        }

        private void Border_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                DragMove();
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}