using Avalonia.Media;
using SkyRender.Character;

namespace SkyRender.Avalonia;

public static class RgbColorExtensions
{
    public static Color ToAvalonia(this RgbColor color) => Color.FromRgb(color.R, color.G, color.B);

    public static RgbColor ToRgbColor(this Color color) => new(color.R, color.G, color.B);
}
