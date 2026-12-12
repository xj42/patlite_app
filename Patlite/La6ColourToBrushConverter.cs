using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using Patlite.lib;
namespace Patlite
{
    public sealed class La6ColourToBrushConverter : IValueConverter
    {
        private static readonly Dictionary<La6Colour, SolidColorBrush> Palette = Enum.GetValues<La6Colour>()
            .ToDictionary(colour => colour, colour =>
            {
                var rgba = La6Palette.GetColour(colour);
                var brush = new SolidColorBrush(Color.FromArgb(rgba.A, rgba.R, rgba.G, rgba.B));
                brush.Freeze();
                return brush;
            });

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => value is La6Colour.Off && Equals(parameter, "Lens") ? Brushes.Black
            : value is La6Colour c && Palette.TryGetValue(c, out var brush) ? brush : Brushes.Transparent;

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }
}
