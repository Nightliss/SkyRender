namespace SkyRender.Viewing;

/// <summary>One frame to draw: the framebuffer's size in pixels, the time since the previous
/// frame began, and the frame's number.</summary>
public readonly record struct ViewFrame(int Width, int Height, double DeltaSeconds, long Number);
