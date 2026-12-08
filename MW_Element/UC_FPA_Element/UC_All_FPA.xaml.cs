using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace WindowsCostumizeWizard.MW_Element.UC_FPA_Element
{
    public partial class UC_All_FPA : UserControl
    {
        private UC_Features _ucFeatures;
        private UC_Packages _ucPackages;
        private UC_Appx _ucAppx;

        public UC_All_FPA()
        {
            InitializeComponent();
        }

        // Початкове створення Features
        public async Task InitializeFPA()
        {
            wcwAppState.ucFPA = "Features";
            _ucFeatures = new UC_Features(wcwAppState.Mode);
            MainContentControl.Content = _ucFeatures;
            await _ucFeatures.InitAsync();
        }

        // Оновлення тільки активного UserControl
        public async Task RestartFPAAsync()
        {
            switch (wcwAppState.ucFPA)
            {
                case "Features":
                    if (_ucFeatures != null)
                        await _ucFeatures.UpdateFeature();
                    break;

                case "Packages":
                    if (_ucPackages != null)
                        _ucPackages.UpdatePackages();
                    break;

                case "Appx":
                    if (_ucAppx != null)
                        _ucAppx.UpdateAppx();
                    break;
            }
        }

        // Завантаження Features
        private async void LoadFeatures_Click(object sender, RoutedEventArgs e)
        {
            wcwAppState.ucFPA = "Features";
            _ucFeatures = new UC_Features(wcwAppState.Mode);
            MainContentControl.Content = _ucFeatures;
            await _ucFeatures.InitAsync();
            SetButtonsState(features: true);
        }

        // Завантаження Packages
        private async void LoadPackages_Click(object sender, RoutedEventArgs e)
        {
            wcwAppState.ucFPA = "Packages";
            _ucPackages = new UC_Packages(wcwAppState.Mode);
            MainContentControl.Content = _ucPackages;
            await _ucPackages.InitAsync();
            SetButtonsState(packages: true);
        }

        // Завантаження Appx
        private async void LoadAppx_Click(object sender, RoutedEventArgs e)
        {
            wcwAppState.ucFPA = "Appx";
            _ucAppx = new UC_Appx(wcwAppState.Mode);
            MainContentControl.Content = _ucAppx;
            await _ucAppx.InitAsync();
            SetButtonsState(appx: true);
        }

        // Зміна режиму
        private async Task ChangeModeAsync(string mode)
        {
            if (string.Equals(wcwAppState.Mode, mode,
                StringComparison.OrdinalIgnoreCase))
                return;

            wcwAppState.Mode = mode;

            switch (wcwAppState.ucFPA)
            {
                case "Features":
                    _ucFeatures = new UC_Features(mode);
                    MainContentControl.Content = _ucFeatures;
                    await _ucFeatures.InitAsync();
                    break;

                case "Packages":
                    _ucPackages = new UC_Packages(mode);
                    MainContentControl.Content = _ucPackages;
                    await _ucPackages.InitAsync();
                    break;

                case "Appx":
                    _ucAppx = new UC_Appx(mode);
                    MainContentControl.Content = _ucAppx;
                    await _ucAppx.InitAsync();
                    break;
            }
        }

        public async void Online()
        {
            await ChangeModeAsync("Online");
        }

        public async void Offline()
        {
            await ChangeModeAsync("Offline");
        }

        private void Online_Click(object sender, RoutedEventArgs e)
        {
            Online();
        }

        private void Offline_Click(object sender, RoutedEventArgs e)
        {
            Offline();
        }

        public void OnlineNetFx3()
        {
            _ucFeatures?.EnableFeatures_Click(null, null);
        }

        private void SetButtonsState(bool features = false, bool packages = false, bool appx = false)
        {
            btnLoadFeatures.IsEnabled = !features;
            btnLoadPackages.IsEnabled = !packages;
            btnLoadAppx.IsEnabled = !appx;
        }

        public void DisableFPA_btn(bool enabled)
        {
            IsEnabled = enabled;
            _ucFeatures?.DisableUI(enabled);
        }
    }
}