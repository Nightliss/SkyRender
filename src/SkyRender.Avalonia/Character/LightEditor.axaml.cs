using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Media;
using SkyRender.Character;

namespace SkyRender.Avalonia.Character;

public partial class LightEditor : UserControl
{
    public static readonly StyledProperty<string> TitleProperty =
        AvaloniaProperty.Register<LightEditor, string>(nameof(Title), "");

    public static readonly StyledProperty<IBrush?> AccentProperty =
        AvaloniaProperty.Register<LightEditor, IBrush?>(nameof(Accent));

    public static readonly StyledProperty<string> IntensityTipProperty =
        AvaloniaProperty.Register<LightEditor, string>(nameof(IntensityTip), "");

    public static readonly StyledProperty<double> IntensityProperty =
        AvaloniaProperty.Register<LightEditor, double>(nameof(Intensity), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<double> AzimuthProperty =
        AvaloniaProperty.Register<LightEditor, double>(nameof(Azimuth), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<double> ElevationProperty =
        AvaloniaProperty.Register<LightEditor, double>(nameof(Elevation), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<RgbColor> LightColorProperty =
        AvaloniaProperty.Register<LightEditor, RgbColor>(nameof(LightColor), defaultBindingMode: BindingMode.TwoWay);

    public LightEditor()
    {
        InitializeComponent();
    }

    public string Title { get => GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public IBrush? Accent { get => GetValue(AccentProperty); set => SetValue(AccentProperty, value); }
    public string IntensityTip { get => GetValue(IntensityTipProperty); set => SetValue(IntensityTipProperty, value); }
    public double Intensity { get => GetValue(IntensityProperty); set => SetValue(IntensityProperty, value); }
    public double Azimuth { get => GetValue(AzimuthProperty); set => SetValue(AzimuthProperty, value); }
    public double Elevation { get => GetValue(ElevationProperty); set => SetValue(ElevationProperty, value); }
    public RgbColor LightColor { get => GetValue(LightColorProperty); set => SetValue(LightColorProperty, value); }
}
