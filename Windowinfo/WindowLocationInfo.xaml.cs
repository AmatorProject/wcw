using System;
using System.Windows;
using System.Windows.Input;

namespace WindowsCostumizeWizard.Windowinfo
{
    public partial class WindowLocationInfo : Window
    {
        private bool _isEnglish;

        public WindowLocationInfo()
        {
            InitializeComponent();
        }

        private void Border_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                DragMove();
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Language_Click0(object sender, RoutedEventArgs e)
        {
            _isEnglish = !_isEnglish;

            Resources.MergedDictionaries.Clear();

            Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri(
                    _isEnglish
                        ? "/WindowsCostumizeWizard;component/Languages/Language_en.xaml"
                        : "/WindowsCostumizeWizard;component/Languages/Language_ua.xaml",
                    UriKind.Relative)
            });
        }

        private void Language_Click(object sender, RoutedEventArgs e)
        {
            string lang = App.Config.Language == "en" ? "ua" : "en";

            App.Config.Language = lang;
            App.Config.Save();

            ((App)Application.Current).ApplyLanguage(lang);
        }
    }
}