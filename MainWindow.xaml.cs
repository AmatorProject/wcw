using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using WindowsCostumizeWizard.MW_Element;
using WindowsCostumizeWizard.MW_Element.UC_FPA_Element;
using WindowsCostumizeWizard.WindowInfo;
using static WindowsCostumizeWizard.App;

namespace WindowsCostumizeWizard
{
    public partial class MainWindow : Window
    {
        private bool _isClosing = false;
        private bool _notWimEsdFile = false;
        private bool _detectEsdMessageShown = false;
        private ResourceDictionary RES => System.Windows.Application.Current.Resources;
        private HwndSource _hwndSource;
        private bool _wasDeactivatedByExternalApp;
        private bool _isRefreshingWcw;

        public MainWindow()
        {
            InitializeComponent();
            var config = App.Config;
            MaxHeight = config.ScreenHeight;
            CheckAdminRights();
            uc_iso.SetIsoUiStateA(!string.IsNullOrEmpty(wcwAppState.MountedIsoPath));
            CheckWimlibOscdimgState();
            CheckStatusIsoState();
            Loaded += MainWindow_Loaded;
            SourceInitialized += MainWindow_SourceInitialized;
        }

        private const int WM_ACTIVATEAPP = 0x001C;

        private void MainWindow_SourceInitialized(object sender, EventArgs e)
        {
            _hwndSource = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
            _hwndSource?.AddHook(WndProc);
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_ACTIVATEAPP)
            {
                if (wParam == IntPtr.Zero)
                {
                    _wasDeactivatedByExternalApp = true;
                }

                else if (_wasDeactivatedByExternalApp)
                {
                    _wasDeactivatedByExternalApp = false;
                    Dispatcher.BeginInvoke(new Action(async () =>
                    {
                        if (_isRefreshingWcw)
                            return;

                        _isRefreshingWcw = true;

                        try
                        {
                            Window_Activated(this, EventArgs.Empty);
                        }

                        finally
                        {
                            _isRefreshingWcw = false;
                        }
                    }));
                }
            }

            return IntPtr.Zero;
        }

        protected override void OnClosed(EventArgs e)
        {
            _hwndSource?.RemoveHook(WndProc);
            _hwndSource = null;
            base.OnClosed(e);
        }

        private async void Window_Activated(object sender, EventArgs e)
        {
            WcwDirectoryResult result = ((App)Application.Current).RefreshWcwState();
            CheckStatusIsoState();
            await uc_AllFPA.RestartFPAAsync();
        }

        private void Window_Deactivated(object sender, EventArgs e)
        {
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            CheckUpdates();
            InitializeFpaMode();
            await uc_AllFPA.InitializeFPA();
            txtAddresFolder.Text = wcwAppState.WorkDirectory;
        }

        private void InitializeFpaMode()
        {
            switch (wcwAppState.Mode)
            {
                case "Online":
                    ActiveOnlineImage();
                    break;

                case "Offline":
                    ActiveOffImage();
                    break;
            }
        }

        public void ActiveOfflineImage()
        {
            uc_AllFPA.Offline();
        }

        public void ActiveOnlineImage()
        {
            uc_AllFPA.Online();
        }

        private async void ActiveOffImage()
        {
            await uc_wim.RefreshSelectIndex();
        }
        
        public void CheckUpdates()
        {
            AppConfig config = AppConfig.Load();

            if (!config.WindowUpdate)
                return;

            new UpdateChecker().CheckUpdates();
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                WindowState = WindowState == WindowState.Maximized
                    ? WindowState.Normal
                    : WindowState.Maximized;
            }
            else
            {
                DragMove();
            }
        }

        private void CheckAdminRights()
        {
            var config = AppConfig.Load();

            if (config.WasRunAsAdmin)
                return;

            new WindowAdministrator().ShowDialog();

            config.WasRunAsAdmin = true;
            config.Save();
        }

        private void WorkDirectory_Click0(object sender, RoutedEventArgs e)
        {
            ((App)Application.Current).SelectAndInitWorkDirectory(isStartup: false);
        }

        private void WorkDirectory_Click(object sender, RoutedEventArgs e)
        {
            App app = (App)Application.Current;

            if (app.SelectAndInitWorkDirectory(isStartup: false))
            {
                app.RefreshWcwState();
                CheckStatusIsoState();
            }
        }

        public void CheckWimlibOscdimgState()
        {
            bool wimlibState = wcwAppState.WimlibExists;
            uc_di.SetWimlibState(wimlibState);
            bool oscdimgState = wcwAppState.OscdimgSysPath || wcwAppState.OscdimgProgPath;
            uc_wim.SetOscdimgState(oscdimgState);
        }

        public void OptWimlibBTN()
        {
            bool state = wcwAppState.WimlibExists;
            uc_di.btnOptimizeImage.IsEnabled = state;
        }

        public void IsoOscdimgBTN()
        {
            bool state = wcwAppState.OscdimgSysPath || wcwAppState.OscdimgProgPath;
            uc_wim.btnCII.IsEnabled = state;
        }

        private void SettingsProgram_Click(object sender, RoutedEventArgs e)
        {
            var settings = new SettingsWCW();
            settings.Owner = this;
            settings.Show();
        }

        private void HelpInfo_Click(object sender, RoutedEventArgs e)
        {
            var infohelp = new W_Help(RES["Text_HelpProgram"] as string);
            infohelp.Owner = this;

            infohelp.Closed += (s, ss) =>
            {
                var main = System.Windows.Application.Current.MainWindow;

                if (main != null)
                {
                    main.Activate();
                    main.Focus();
                }
            };

            infohelp.Show();
        }

        private void AboutInfo_Click(object sender, RoutedEventArgs e)
        {
            var infoabout = new W_About(RES["Text_AboutProgram"] as string);
            infoabout.Owner = this;

            infoabout.Closed += (s, ss) =>
            {
                var main = System.Windows.Application.Current.MainWindow;

                if (main != null)
                {
                    main.Activate();
                    main.Focus();
                }
            };

            infoabout.Show();
        }

        public void ActiveButtonOffline(bool enabled)
        { 
            uc_AllFPA.btnImageWim.IsEnabled = enabled;
        }
        
        public void ActivateButtonDI_ISO(bool disabled)
        {
            uc_di.btnConvertImage.IsEnabled = disabled;
            uc_di.btnOptimizeImage.IsEnabled = disabled;
            uc_di.btnUpdateIndex.IsEnabled = disabled;
            uc_di.SetIndexWimState(disabled);
            uc_iso.btnDeleteIsoCopy.IsEnabled = disabled;
        }

        public void EnableFeaturesNetFx3()
        {
            uc_AllFPA.OnlineNetFx3();
        }

        public void UpdateJurnalText()
        {
            if (uc_AllFPA.MainContentControl.Content is UC_Features ucFeatures)
            {
                ucFeatures.UpdateJournalColors();
            }
        }

        public async Task RefreshFeatures()
        {
            if (uc_AllFPA.MainContentControl.Content is UC_Features ucFeatures)
            {
               await ucFeatures.RefreshFeatures();
            }
        }

        public void RefreshIndexUCWim()
        {
            uc_wim.LoadWimIndexes();
        }

        public void UpdateCopyIsoButtonState()
        {
            bool isIsoMounted = !string.IsNullOrEmpty(wcwAppState.MountedIsoPath);
            string extractPath = Path.Combine(wcwAppState.ExtractIsoPath);
            bool hasExtractIso = Directory.Exists(extractPath) && Directory.EnumerateFileSystemEntries(extractPath).Any();
            uc_iso.btnCopyISO.IsEnabled = isIsoMounted && !hasExtractIso;
        }

        public void WD_UpdateButtonState()
        {
            uc_di.LoadWimIndexes();
            uc_di.SetIndexWimState(false);
            uc_di.btnOptimizeImage.IsEnabled = false;
            uc_di.btnUpdateIndex.IsEnabled = false;
            uc_di.btnDeleteIndex.IsEnabled = false;
            uc_di.btnConvertImage.IsEnabled = false;
            uc_di.btnOptimizeImage.IsEnabled = false;
            uc_di.txtProgress1.Text = RES["Text_StatusOptimize1"] as string;
            uc_wim.SetIndexWimState(false);
            uc_wim.LoadWimIndexes();
            uc_wim.btnCII.IsEnabled = false;
        }

        public void CheckStatusIsoState()
        {
            string extractPath = wcwAppState.ExtractIsoPath;
            string sourcesPath = Path.Combine(extractPath, "sources");
            string wimPath = Path.Combine(sourcesPath, "install.wim");
            string esdPath = Path.Combine(sourcesPath, "install.esd");

            if (Directory.Exists(extractPath) && !Directory.EnumerateFileSystemEntries(extractPath).Any())
            {
                _notWimEsdFile = false;
                _detectEsdMessageShown = false;
                ActivateNoModeManual();
            }

            if (File.Exists(wimPath) && File.Exists(esdPath))
            {
                MessageBox.Show(RES["Text_TwoInstall"] as string, RES["Text_ErrorTitle"] as string, MessageBoxButton.OK, MessageBoxImage.Error);
                Application.Current.Shutdown();
                return;
            }

            if (File.Exists(wimPath))
            {
                _notWimEsdFile = false;
                _detectEsdMessageShown = false;

                ActivateWimMode();
                return;
            }

            if (File.Exists(esdPath))
            {
                _notWimEsdFile = false;
                ActivateEsdMode();
                return;
            }

            if (Directory.Exists(extractPath) && Directory.EnumerateFileSystemEntries(extractPath).Any())
            {
                if (!_notWimEsdFile)
                {
                    _notWimEsdFile = true;

                    Application.Current.Dispatcher.BeginInvoke(new Action(() =>
                    {
                        var infoWindow = new WindowMessageInfo(RES["Text_WimNotFoundMessage"] as string);
                        infoWindow.Owner = Application.Current.MainWindow;
                        infoWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                        infoWindow.Closed += (s, e) => Application.Current.MainWindow?.Activate();
                        infoWindow.Show();
                    }));
                }

                ActivateNoMode();
                return;
            }
        }

        public void ActivateButtonAdv(bool enabled)
        {
            uc_adv.btnADI.IsEnabled = enabled;
        }

        public void ActivateBTN_InfoWimEsd(bool enabled)
        {
            uc_di.btnInfoInstall.IsEnabled = enabled;
        }

        private void ActivateWimMode()
        {
            uc_iso.btnOpenIso.IsEnabled = false;
            uc_iso.SetIsoUiStateB(true);
            uc_iso.RefreshExplorerB();
            UpdateCopyIsoButtonState();
            uc_di.btnInfoInstall.IsEnabled = true;
            OptWimlibBTN();
            uc_di.SetIndexWimState(true);
            uc_di.btnUpdateIndex.IsEnabled = true;
            uc_di.btnDeleteIndex.IsEnabled = true;
            uc_di.btnConvertImage.IsEnabled = true;
            uc_di.TextStatusWim.Text = "install.wim";
            uc_di.LoadWimIndexes();
            IsoOscdimgBTN();
            uc_wim.SetIndexWimState(true);
            uc_wim.LoadWimIndexes();
            uc_adv.btnBypass.IsEnabled = true;
        }

        private void ActivateEsdMode()
        {
            uc_iso.btnOpenIso.IsEnabled = false;
            uc_iso.SetIsoUiStateB(true);
            uc_iso.RefreshExplorerB();
            UpdateCopyIsoButtonState();
            uc_di.btnInfoInstall.IsEnabled = true;
            IsoOscdimgBTN();
            uc_di.SetIndexWimState(false);
            uc_di.btnConvertImage.IsEnabled = true;
            uc_di.TextStatusWim.Text = "install.esd";
            
            if (!_detectEsdMessageShown)
            {
                _detectEsdMessageShown = true;

                Application.Current.Dispatcher.BeginInvoke(new Action(() =>
                {
                    var infoWindow = new WindowMessageInfo(RES["Text_DetectESD"] as string);
                    infoWindow.Owner = Application.Current.MainWindow;
                    infoWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                    infoWindow.Closed += (s, e) => Application.Current.MainWindow?.Activate();
                    infoWindow.Show();
                }));
            }
        }

        private void ActivateNoMode()
        {
            uc_iso.btnOpenIso.IsEnabled = false;
            uc_iso.SetIsoUiStateB(true);
            uc_iso.RefreshExplorerB();
            uc_di.btnInfoInstall.IsEnabled = false;
            WD_UpdateButtonState();
            UpdateCopyIsoButtonState();
        }

        private void ActivateNoModeManual()
        {
            uc_iso.btnOpenIso.IsEnabled = true;
            uc_iso.SetIsoUiStateB(false);
            uc_iso.ExplorerB.ClearItems();
            uc_di.btnInfoInstall.IsEnabled = false;
            UpdateCopyIsoButtonState();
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
            if (_isClosing)
                return;

            var duration = TimeSpan.FromMilliseconds(300);

            var animX = new DoubleAnimation
            {
                From = 1,
                To = 0.01,
                Duration = duration
            };

            var animY = new DoubleAnimation
            {
                From = 1,
                To = 0.01,
                Duration = duration
            };

            animY.Completed += (s, _) =>
            {
                _isClosing = true;
                Close();
            };

            WindowScale.BeginAnimation(ScaleTransform.ScaleXProperty, animX);
            WindowScale.BeginAnimation(ScaleTransform.ScaleYProperty, animY);
        }

        private void Border_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                this.DragMove();
        }
    }
}
