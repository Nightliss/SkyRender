using System;

namespace SkyRender.Character;

/// <summary>An 8-bit-per-channel colour, the portable stand-in for a UI toolkit's colour type.</summary>
public readonly record struct RgbColor(byte R, byte G, byte B)
{
    public static RgbColor FromVector3(OpenTK.Mathematics.Vector3 v) => new(
        (byte)Math.Clamp((int)Math.Round(v.X * 255f), 0, 255),
        (byte)Math.Clamp((int)Math.Round(v.Y * 255f), 0, 255),
        (byte)Math.Clamp((int)Math.Round(v.Z * 255f), 0, 255));

    public OpenTK.Mathematics.Vector3 ToVector3() => new(R / 255f, G / 255f, B / 255f);
}
