using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Patlite.lib;

namespace Patlite.Avalonia.Converters;

public sealed class La6ColourToBrushConverter : IValueConverter
{
    private static readonly Dictionary<La6Colour, ImmutableSolidColorBrush> Palette = Enum.GetValues<La6Colour>()
        .ToDictionary(colour => colour, colour =>
        {
            var rgba = La6Palette.GetColour(colour);
            return new ImmutableSolidColorBrush(Color.FromArgb(rgba.A, rgba.R, rgba.G, rgba.B));
        });

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is La6Colour.Off && Equals(parameter, "Lens") ? Brushes.Black
            : value is La6Colour c && Palette.TryGetValue(c, out var brush) ? brush : Brushes.Transparent;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
