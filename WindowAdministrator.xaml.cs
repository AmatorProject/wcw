using System.Windows;
using System.Windows.Input;

namespace WindowsCostumizeWizard
{
    public partial class WindowAdministrator : Window
    {
        public string InfoText { get; set; }
        public string ImageSource { get; set; }

        public WindowAdministrator()
        {
            InitializeComponent();
        }

        private void CloseWindow_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void Border_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                this.DragMove();
        }
    }
}
