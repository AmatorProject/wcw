using Microsoft.Win32;
using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Threading.Tasks;
using System.Windows.Threading;
using WindowsCostumizeWizard.Windowinfo;

namespace WindowsCostumizeWizard.MW_Element
{
    public partial class UC_ISO : UserControl
    {
        private ResourceDictionary RES => System.Windows.Application.Current.Resources;

        public UC_ISO()
        {
            InitializeComponent();

            if (DesignerProperties.GetIsInDesignMode(this))
                return;

            if (!string.IsNullOrEmpty(wcwAppState.MountedIsoPath)) ExplorerA.CurrentPath = wcwAppState.MountedIsoPath;
        }

        private void SetExplorerEnabled(Control explorer, bool enabled)
        {
            explorer.IsEnabled = enabled;
            explorer.Opacity = enabled ? 1.0 : 0.1;
        }

        public void SetIsoUiStateA(bool enabled)
        {
            btnUnmountISO.IsEnabled = enabled;
            btnCopyISO.IsEnabled = enabled;
            btnOpenMountDisk.IsEnabled = enabled;
            ExplorerA.IsEnabled = enabled;
            ExplorerA.Opacity = enabled ? 1.0 : 0.1;
        }

        public void SetIsoUiStateB(bool enabled)
        {
            btnOpenIsoCopy.IsEnabled = enabled;
            btnDeleteIsoCopy.IsEnabled = enabled;
            ExplorerB.IsEnabled = enabled;
            ExplorerB.Opacity = enabled ? 1.0 : 0.1;
        }

        public void RefreshExplorerB()
        {
            ExplorerB.CurrentPath = wcwAppState.ExtractIsoPath;
            ExplorerB.Refresh();
        }

        private async void Click_OpenISOFile(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this);
            var owner = Window.GetWindow(this);

            if (!string.IsNullOrEmpty(wcwAppState.MountedIsoPath))
            {
                SetIsoUiStateA(false);

                var blockUnmount = new WindowProgressBlock(RES["Text_BlockUnmount"] as string)
                {
                    Owner = Window.GetWindow(this),
                    WindowStartupLocation = WindowStartupLocation.CenterOwner
                };

                owner.IsEnabled = false;
                blockUnmount.Show();

                try
                {
                    await Task.Run(() => {IsoMounter.Unmount();});

                    Dispatcher.Invoke(() =>
                    {
                        ExplorerA.CurrentPath = null;
                        SetExplorerEnabled(ExplorerA, false);
                    });
                }
                finally
                {
                    blockUnmount.Close();
                    owner.IsEnabled = true;
                }
            }

            var dialog = new OpenFileDialog { Filter = "ISO (*.iso)|*.iso" };
            if (dialog.ShowDialog() != true) return;

            var blockMount = new WindowProgressBlock(RES["Text_BlockMount"] as string)
            {
                Owner = Window.GetWindow(this),
                WindowStartupLocation = WindowStartupLocation.CenterOwner
            };
            owner.IsEnabled = false;
            blockMount.Show();

            try
            {
                bool mountSuccess = false;

                await Task.Run(() =>
                {
                    mountSuccess = IsoMounter.Mount(dialog.FileName);
                });

                Dispatcher.Invoke(() =>
                {
                    if (mountSuccess)
                    {
                        ExplorerA.CurrentPath = wcwAppState.MountedIsoPath;
                        SetIsoUiStateA(true);
                    }
                    else
                    {
                        var infoWindow = new WindowMessageInfoError(RES["Text_ErrorMountISO"] as string);
                        infoWindow.Owner = owner;
                        infoWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                        infoWindow.ShowDialog();
                        SetIsoUiStateA(false);
                    }
                });
            }
            finally
            {
                owner.IsEnabled = true;
                blockMount.Close();
            }
        }

        private async void Click_UnmountISO(object sender, RoutedEventArgs e)
        {
            SetIsoUiStateA(false);
            var owner = Window.GetWindow(this);

            var block = new WindowProgressBlock(RES["Text_BlockUnmount"] as string)
            {
                Owner = Window.GetWindow(this),
                WindowStartupLocation = WindowStartupLocation.CenterOwner
            };
            owner.IsEnabled = false;
            block.Show();

            try
            {
                await Task.Run(() =>
                {
                    IsoMounter.Unmount();
                });

                Dispatcher.Invoke(() =>
                {
                    ExplorerA.CurrentPath = null;
                    SetExplorerEnabled(ExplorerA, false);
                });
            }
            finally
            {
                owner.IsEnabled = true;
                block.Close();
            }

            UpdateOpenIsoButtonState();
        }

        public void UpdateOpenIsoButtonState()
        {
            string extractPath = Path.Combine(wcwAppState.ExtractIsoPath);
            bool hasExtractIso = Directory.Exists(extractPath) && Directory.EnumerateFileSystemEntries(extractPath).Any();
            btnOpenIso.IsEnabled = !hasExtractIso;
        }

        private void Click_OpenMountDisk(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(wcwAppState.MountedIsoPath))
                return;

            System.Diagnostics.Process.Start("explorer.exe", wcwAppState.MountedIsoPath);
        }

        private void Click_CopyImageISO(object sender, RoutedEventArgs e)
        {
            btnCopyISO.IsEnabled = false;
            string source = wcwAppState.MountedIsoPath;
            string target = wcwAppState.ExtractIsoPath;

            try
            {
                bool success = CD_IsoHelper.CopyIsoSystemShell(source, target);
                if (!success)
                {
                    Application.Current.Dispatcher.BeginInvoke(new Action(() =>
                    {
                        var infoWindow = new WindowMessageInfoError(RES["Text_ErrorCopyISO"] as string);
                        infoWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                        infoWindow.Show();
                    }));

                    return;
                }

                btnOpenIso.IsEnabled = false;
                SetExplorerEnabled(ExplorerB, true);
                btnOpenIsoCopy.IsEnabled = true;
                btnDeleteIsoCopy.IsEnabled = true;

                if (Application.Current.MainWindow is MainWindow mw)
                {
                    mw.CheckStatusIsoState();
                }
            }

            catch
            {
                Application.Current.Dispatcher.BeginInvoke(new Action(() =>
                {
                    var infoWindow = new WindowMessageInfoError(RES["Text_ErrorCopy"] as string);
                    infoWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                    infoWindow.Show();
                }));

                btnCopyISO.IsEnabled = true;

                if (Application.Current.MainWindow is MainWindow mw)
                {
                    mw.UpdateCopyIsoButtonState();
                    mw.CheckStatusIsoState();
                    mw.ActivateBTN_InfoWimEsd(true);
                }
            }
        }

        private void Click_DeleteImageISO(object sender, RoutedEventArgs e)
        {
            string extractDir = wcwAppState.ExtractIsoPath;

            bool deleted = CD_IsoHelper.DeleteExtractIsoShell(extractDir);
            if (!deleted)
                return;
            
            ExplorerB.ClearItems();
            RefreshExplorerB();
            SetIsoUiStateB(false);
            btnCopyISO.IsEnabled = true;
            btnOpenIso.IsEnabled = true;

            if (Application.Current.MainWindow is MainWindow mw)
            {
                mw.UpdateCopyIsoButtonState();
                mw.WD_UpdateButtonState();
                mw.CheckStatusIsoState();
                mw.ActivateBTN_InfoWimEsd(false);
            }
        }

        private void Click_OpenCopyIso(object sender, RoutedEventArgs e)
        {
            string extractPath = wcwAppState.ExtractIsoPath;

            if (!Directory.Exists(extractPath))
                return;

            System.Diagnostics.Process.Start("explorer.exe", extractPath);
        }
    }
}
