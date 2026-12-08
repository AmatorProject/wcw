using System.Windows;
using System.Windows.Input;

namespace WindowsCostumizeWizard.MW_Element.UC_Advansed
{
    public partial class W_NoCreateWim : Window
    {
        public string InfoText { get; set; }

        public W_NoCreateWim(string text = "")
        {
            InitializeComponent();
            InfoText = text.Replace("\\n", "\n");
            DataContext = this;
        }

        private void CloseWindowInfo_Click(object sender, RoutedEventArgs e)
        {
            Window appWindow = Owner?.Owner;

            Owner?.Close();
            Close();

            if (appWindow != null)
            {
                appWindow.Activate();
                appWindow.Topmost = true;
                appWindow.Topmost = false;
                appWindow.Focus();
            }
        }

        private void Border_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                this.DragMove();
        }
    }
}
