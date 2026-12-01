using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace SessionManager;

/// <summary>"#RRGGBB" to a brush (transparent when empty or unreadable).</summary>
public sealed class HexBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string hex && UiSettings.IsColor(hex))
        {
            try { return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#" + hex.Trim().TrimStart('#'))); }
            catch { }
        }
        return Brushes.Transparent;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}
