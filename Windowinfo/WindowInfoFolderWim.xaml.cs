using System.Windows;
using System.Windows.Input;

namespace WindowsCostumizeWizard.Windowinfo
{
    public partial class WindowInfoFolderWim : Window
    {
        public bool RepairRequested { get; private set; }

        public WindowInfoFolderWim(string infoText, WimValidationResult validationResult)
        {
            InitializeComponent();

            DataContext = new
            {
                InfoText = infoText
            };

            btnOpen.IsEnabled = validationResult == WimValidationResult.Ready;
            btnCheck.IsEnabled = validationResult == WimValidationResult.NeedsRepair;
        }

        private void OpenProgram_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
        }

        private void ImageCheck_Click(object sender, RoutedEventArgs e)
        {
            RepairRequested = true;
            DialogResult = false;
        }

        private void CloseWindow_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Border_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
                DragMove();
        }
    }
}