
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using WindowsCostumizeWizard.MW_Element.FolderEx;
using WindowsCostumizeWizard.MW_Element.UC_FPA_Element;
using WindowsCostumizeWizard.Windowinfo;

namespace WindowsCostumizeWizard
{
    public partial class App : Application
    {
        private static Mutex _appMutex;
        public static AppConfig Config { get; private set; }
        private ResourceDictionary RES => System.Windows.Application.Current.Resources;

        protected override void OnStartup(StartupEventArgs e)
        {
            bool createdNew;

            _appMutex = new Mutex(true, "WindowsCostumizeWizard_Main", out createdNew);

            if (!createdNew)
            {
                MessageBox.Show(RES["Text_NoCopyStartProgram"] as string, RES["NameWCW"] as string, MessageBoxButton.OK, MessageBoxImage.Information);
                _appMutex.Dispose();
                _appMutex = null;
                Shutdown();
                return;
            }

            base.OnStartup(e);
            EnsureInternalResources();
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            
            // ===== Видалення temp_ad?.txt =====
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string[] tempFiles =
                {
                    Path.Combine(baseDir, "temp_ads.txt"),
                    Path.Combine(baseDir, "temp_adi.txt")
                };

                foreach (string filePath in tempFiles)
                {
                    if (File.Exists(filePath))
                    {
                        File.SetAttributes(filePath, FileAttributes.Normal);
                        File.Delete(filePath);
                    }
                }
            }

            catch
            {
            }

            Config = AppConfig.Load();
            Config.ScreenWidth = SystemParameters.PrimaryScreenWidth;
            Config.ScreenHeight = SystemParameters.PrimaryScreenHeight;
            Config.Save();

            string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "oscdimg");

            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            DetectOscdimg();
            string wimlibDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wimlib");
            Directory.CreateDirectory(wimlibDir);
            string wimlibPath = Path.Combine(wimlibDir, "wimlib-imagex.exe");

            if (Config.HasWimlib == true && File.Exists(wimlibPath))
            {
                wcwAppState.WimlibExists = true;
            }

            else
            {
                wcwAppState.WimlibExists = File.Exists(wimlibPath);
                Config.HasWimlib = wcwAppState.WimlibExists;
                Config.Save();
            }

            ApplyLanguage(Config.Language);
            ApplyTheme(Config.Theme);

            if (IsWcwUpdateRunning())
            {
                MessageBox.Show(RES["Text_UpdateProgramRunning"] as string, RES["Text_WcwUpdate"] as string, MessageBoxButton.OK, MessageBoxImage.Warning);
                Shutdown();
                return;
            }

            bool needSelectFolder = string.IsNullOrEmpty(Config.WorkDirectory) || !Directory.Exists(Config.WorkDirectory);

            if (needSelectFolder)
            {
                new WindowLocationInfo().ShowDialog();

                if (!SelectAndInitWorkDirectory(isStartup: true))
                    return;
            }

            // WcwDirectoryResult directoryResult = CreateWcwDirectoryStructure(Config.WorkDirectory);
            // WcwDirectoryResult directoryResult = RefreshWcwState();
            // bool hasContent = Directory.EnumerateFileSystemEntries(wcwAppState.InstallWimPath).Any();
            // bool hasBootContent = Directory.EnumerateFileSystemEntries(wcwAppState.BootWimPath).Any();
            // wcwAppState.IsWimMounted = !hasContent;

            string basePath = Directory.GetParent(Config.WorkDirectory).FullName;
            WcwDirectoryResult directoryResult = CreateWcwDirectoryStructure(basePath);
            bool hasContent = Directory.EnumerateFileSystemEntries(wcwAppState.InstallWimPath).Any();
            bool hasBootContent = Directory.EnumerateFileSystemEntries(wcwAppState.BootWimPath).Any();
            wcwAppState.IsWimMounted = !hasContent;

            if (hasContent && hasBootContent)
            {
                var infoWindow = new WindowMessageInfoError(RES["Text_DataInfo"] as string);
                infoWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                infoWindow.ShowDialog();
                string exePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "MountValidation.exe");

                if (File.Exists(exePath))
                {
                    Process.Start(exePath);
                }

                else
                {
                    var errorWindow = new WindowMessageInfoError(RES["Text_NotMV"] as string);
                    errorWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                    errorWindow.ShowDialog();
                }

                Shutdown();
                return;
            }

            if (hasContent)
            {
                wcwAppState.InstallValidationResult = WimMountValidator.Validate(WimImageType.Install, out int installIndex);
                wcwAppState.InstallIndex = wcwAppState.InstallValidationResult == WimValidationResult.Ready
                        ? installIndex
                        : -1;

                if (!HandleValidationResult(wcwAppState.InstallValidationResult, true))
                    return;
            }

            if (hasBootContent)
            {
                wcwAppState.BootValidationResult = WimMountValidator.Validate(WimImageType.Boot, out int bootIndex);
                wcwAppState.BootIndex = wcwAppState.BootValidationResult == WimValidationResult.Ready
                        ? bootIndex
                        : -1;

                if (!HandleValidationResult(wcwAppState.BootValidationResult, false))
                    return;
            }

            wcwAppState.Mode = hasContent ? "Offline" : "Online";

            if (CheckMountedIso(out string isoPath))
                wcwAppState.MountedIsoPath = isoPath;
            else
                wcwAppState.MountedIsoPath = null;
            
            ShutdownMode = ShutdownMode.OnLastWindowClose;
            var mainWindow = new MainWindow();
            MainWindow = mainWindow;
            mainWindow.Show();
        }

        public WcwDirectoryResult RefreshWcwState()
        {
            Config.Save();
            string basePath = Directory.GetParent(Config.WorkDirectory).FullName;
            WcwDirectoryResult directoryResult = CreateWcwDirectoryStructure(basePath);
            bool hasContent = Directory.EnumerateFileSystemEntries(wcwAppState.InstallWimPath).Any();
            bool hasBootContent = Directory.EnumerateFileSystemEntries(wcwAppState.BootWimPath).Any();
            wcwAppState.IsWimMounted = !hasContent;

            if (hasContent)
            {
                wcwAppState.InstallValidationResult = WimMountValidator.Validate(WimImageType.Install, out int installIndex);
                wcwAppState.InstallIndex = wcwAppState.InstallValidationResult == WimValidationResult.Ready
                        ? installIndex
                        : -1;

                if (!HandleValidationResult(wcwAppState.InstallValidationResult, true))
                    return directoryResult;
            }

            else
            {
                wcwAppState.InstallIndex = -1;
            }

            if (hasBootContent)
            {
                wcwAppState.BootValidationResult = WimMountValidator.Validate(WimImageType.Boot, out int bootIndex);
                wcwAppState.BootIndex = wcwAppState.BootValidationResult == WimValidationResult.Ready
                        ? bootIndex
                        : -1;

                if (!HandleValidationResult(wcwAppState.BootValidationResult, false))
                    return directoryResult;
            }

            else
            {
                wcwAppState.BootIndex = -1;
            }

            wcwAppState.Mode = hasContent ? "Offline" : "Online";

            return directoryResult;
        }

        private WcwDirectoryResult CreateWcwDirectoryStructure(string basePath)
        {
            wcwAppState.WorkDirectory = Path.Combine(basePath, "WCW");
            wcwAppState.InstallWimPath = Path.Combine(wcwAppState.WorkDirectory, "InstallWIM");
            wcwAppState.ExtractIsoPath = Path.Combine(wcwAppState.WorkDirectory, "ExtractISO");
            wcwAppState.BootWimPath = Path.Combine(wcwAppState.WorkDirectory, "BootWIM");

            var result = new WcwDirectoryResult
            {
                InstallWimCreated = !Directory.Exists(wcwAppState.InstallWimPath),
                ExtractIsoCreated = !Directory.Exists(wcwAppState.ExtractIsoPath),
                BootWimCreated = !Directory.Exists(wcwAppState.BootWimPath)
            };

            Directory.CreateDirectory(wcwAppState.WorkDirectory);
            Directory.CreateDirectory(wcwAppState.InstallWimPath);
            Directory.CreateDirectory(wcwAppState.ExtractIsoPath);
            Directory.CreateDirectory(wcwAppState.BootWimPath);
            var mainWindow = Application.Current.MainWindow as MainWindow;
            if (mainWindow != null)
                mainWindow.txtAddresFolder.Text = wcwAppState.WorkDirectory;
            return result;
        }
        public class WcwDirectoryResult
        {
            public bool InstallWimCreated { get; set; }
            public bool ExtractIsoCreated { get; set; }
            public bool BootWimCreated { get; set; }
        }

        public bool SelectAndInitWorkDirectory(bool isStartup)
        {
            string basePath = SelectWorkFolder();

            if (string.IsNullOrEmpty(basePath))
            {
                if (isStartup)
                    Shutdown();
                return false;
            }

            Config.WorkDirectory = Path.Combine(basePath, "WCW");
            Config.Save();
            return true;
        }

        private string SelectWorkFolder()
        {
            var explorer = new W_ExplorerWCW(40)
            {
                WindowStartupLocation = WindowStartupLocation.CenterScreen
            };

            bool? result = explorer.ShowDialog();

            if (result == true)
                return explorer.SelectedPath;
            return null;
        }

        private bool HandleValidationResult(WimValidationResult result, bool isInstall)
        {
            if (result == WimValidationResult.NotMounted)
            {
                var errorWindow = new WindowMessageInfoError(RES["txt_NoVerified"] as string);
                errorWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                errorWindow.ShowDialog();
                StartMountValidation();
                Shutdown();
                return false;
            }

            string infoText;
            infoText = isInstall
                ? RES["txt_ImageInstall"] as string
                : RES["txt_ImageBoot"] as string;

            WindowInfoFolderWim infoWindow = new WindowInfoFolderWim(infoText, result);
            bool? dialogResult = infoWindow.ShowDialog();

            if (infoWindow.RepairRequested)
            {
                StartMountValidation();
                Shutdown();
                return false;
            }

            if (dialogResult != true)
            {
                Shutdown();
                return false;
            }

            return true;
        }

        private void StartMountValidation()
        {
            string repairPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "MountValidation.exe");

            if (File.Exists(repairPath))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = repairPath,
                    UseShellExecute = true
                });
            }
            else
            {
                MessageBox.Show("Не знайдено MountValidation.exe.", "WCW", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void EnsureInternalResources()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            ExtractResourceIfMissing("WindowsCostumizeWizard.Resources.features.json", Path.Combine(baseDir, "features.json"));
            ExtractResourceIfMissing("WindowsCostumizeWizard.Resources.MountValidation.exe", Path.Combine(baseDir, "MountValidation.exe"));
            ExtractResourceIfMissing("WindowsCostumizeWizard.Resources.wcw_update.exe", Path.Combine(baseDir, "wcw_update.exe"));
        }

        private void ExtractResourceIfMissing(string resourceName, string outputPath)
        {
            try
            {
                if (File.Exists(outputPath))
                    return;

                Assembly assembly = Assembly.GetExecutingAssembly();
                using (Stream resourceStream = assembly.GetManifestResourceStream(resourceName))
                {
                    if (resourceStream == null)
                        return;

                    using (FileStream fileStream = new FileStream(outputPath, FileMode.Create, FileAccess.Write))
                    {
                        resourceStream.CopyTo(fileStream);
                    }
                }
            }
            catch
            {
            }
        }

        private void DetectOscdimg()
        {
            string sysPath = @"C:\Program Files (x86)\Windows Kits\10\Assessment and Deployment Kit\Deployment Tools\x86\Oscdimg\oscdimg.exe";
            string progPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "oscdimg", "oscdimg.exe");
            wcwAppState.OscdimgSysPath = false;
            wcwAppState.OscdimgProgPath = false;

            if (File.Exists(sysPath))
            {
                wcwAppState.OscdimgSysPath = true;
                Config.OscdimgPath = true;
                Config.OscdimgExePath = sysPath;
                Config.Save();
                return;
            }

            if (File.Exists(progPath))
            {
                wcwAppState.OscdimgProgPath = true;
                Config.OscdimgPath = true;
                Config.OscdimgExePath = progPath;
                Config.Save();
                return;
            }

            Config.OscdimgPath = false;
            Config.OscdimgExePath = null;
            Config.Save();
        }

        public bool CheckMountedIso(out string isoPath)
        {
            isoPath = null;
            var drive = DriveInfo.GetDrives()
                .FirstOrDefault(d => d.DriveType == DriveType.CDRom && d.IsReady);

            if (drive == null)
                return false;

            isoPath = drive.RootDirectory.FullName;
            return true;
        }

        public void ApplyLanguage(string lang)
        {
            var dict = new ResourceDictionary
            {
                Source = new Uri($"Languages/Language_{lang}.xaml", UriKind.Relative)
            };

            var merged = Resources.MergedDictionaries;
            for (int i = merged.Count - 1; i >= 0; i--)
                if (merged[i].Source?.OriginalString.Contains("Languages/") == true)
                    merged.RemoveAt(i);

            merged.Add(dict);
        }

        public void ApplyTheme(string theme)
        {
            var dict = new ResourceDictionary
            {
                Source = new Uri($"Themes/{theme}.xaml", UriKind.Relative)
            };

            var merged = Resources.MergedDictionaries;
            for (int i = merged.Count - 1; i >= 0; i--)
                if (merged[i].Source?.OriginalString.Contains("Themes/") == true)
                    merged.RemoveAt(i);

            merged.Add(dict);
        }

        public void UpdateConfig(string lang, string theme)
        {
            Config.Language = lang;
            Config.Theme = theme;
            Config.Save();
            ApplyLanguage(lang);
            ApplyTheme(theme);
        }

        private bool IsWcwUpdateRunning()
        {
            try
            {
                using (Mutex mutex = Mutex.OpenExisting("wcwUpdate_Main"))
                {
                    return true;
                }
            }

            catch (WaitHandleCannotBeOpenedException)
            {
                return false;
            }

            catch (UnauthorizedAccessException)
            {
                return true;
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            if (_appMutex != null)
            {
                _appMutex.Dispose();
                _appMutex = null;
            }

            base.OnExit(e);
        }
    }
}