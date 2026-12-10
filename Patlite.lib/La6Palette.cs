using System.Drawing;

namespace Patlite.lib;

public static class La6Palette
{
    public static Color GetColour(La6Colour colour) => colour switch
    {
        La6Colour.Off => Color.Gray,
        La6Colour.Red => Color.Red,
        La6Colour.Amber => Color.Orange,
        La6Colour.Lemon => Color.Yellow,
        La6Colour.Green => Color.Green,
        La6Colour.SkyBlue => Color.SkyBlue,
        La6Colour.Blue => Color.Blue,
        La6Colour.Purple => Color.Purple,
        La6Colour.Pink => Color.Pink,
        La6Colour.White => Color.White,
        _ => Color.Transparent
    };
}
