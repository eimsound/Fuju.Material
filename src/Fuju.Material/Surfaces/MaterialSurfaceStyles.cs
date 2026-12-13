using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>The styles a surface's shell carries: the focus ring every state shares.</summary>
public static class MaterialSurfaceStyles
{
    private static Style? s_frame;

    /// <summary>The inset focus ring a focused surface shows.</summary>
    public static Style Frame => s_frame ??= MaterialStyle.Freeze(NewFrame());

    /// <summary>The frame of a surface that casts a shadow from its style: <see cref="Frame"/> and the shadow.</summary>
    internal static Style FrameWith(Elevation shadow) =>
        shadow.IsVisible ? MaterialStyle.Freeze(NewFrame().Shadow(shadow)) : Frame;

    private static Style NewFrame() => new Style().FocusVisible(static style => style.FocusVisual());
}
