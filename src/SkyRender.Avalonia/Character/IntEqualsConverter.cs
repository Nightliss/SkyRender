using System.Globalization;
using Avalonia.Data.Converters;

namespace SkyRender.Avalonia.Character;

public sealed class IntEqualsConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is int v && int.Parse((string)parameter!, culture) == v;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
