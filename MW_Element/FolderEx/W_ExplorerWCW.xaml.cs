using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

namespace WindowsCostumizeWizard.MW_Element.FolderEx
{
    public partial class W_ExplorerWCW : Window
    {
        private readonly long _requiredSpaceGB;
        private double _normalLeft;
        private double _normalTop;
        private double _normalWidth;
        private double _normalHeight;        
        private bool _isCustomMaximized;
        private readonly ObservableCollection<ExplorerItem> _items = new ObservableCollection<ExplorerItem>();
        private readonly ObservableCollection<ExplorerItem> _diskItems = new ObservableCollection<ExplorerItem>();
        private readonly Stack<string> _backHistory = new Stack<string>();
        private string _currentPath;
        private string _systemDriveRoot;
        public string SelectedPath { get; private set; }
        private const string ThisPcShellPath = "::{20D04FE0-3AEA-1069-A2D8-08002B30309D}";
        private ResourceDictionary RES => System.Windows.Application.Current.Resources;

        public W_ExplorerWCW(long requiredSpaceGB = 0)
        {
            InitializeComponent();
            _requiredSpaceGB = requiredSpaceGB;
            _systemDriveRoot = Path.GetPathRoot(Environment.SystemDirectory);
            List.ItemsSource = _items;
            ListDisk.ItemsSource = _diskItems;
            PreviewKeyDown += W_ExplorerWCW_PreviewKeyDown;
            Loaded += W_ExplorerWCW_Loaded;
        }

        private bool CheckFreeSpace(string path)
        {
            try
            {
                string root = Path.GetPathRoot(Path.GetFullPath(path));

                DriveInfo drive = new DriveInfo(root);

                if (!drive.IsReady)
                    return false;

                long requiredBytes = _requiredSpaceGB * 1024L * 1024 * 1024;

                if (drive.AvailableFreeSpace < requiredBytes)
                {
                    double availableGB = drive.AvailableFreeSpace / (1024d * 1024 * 1024);

                    MessageBox.Show(string.Format(RES["txt_NotEnoughSpace"] as string, _requiredSpaceGB, availableGB.ToString("0.##")),
                        RES["txt_ErrorExplorer"] as string, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }
                return true;
            }
            catch
            {
                MessageBox.Show(RES["txt_NoAuditSize"] as string, RES["txt_ErrorExplorer"] as string, MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        private void W_ExplorerWCW_Loaded(object sender, RoutedEventArgs e)
        {
            GoHome();
        }

        private void GoHome()
        {
            _backHistory.Clear();
            _currentPath = null;
            LoadMyComputer();
            LoadDiskList();
            UpdateNavigationButtons();
            UpdateAddress();
            ListDisk.SelectedIndex = 0;
        }

        private void NavigateTo(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return;

            if (!Directory.Exists(path))
                return;

            if (!string.IsNullOrEmpty(_currentPath))
                _backHistory.Push(_currentPath);
            else
                _backHistory.Push(string.Empty);

            _currentPath = path;

            LoadDirectory(path);
            UpdateNavigationButtons();
            btnSelect.IsEnabled = true;
            UpdateAddress();
            SelectCurrentDrive();
        }

        private void GoBack()
        {
            if (_backHistory.Count == 0)
                return;

            _currentPath = _backHistory.Pop();

            if (string.IsNullOrEmpty(_currentPath))
                LoadMyComputer();
            else
                LoadDirectory(_currentPath);

            UpdateNavigationButtons();
            UpdateAddress();
            SelectCurrentDrive();
        }

        private void UpdateNavigationButtons()
        {
            btnBack.IsEnabled = _backHistory.Count > 0;
        }

        private void LoadDiskList()
        {
            _diskItems.Clear();

            _diskItems.Add(CreateThisPcItem());

            try
            {
                foreach (DriveInfo drive in DriveInfo.GetDrives())
                {
                    if (!drive.IsReady)
                        continue;

                    string driveName = string.IsNullOrWhiteSpace(drive.VolumeLabel)
                            ? $"Local Disk ({drive.Name.TrimEnd('\\')})"
                            : $"{drive.VolumeLabel} ({drive.Name.TrimEnd('\\')})";

                    _diskItems.Add(new ExplorerItem
                    {
                        Name = driveName,
                        FullPath = drive.RootDirectory.FullName,
                        IsDirectory = true,
                        IsThisPC = false,
                        Icon = GetIcon(drive.RootDirectory.FullName, true)
                    });
                }
            }
            catch
            {
            }
        }

        private string GetThisPcDisplayName()
        {
            IntPtr thisPcPidl = IntPtr.Zero;

            try
            {
                IShellFolder desktopFolder;

                int hr = SHGetDesktopFolder(out desktopFolder);

                if (hr != 0 || desktopFolder == null)
                    return null;

                uint eaten = 0;
                uint attributes = 0;

                hr = desktopFolder.ParseDisplayName(IntPtr.Zero,IntPtr.Zero, ThisPcShellPath, ref eaten, out thisPcPidl, ref attributes);

                if (hr != 0 || thisPcPidl == IntPtr.Zero)
                    return null;

                STRRET strret;

                hr = desktopFolder.GetDisplayNameOf(thisPcPidl, SHGDNF.NORMAL, out strret);

                if (hr != 0)
                    return null;

                IntPtr buffer =
                    Marshal.AllocHGlobal(2048);

                try
                {
                    hr = StrRetToBuf(ref strret, thisPcPidl, buffer, 1024);

                    if (hr != 0)
                        return null;

                    return Marshal.PtrToStringUni(buffer);
                }
                finally
                {
                    Marshal.FreeHGlobal(buffer);
                }
            }
            catch
            {
                return null;
            }
            finally
            {
                if (thisPcPidl != IntPtr.Zero)
                    Marshal.FreeCoTaskMem(thisPcPidl);
            }
        }

        private BitmapSource GetThisPcIcon()
        {
            SHSTOCKICONINFO info = new SHSTOCKICONINFO();

            info.cbSize = (uint)Marshal.SizeOf(typeof(SHSTOCKICONINFO));

            int hr = SHGetStockIconInfo(SIID_COMPUTER, SHGSI_ICON | SHGSI_LARGEICON, ref info);

            if (hr != 0 || info.hIcon == IntPtr.Zero)
            {
                return GetShellIcon(ThisPcShellPath);
            }

            try
            {
                BitmapSource image = Imaging.CreateBitmapSourceFromHIcon(info.hIcon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                image.Freeze();
                return image;
            }

            finally
            {
                DestroyIcon(info.hIcon);
            }
        }

        private void LoadMyComputer()
        {
            SetViewMode(true);

            StatusSystem.Text = RES["txt_NoSelectFolder"] as string;
            btnSelect.IsEnabled = false;
            _items.Clear();

            try
            {
                foreach (DriveInfo drive in DriveInfo.GetDrives())
                {
                    if (!drive.IsReady)
                        continue;

                    string driveName = string.IsNullOrWhiteSpace(drive.VolumeLabel)
                            ? $"Local Disk ({drive.Name.TrimEnd('\\')})"
                            : $"{drive.VolumeLabel} ({drive.Name.TrimEnd('\\')})";

                    long totalSize = drive.TotalSize;
                    long freeSpace = drive.AvailableFreeSpace;

                    double usedPercent = totalSize > 0
                            ? ((double)(totalSize - freeSpace) /
                               totalSize) * 100
                            : 0;

                    _items.Add(new ExplorerItem
                    {
                        Name = driveName,
                        FullPath = drive.RootDirectory.FullName,
                        IsDirectory = true,
                        IsThisPC = false,
                        Icon = GetIcon(drive.RootDirectory.FullName, true),
                        TotalSize = totalSize,
                        FreeSpace = freeSpace,
                        UsedPercent = usedPercent
                    });
                }

                UpdateContentQuantity(_items.Count);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, RES["txt_ErrorExplorer"] as string, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadDirectory(string path)
        {
            SetViewMode(false);
            _items.Clear();

            if (string.IsNullOrWhiteSpace(path))
                return;

            if (!Directory.Exists(path))
                return;
            try
            {
                string root = Path.GetPathRoot(path);
                bool isCurrentSystemDisk = string.Equals(root, _systemDriveRoot, StringComparison.OrdinalIgnoreCase);
                bool isRoot = string.Equals(Path.GetFullPath(path).TrimEnd('\\'), root.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
                bool isPossibleSystemDisk = !isCurrentSystemDisk && isRoot && HasSystemFolderSet(root);
                UpdateSystemDiskStatus(path);
                foreach (string dir in Directory.GetDirectories(path))
                {
                    if (IsHiddenOrSystemFolder(dir))
                        continue;

                    if (isRoot && (isCurrentSystemDisk || isPossibleSystemDisk))
                    {
                        string folderName = Path.GetFileName(dir);

                        if (IsSystemFolderName(folderName))
                            continue;
                    }

                    _items.Add(new ExplorerItem
                    {
                        Name = Path.GetFileName(dir),
                        FullPath = dir,
                        IsDirectory = true,
                        IsThisPC = false,
                        Icon = GetIcon(dir, true)
                    });
                }
                UpdateContentQuantity(_items.Count);
            }

            catch (UnauthorizedAccessException)
            {
                UpdateContentQuantity(0);
                MessageBox.Show(RES["txt_NoAccessFolder"] as string, RES["txt_mbExplorer"] as string, MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Explorer error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateSystemDiskStatus(string path)
        {
            string root = Path.GetPathRoot(path);

            if (string.IsNullOrEmpty(root))
            {
                StatusSystem.Text = "";
                return;
            }

            if (string.Equals(root, _systemDriveRoot, StringComparison.OrdinalIgnoreCase))
            {
                StatusSystem.Text = RES["txt_SystemDisk"] as string;
                return;
            }

            if (HasSystemFolderSet(root))
            {
                StatusSystem.Text = RES["txt_SystemDisk2"] as string;
                return;
            }

            StatusSystem.Text = RES["txt_AvailableDisk"] as string;
        }

        private bool HasSystemFolderSet(string root)
        {
            if (string.IsNullOrEmpty(root))
                return false;

            return
                Directory.Exists(Path.Combine(root, "Windows")) &&
                Directory.Exists(Path.Combine(root, "Users")) &&
                Directory.Exists(Path.Combine(root, "Program Files")) &&
                Directory.Exists(Path.Combine(root, "Program Files (x86)"));
        }

        private bool IsHiddenOrSystemFolder(string path)
        {
            try
            {
                DirectoryInfo directory = new DirectoryInfo(path);

                return
                    (directory.Attributes & FileAttributes.Hidden) != 0 ||
                    (directory.Attributes & FileAttributes.System) != 0;
            }

            catch
            {
                return true;
            }
        }

        private bool IsSystemFolderName(string name)
        {
            return
                string.Equals(name, "Windows", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(name, "Users", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(name, "Program Files", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(name, "Program Files (x86)", StringComparison.OrdinalIgnoreCase);
        }

        private void UpdateContentQuantity(int folderCount)
        {
            if (folderCount == 0)
                ContentQuantity.Text = RES["txt_FolderEmpty"]as string;
            else
                ContentQuantity.Text = $"{RES["txt_Folder"] as string}: {folderCount}";
        }

        private void UpdateAddress()
        {
            if (string.IsNullOrEmpty(_currentPath))
            {
                string name = GetThisPcDisplayName();

                AddressFolder.Text = string.IsNullOrWhiteSpace(name)
                        ? Environment.MachineName
                        : name;
                return;
            }

            AddressFolder.Text = _currentPath;
        }

        private void SetViewMode(bool tiles)
        {
            if (tiles)
            {
                List.ItemTemplate = (DataTemplate)FindResource("DriveTileTemplate");
                List.ItemsPanel = (ItemsPanelTemplate)FindResource("DriveItemsPanel");
                List.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            }

            else
            {
                List.ItemTemplate = (DataTemplate)FindResource("FolderListTemplate");
                List.ItemsPanel = (ItemsPanelTemplate)FindResource("FolderColumnsPanel");
                List.HorizontalContentAlignment = HorizontalAlignment.Left;
            }
        }

        private ExplorerItem CreateThisPcItem()
        {
            string name = GetThisPcDisplayName();

            if (string.IsNullOrWhiteSpace(name))
                name = Environment.MachineName;

            return new ExplorerItem
            {
                Name = name,
                FullPath = null,
                IsDirectory = true,
                IsThisPC = true,
                Icon = GetThisPcIcon()
            };
        }

        private void ListDisk_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ExplorerItem item = ListDisk.SelectedItem as ExplorerItem;

            if (item == null)
                return;

            if (item.IsThisPC)
            {
                if (!string.IsNullOrEmpty(_currentPath))
                    GoHome();
                return;
            }

            if (string.IsNullOrEmpty(item.FullPath))
                return;

            if (string.Equals(item.FullPath, _currentPath, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            NavigateTo(item.FullPath);
        }

        private void SelectCurrentDrive()
        {
            if (string.IsNullOrEmpty(_currentPath))
            {
                ListDisk.SelectedIndex = 0;
                return;
            }

            for (int i = 0; i < _diskItems.Count; i++)
            {
                ExplorerItem item = _diskItems[i];

                if (string.Equals(item.FullPath, _currentPath, StringComparison.OrdinalIgnoreCase))
                {
                    ListDisk.SelectedIndex = i;
                    return;
                }
            }
        }

        private void List_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            ExplorerItem item = List.SelectedItem as ExplorerItem;

            if (item == null)
                return;

            if (!item.IsDirectory)
                return;

            if (string.IsNullOrEmpty(item.FullPath))
                return;

            NavigateTo(item.FullPath);
        }

        private void W_ExplorerWCW_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && List.IsKeyboardFocusWithin)
            {
                ExplorerItem item = List.SelectedItem as ExplorerItem;

                if (item != null && item.IsDirectory && !string.IsNullOrEmpty(item.FullPath))
                {
                    NavigateTo(item.FullPath);
                }

                e.Handled = true;
                return;
            }

            if (e.Key == Key.Back)
            {
                GoBack();
                e.Handled = true;
            }
        }

        private void Home_Click(object sender, RoutedEventArgs e)
        {
            GoHome();
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            GoBack();
        }

        private void Update_Click(object sender, RoutedEventArgs e)
        {
            LoadDiskList();

            if (string.IsNullOrEmpty(_currentPath))
                LoadMyComputer();
            else
                LoadDirectory(_currentPath);

            UpdateAddress();
            SelectCurrentDrive();
        }

        private void Select_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_currentPath))
                return;

            if (!CheckFreeSpace(_currentPath))
                return;

            SelectedPath = _currentPath;
            DialogResult = true;
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void Minimize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void Maximize_Click(object sender, RoutedEventArgs e)
        {
            if (_isCustomMaximized)
            {
                Left = _normalLeft;
                Top = _normalTop;
                Width = _normalWidth;
                Height = _normalHeight;

                _isCustomMaximized = false;
                return;
            }

            _normalLeft = Left;
            _normalTop = Top;
            _normalWidth = Width;
            _normalHeight = Height;

            var workArea = SystemParameters.WorkArea;

            Left = workArea.Left;
            Top = workArea.Top;
            Width = workArea.Width;
            Height = workArea.Height;

            _isCustomMaximized = true;
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        private BitmapSource GetIcon(string path, bool isFolder)
        {
            SHFILEINFO shinfo = new SHFILEINFO();

            uint flags = SHGFI_ICON | SHGFI_LARGEICON;
            uint attributes = isFolder ? FILE_ATTRIBUTE_DIRECTORY : FILE_ATTRIBUTE_NORMAL;

            IntPtr result = SHGetFileInfo(path, attributes, ref shinfo, (uint)Marshal.SizeOf(typeof(SHFILEINFO)), flags);

            if (result == IntPtr.Zero || shinfo.hIcon == IntPtr.Zero)
                return null;

            try
            {
                BitmapSource image = Imaging.CreateBitmapSourceFromHIcon(shinfo.hIcon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());

                image.Freeze();

                return image;
            }
            finally
            {
                DestroyIcon(shinfo.hIcon);
            }
        }

        private BitmapSource GetShellIcon(string path)
        {
            IntPtr pidl = IntPtr.Zero;

            try
            {
                uint attributes = 0;

                int hr = SHParseDisplayName(path, IntPtr.Zero, out pidl, 0, out attributes);

                if (hr != 0 || pidl == IntPtr.Zero)
                    return null;

                SHFILEINFO shinfo = new SHFILEINFO();

                IntPtr result = SHGetFileInfo(pidl, 0, ref shinfo, (uint)Marshal.SizeOf(typeof(SHFILEINFO)),
                        SHGFI_PIDL |
                        SHGFI_ICON |
                        SHGFI_LARGEICON);

                if (result == IntPtr.Zero ||
                    shinfo.hIcon == IntPtr.Zero)
                    return null;

                try
                {
                    BitmapSource image = Imaging.CreateBitmapSourceFromHIcon(shinfo.hIcon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());

                    image.Freeze();

                    return image;
                }

                finally
                {
                    DestroyIcon(shinfo.hIcon);
                }
            }
            finally
            {
                if (pidl != IntPtr.Zero)
                    Marshal.FreeCoTaskMem(pidl);
            }
        }

        [ComImport]
        [Guid("000214E6-0000-0000-C000-000000000046")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellFolder
        {
            [PreserveSig]
            int ParseDisplayName(IntPtr hwnd, IntPtr pbc,
                [MarshalAs(UnmanagedType.LPWStr)]
                string pszDisplayName,
                ref uint pchEaten,
                out IntPtr ppidl,
                ref uint pdwAttributes);

            [PreserveSig]
            int EnumObjects(IntPtr hwnd, uint grfFlags, out IntPtr ppenumIDList);
            [PreserveSig]
            int BindToObject(IntPtr pidl, IntPtr pbc, ref Guid riid, out IntPtr ppv);
            [PreserveSig]
            int BindToStorage(IntPtr pidl, IntPtr pbc, ref Guid riid, out IntPtr ppv);
            [PreserveSig]
            int CompareIDs(IntPtr lParam, IntPtr pidl1, IntPtr pidl2);
            [PreserveSig]
            int CreateViewObject(IntPtr hwndOwner, ref Guid riid, out IntPtr ppv);
            [PreserveSig]
            int GetAttributesOf(uint cidl, IntPtr apidl, ref uint rgfInOut);
            [PreserveSig]
            int GetUIObjectOf(IntPtr hwndOwner, uint cidl, IntPtr apidl, ref Guid riid, ref uint rgfReserved, out IntPtr ppv);
            [PreserveSig]
            int GetDisplayNameOf(IntPtr pidl, SHGDNF uFlags, out STRRET pName);
            [PreserveSig]
            int SetNameOf(IntPtr hwnd, IntPtr pidl,
                [MarshalAs(UnmanagedType.LPWStr)]
                string pszName,
                uint uFlags,
                out IntPtr ppidlOut);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct STRRET
        {
            public uint uType;
            public IntPtr pOleStr;

            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 260)]
            public byte[] cStr;
        }

        private enum SHGDNF : uint
        {
            NORMAL = 0x0000,
            INFOLDER = 0x0001,
            FORADDRESSBAR = 0x4000,
            FORPARSING = 0x8000
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SHFILEINFO
        {
            public IntPtr hIcon;
            public int iIcon;
            public uint dwAttributes;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szDisplayName;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
            public string szTypeName;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SHSTOCKICONINFO
        {
            public uint cbSize;
            public IntPtr hIcon;
            public int iSysImageIndex;
            public int iIcon;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szPath;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SHGetFileInfo(
            string pszPath,
            uint dwFileAttributes,
            ref SHFILEINFO psfi,
            uint cbFileInfo,
            uint uFlags);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SHGetFileInfo(
            IntPtr pszPath,
            uint dwFileAttributes,
            ref SHFILEINFO psfi,
            uint cbFileInfo,
            uint uFlags);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHParseDisplayName(
            [MarshalAs(UnmanagedType.LPWStr)]
            string pszName,
            IntPtr pbc,
            out IntPtr ppidl,
            uint sfgaoIn,
            out uint psfgaoOut);

        [DllImport("shell32.dll")]
        private static extern int SHGetDesktopFolder(out IShellFolder ppshf);

        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)]
        private static extern int StrRetToBuf(ref STRRET pstr, IntPtr pidl, IntPtr pszBuf, uint cchBuf);

        [DllImport("shell32.dll")]
        private static extern int SHGetStockIconInfo(uint siid, uint uFlags, ref SHSTOCKICONINFO psii);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        private const uint SHGFI_ICON = 0x100;
        private const uint SHGFI_PIDL = 0x8;
        private const uint SHGFI_LARGEICON = 0x0;

        private const uint FILE_ATTRIBUTE_DIRECTORY = 0x10;
        private const uint FILE_ATTRIBUTE_NORMAL = 0x80;

        private const uint SIID_COMPUTER = 17;

        private const uint SHGSI_ICON = 0x100;
        private const uint SHGSI_LARGEICON = 0x0;
    }

    public class ExplorerItem
    {
        public string Name { get; set; }

        public string FullPath { get; set; }

        public bool IsDirectory { get; set; }

        public bool IsThisPC { get; set; }

        public BitmapSource Icon { get; set; }

        public long TotalSize { get; set; }

        public long FreeSpace { get; set; }

        public double UsedPercent { get; set; }

        public string SpaceText
        {
            get
            {
                return $"{FormatSize(FreeSpace)} {Application.Current.Resources["txt_InfoDate"] as string} {FormatSize(TotalSize)}";
            }
        }

        private static string FormatSize(long bytes)
        {
            if (bytes >= 1024L * 1024 * 1024 * 1024)
                return $"{bytes / (1024d * 1024 * 1024 * 1024):0.##} TB";

            if (bytes >= 1024L * 1024 * 1024)
                return $"{bytes / (1024d * 1024 * 1024):0.##} GB";

            if (bytes >= 1024L * 1024)
                return $"{bytes / (1024d * 1024):0.##} MB";

            return $"{bytes / 1024d:0.##} KB";
        }
    }
}