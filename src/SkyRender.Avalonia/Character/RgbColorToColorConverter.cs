using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Media;
using SkyRender.Character;

namespace SkyRender.Avalonia.Character;

public sealed class RgbColorToColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is RgbColor c ? c.ToAvalonia() : BindingOperations.DoNothing;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is Color c ? c.ToRgbColor() : BindingOperations.DoNothing;
}
