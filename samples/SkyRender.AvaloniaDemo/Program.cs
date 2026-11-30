using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.OpenGL;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using SkyRender;
using SkyRender.Avalonia;
using SkyRender.Viewing;

namespace SkyRender.AvaloniaDemo;

internal static class Program
{
    internal static bool Smoke;
    internal static int ExitCode = 1;
    internal static bool Finished;

    [STAThread]
    public static int Main(string[] args)
    {
        Smoke = args.Contains("--smoke");
        var gl33 = new[] { new GlVersion(GlProfileType.OpenGL, 3, 3) };
        AppBuilder.Configure<DemoApp>()
            .UsePlatformDetect()
            .With(new X11PlatformOptions { GlProfiles = gl33, GlxRendererBlacklist = [] })
            .With(new Win32PlatformOptions { RenderingMode = [Win32RenderingMode.Wgl], WglProfiles = gl33 })
            .StartWithClassicDesktopLifetime(args);
        return ExitCode;
    }
}

internal sealed class DemoApp : Application
{
    public override void Initialize() => Styles.Add(new FluentTheme());

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new Window { Title = "SkyRender Avalonia demo", Width = 640, Height = 480, Content = new CubeView() };
        base.OnFrameworkInitializationCompleted();
    }
}

internal sealed class CubeView : SkyRenderGlView
{
    private static readonly Vector3 Clear = new(0.1f, 0.2f, 0.3f);
    private const int SmokeFrames = 5;
    private const int Tolerance = 2;
    private GlRenderer? _renderer;
    private GlMesh? _cube;
    private int _texture;

    public CubeView()
    {
        Camera.Target = Vector3.Zero;
        Camera.Distance = 6f;
        Camera.Azimuth = 35f;
        Camera.Elevation = 25f;
        Camera.MinDistance = 1f;
        GlReady += () =>
        {
            _renderer = new GlRenderer { ClearColor = Clear };
            _renderer.Initialize(ModuleResourceLocator.ShaderDirectory);
            _cube = MakeCube();
            _texture = GL.GenTexture();
            GL.BindTexture(TextureTarget.Texture2D, _texture);
            GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgba8, 1, 1, 0, PixelFormat.Rgba, PixelType.UnsignedByte, new byte[] { 230, 150, 60, 255 });
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Nearest);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Nearest);
            _cube.DiffuseTexture = _texture;
            _renderer.AddMesh(_cube);
        };
        RenderFrame += f => _renderer!.Render(Camera, f.Width, f.Height);
        GlClosing += () =>
        {
            _cube?.Dispose();
            GL.DeleteTexture(_texture);
            _renderer?.Dispose();
        };
        if (Program.Smoke)
        {
            Continuous = true;
            RenderFrame += SmokeCheck;
            var started = DateTime.UtcNow;
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            timer.Tick += (_, _) =>
            {
                if (InitError is not null) Finish(1, $"SMOKE FAIL init: {InitError}");
                else if (DateTime.UtcNow - started > TimeSpan.FromSeconds(10)) Finish(1, $"SMOKE FAIL timeout: {_frames} of {SmokeFrames} frames");
            };
            timer.Start();
        }
    }

    private int _frames;

    private static void Finish(int code, string line)
    {
        if (Program.Finished) return;
        Program.Finished = true;
        Program.ExitCode = code;
        Console.WriteLine(line);
        Dispatcher.UIThread.Post(() => ((IClassicDesktopStyleApplicationLifetime)Application.Current!.ApplicationLifetime!).Shutdown());
    }

    private void SmokeCheck(ViewFrame f)
    {
        if (++_frames < SmokeFrames) return;
        var vp = new int[4];
        GL.GetInteger(GetPName.Viewport, vp);
        int w = vp[2], h = vp[3];
        var px = new byte[w * h * 4];
        GL.ReadPixels(0, 0, w, h, PixelFormat.Rgba, PixelType.UnsignedByte, px);
        byte r = px[0], g = px[1], b = px[2];
        int centre = (h / 2 * w + w / 2) * 4;
        int cube = 0;
        for (int i = 0; i < px.Length; i += 4)
            if (!Near(px[i], px[i + 1], px[i + 2], r, g, b)) cube++;
        var want = _renderer!.ImageSpace?.Apply(Clear) ?? Clear;
        var expected = ((int)MathF.Round(want.X * 255), (int)MathF.Round(want.Y * 255), (int)MathF.Round(want.Z * 255));
        bool cornerOk = Near(r, g, b, expected.Item1, expected.Item2, expected.Item3);
        bool cubeOk = cube > 1000 && !Near(px[centre], px[centre + 1], px[centre + 2], r, g, b);
        if (Environment.GetEnvironmentVariable("SKYRENDER_SMOKE_RGBA") is { Length: > 0 } dump)
            File.WriteAllBytes(dump, px);
        Finish(cornerOk && cubeOk ? 0 : 1,
            $"SMOKE {(cornerOk && cubeOk ? "PASS" : "FAIL")} gl='{GlVersionString}' size={w}x{h} frames={_frames} " +
            $"corner=({r},{g},{b}) expected={expected} centre=({px[centre]},{px[centre + 1]},{px[centre + 2]}) cubePixels={cube}");
    }

    private static bool Near(int r1, int g1, int b1, int r2, int g2, int b2) =>
        Math.Abs(r1 - r2) <= Tolerance && Math.Abs(g1 - g2) <= Tolerance && Math.Abs(b1 - b2) <= Tolerance;

    private static GlMesh MakeCube()
    {
        var pos = new List<System.Numerics.Vector3>();
        var nrm = new List<System.Numerics.Vector3>();
        var idx = new List<int>();
        (System.Numerics.Vector3 n, System.Numerics.Vector3 u, System.Numerics.Vector3 v)[] faces =
        [
            (new(1, 0, 0), new(0, 0, -1), new(0, 1, 0)), (new(-1, 0, 0), new(0, 0, 1), new(0, 1, 0)),
            (new(0, 1, 0), new(1, 0, 0), new(0, 0, -1)), (new(0, -1, 0), new(1, 0, 0), new(0, 0, 1)),
            (new(0, 0, 1), new(1, 0, 0), new(0, 1, 0)), (new(0, 0, -1), new(-1, 0, 0), new(0, 1, 0)),
        ];
        foreach (var (n, u, v) in faces)
        {
            int b = pos.Count;
            foreach (var (su, sv) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
            {
                pos.Add(n + u * su + v * sv);
                nrm.Add(n);
            }
            idx.AddRange([b, b + 1, b + 2, b, b + 2, b + 3]);
        }
        var uv = new System.Numerics.Vector2[pos.Count];
        var zero = new System.Numerics.Vector3[pos.Count];
        var mesh = new GlMesh();
        mesh.Upload(GlMeshFactory.Interleave(pos.ToArray(), nrm.ToArray(), uv, zero, zero), idx.ToArray());
        return mesh;
    }
}
