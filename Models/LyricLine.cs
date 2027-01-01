using System.ComponentModel;

namespace DECK.Models
{
    public sealed class LyricLine : INotifyPropertyChanged
    {
        private bool _isActive = false;

        public TimeSpan TimeStamp { get; set; } = TimeSpan.Zero;
        public string Text { get; set; } = string.Empty;
        public bool IsActive
        {
            get => _isActive;
            set
            {
                if (_isActive != value)
                {
                    _isActive = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsActive)));
                }
            }
        }
        public event PropertyChangedEventHandler? PropertyChanged;
    }
}