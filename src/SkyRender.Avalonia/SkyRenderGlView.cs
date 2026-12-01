using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.OpenGL;
using Avalonia.OpenGL.Controls;
using Avalonia.Threading;
using OpenTK;
using OpenTK.Graphics.OpenGL4;
using SkyRender.Viewing;

namespace SkyRender.Avalonia;

/// <summary>
/// A live SkyRender view for an Avalonia window. Create the renderer in <see cref="GlReady"/>, draw
/// in <see cref="RenderFrame"/> with <see cref="Camera"/>, free GL objects in <see cref="GlClosing"/>.
/// All three run on the UI thread with Avalonia's GL context current.
/// </summary>
public class SkyRenderGlView : OpenGlControlBase
{
    private sealed class Bindings(GlInterface gl) : IBindingsContext
    {
        public IntPtr GetProcAddress(string procName) => gl.GetProcAddress(procName);
    }

    private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
    private static readonly object BindingsLock = new();
    private static bool _bindingsLoaded;

    private readonly HashSet<ViewButton> _held = new();
    private OrbitCamera _camera = new();
    private bool _attached;
    private double _lastStart = -1;
    private long _frame;
    private bool _ready;
    private bool _failed;
    private DispatcherTimer? _watchdog;

    public SkyRenderGlView()
    {
        Controls = new ViewCameraControls(_camera, () => _clock.Elapsed.TotalSeconds);
        Focusable = true;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _attached = true;
        _camera.ViewChanged += Invalidate;
        ArmWatchdog();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _attached = false;
        _camera.ViewChanged -= Invalidate;
        DisarmWatchdog();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == BoundsProperty || change.Property == IsVisibleProperty) ArmWatchdog();
    }

    /// <summary>How long a visible, sized view may wait for Avalonia to create its GL context before it reports <see cref="InitError"/>; Avalonia itself only logs a failed context creation. Zero disables the check.</summary>
    public TimeSpan InitTimeout { get; set; } = TimeSpan.FromSeconds(30);

    private void ArmWatchdog()
    {
        if (!_attached || _ready || _failed || InitTimeout <= TimeSpan.Zero) return;
        if (!IsEffectivelyVisible || Bounds.Width < 1 || Bounds.Height < 1)
        {
            DisarmWatchdog();
            return;
        }
        if (_watchdog is not null) return;
        _watchdog = new DispatcherTimer { Interval = InitTimeout };
        _watchdog.Tick += (_, _) =>
        {
            DisarmWatchdog();
            if (!_ready && !_failed && IsEffectivelyVisible) Fail("OpenGL context was not created.");
        };
        _watchdog.Start();
        PeerInitialized += RestartWatchdog;
    }

    private static event Action? PeerInitialized;

    private void RestartWatchdog()
    {
        _watchdog?.Stop();
        _watchdog?.Start();
    }

    private void DisarmWatchdog()
    {
        _watchdog?.Stop();
        _watchdog = null;
        PeerInitialized -= RestartWatchdog;
    }

    private void Fail(string message)
    {
        if (_failed) return;
        _failed = true;
        InitError = message;
        DisarmWatchdog();
        GlFailed?.Invoke(message);
    }

    /// <summary>The camera the built-in controls move.</summary>
    public OrbitCamera Camera
    {
        get => _camera;
        set
        {
            if (_attached) _camera.ViewChanged -= Invalidate;
            _camera = value;
            if (_attached) _camera.ViewChanged += Invalidate;
            Controls.Camera = value;
            Invalidate();
        }
    }

    public ViewCameraControls Controls { get; }

    /// <summary>False to leave the camera alone.</summary>
    public bool ControlsEnabled { get; set; } = true;

    /// <summary>Draw at every display refresh instead of only on change; a host must turn it off for off-screen views.</summary>
    public bool Continuous { get; set; }

    /// <summary>Set when the context cannot run SkyRender's shaders (needs desktop GL 3.3 core).</summary>
    public string? InitError { get; private set; }

    /// <summary>True between a successful <see cref="GlReady"/> and the context going away.</summary>
    public bool IsGlReady => _ready;

    /// <summary>The context's GL_VERSION string, once initialised.</summary>
    public string? GlVersionString { get; private set; }

    public event Action? GlReady;

    /// <summary>Raised once with <see cref="InitError"/> when the context cannot be set up: unsupported version, a <see cref="GlReady"/> handler that threw, or no context within <see cref="InitTimeout"/>.</summary>
    public event Action<string>? GlFailed;
    public event Action<ViewFrame>? RenderFrame;

    public event Action? GlClosing;

    /// <summary>Draw a frame.</summary>
    public void Invalidate() => RequestNextFrameRendering();

    protected override void OnOpenGlInit(GlInterface gl)
    {
        base.OnOpenGlInit(gl);
        _failed = false;
        try
        {
            lock (BindingsLock)
            {
                if (!_bindingsLoaded)
                {
                    GL.LoadBindings(new Bindings(gl));
                    _bindingsLoaded = true;
                }
            }
            GlVersionString = GL.GetString(StringName.Version);
            int major = GL.GetInteger(GetPName.MajorVersion), minor = GL.GetInteger(GetPName.MinorVersion);
            if (GlVersionString is null || GlVersionString.Contains("OpenGL ES", StringComparison.Ordinal) || major < 3 || (major == 3 && minor < 3))
            {
                Fail($"SkyRender needs desktop OpenGL 3.3 core; got '{GlVersionString}'.");
                return;
            }
            InitError = null;
            DisarmWatchdog();
            GlReady?.Invoke();
            _ready = true;
            PeerInitialized?.Invoke();
        }
        catch (Exception ex)
        {
            Fail(ex.Message);
        }
    }

    protected override void OnOpenGlDeinit(GlInterface gl)
    {
        if (_ready)
        {
            _ready = false;
            GlClosing?.Invoke();
        }
        base.OnOpenGlDeinit(gl);
    }

    protected override void OnOpenGlRender(GlInterface gl, int fb)
    {
        if (!_ready || _failed) return;
        double t0 = _clock.Elapsed.TotalMilliseconds;
        var scale = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1.0;
        int w = Math.Max(1, (int)(Bounds.Width * scale)), h = Math.Max(1, (int)(Bounds.Height * scale));
        if (ControlsEnabled) Controls.Advance();

        GL.BindFramebuffer(FramebufferTarget.Framebuffer, fb);
        GL.Viewport(0, 0, w, h);
        var frame = new ViewFrame(w, h, _lastStart < 0 ? 0 : (t0 - _lastStart) / 1000.0, _frame++);
        _lastStart = t0;
        try
        {
            RenderFrame?.Invoke(frame);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine("SkyRenderGlView: frame skipped: " + ex);
            return;
        }

        if (Continuous || Controls.IsFlying) RequestNextFrameRendering();
    }

    private static ViewButton ButtonOf(PointerPointProperties p) => p.PointerUpdateKind switch
    {
        PointerUpdateKind.RightButtonPressed or PointerUpdateKind.RightButtonReleased => ViewButton.Right,
        PointerUpdateKind.MiddleButtonPressed or PointerUpdateKind.MiddleButtonReleased => ViewButton.Middle,
        _ => ViewButton.Left,
    };

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Focus();
        if (_held.Count == 0) e.Pointer.Capture(this);
        var button = ButtonOf(e.GetCurrentPoint(this).Properties);
        _held.Add(button);
        var p = e.GetPosition(this);
        if (ControlsEnabled) Controls.PointerDown(button, (float)p.X, (float)p.Y);
        e.Handled = ControlsEnabled;
        Invalidate();
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var p = e.GetPosition(this);
        if (ControlsEnabled && Controls.PointerMove((float)p.X, (float)p.Y, (float)Bounds.Height)) Invalidate();
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        var button = ButtonOf(e.GetCurrentPoint(this).Properties);
        _held.Remove(button);
        if (ControlsEnabled) Controls.PointerUp(button);
        if (_held.Count == 0) e.Pointer.Capture(null);
        Invalidate();
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _held.Clear();
        Controls.ReleaseAll();
    }

    // One wheel notch is Delta.Y of 1; the camera counts 120 per notch, as WPF reports.
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (ControlsEnabled) Controls.Wheel((float)(e.Delta.Y * 120));
        e.Handled = ControlsEnabled;
        Invalidate();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (ControlsEnabled && FlyKeyOf(e) is { } fly)
        {
            Controls.KeyDown(fly);
            e.Handled = true;
            Invalidate();
        }
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (ControlsEnabled && FlyKeyOf(e) is { } fly)
        {
            Controls.KeyUp(fly);
            e.Handled = true;
        }
    }

    protected override void OnLostFocus(global::Avalonia.Interactivity.RoutedEventArgs e)
    {
        base.OnLostFocus(e);
        Controls.ReleaseAll();
    }

    private static FlyKey? FlyKeyOf(KeyEventArgs e) => e.KeyModifiers.HasFlag(KeyModifiers.Control) || e.KeyModifiers.HasFlag(KeyModifiers.Alt) ? null : e.Key switch
    {
        Key.W => FlyKey.Forward, Key.S => FlyKey.Back, Key.A => FlyKey.Left, Key.D => FlyKey.Right,
        Key.E => FlyKey.Up, Key.Q => FlyKey.Down, Key.LeftShift or Key.RightShift => FlyKey.Fast,
        _ => null,
    };
}
