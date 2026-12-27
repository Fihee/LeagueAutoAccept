using System;
using System.ComponentModel;
using System.Windows.Media.Imaging;

namespace Leauge_Auto_Accept
{
    /// <summary>A single row in the champion / spell / rune picker.</summary>
    public class PickerItem : INotifyPropertyChanged
    {
        public string Name { get; set; }
        public string Id { get; set; }

        /// <summary>LCU local asset path used to load the icon. May be null.</summary>
        public string AssetPath { get; set; }

        /// <summary>Lane tokens (top/jungle/mid/adc/support) used by the picker's lane filter.</summary>
        public string[] Lanes { get; set; } = Array.Empty<string>();

        /// <summary>True when the item belongs to the given lane (or the lane is null = "all").</summary>
        public bool MatchesLane(string lane) =>
            string.IsNullOrEmpty(lane) || Array.IndexOf(Lanes, lane) >= 0;

        public string Initial => string.IsNullOrEmpty(Name) ? "?" : Name.Substring(0, 1).ToUpperInvariant();

        private BitmapImage icon;
        public BitmapImage Icon
        {
            get => icon;
            set
            {
                icon = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Icon)));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public static PickerItem None()
        {
            return new PickerItem { Name = "Unselected", Id = "0" };
        }
    }
}
