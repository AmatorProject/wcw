
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace WindowsCostumizeWizard.MW_Element.UC_Advansed.Models
{
    public class DriveInfoModel : INotifyPropertyChanged
    {
        private bool _isSelected;
        public string DriveLetter { get; set; }
        public string NameDisc { get; set; }
        public string SizeAvailableSpace { get; set; }
        public string Icon { get; set; }
        public double DriveUsagePercent { get; set; }
        public double DriveFreePercent { get; set; }
        private bool _canSelect = true;
        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected == value) return;
                _isSelected = value;
                OnPropertyChanged();
            }
        }

        public bool CanSelect
        {
            get { return _canSelect; }
            set
            {
                if (_canSelect != value)
                {
                    _canSelect = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(RadioOpacity));
                }
            }
        }

        public double RadioOpacity
        {
            get { return _canSelect ? 1.0 : 0.5; }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
