using System.Windows;
using System.Windows.Input;

namespace WindowsCostumizeWizard.MW_Element.UC_Advansed
{
    public partial class W_Confirmation : Window
    {
        public W_Confirmation(string sourceDrive, string edition, string backupRoot)
        {
            InitializeComponent();

            wimIn.Text = "(" + sourceDrive.TrimEnd('\\', '/') + ")";
            WimEdit.Text = "(" + edition + ")";
            wimOut.Text = "(" + backupRoot + ")";
        }

        private void Create_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void Border_MouseLeftButtonDown(
            object sender,
            MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                DragMove();
        }
    }
}