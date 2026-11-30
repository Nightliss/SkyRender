using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace SkyRender.Character.Views;

/// <summary>Binds a <see cref="RgbColor"/> view-model property to a WPF colour picker.</summary>
public sealed class RgbColorToMediaColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is RgbColor c ? Color.FromRgb(c.R, c.G, c.B) : Binding.DoNothing;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is Color c ? new RgbColor(c.R, c.G, c.B) : Binding.DoNothing;
}
