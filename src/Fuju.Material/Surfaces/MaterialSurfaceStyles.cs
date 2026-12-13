using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>The styles a surface's shell carries: the focus ring every state shares.</summary>
public static class MaterialSurfaceStyles
{
    private static Style? s_frame;

    /// <summary>The inset focus ring a focused surface shows.</summary>
    public static Style Frame => s_frame ??= MaterialStyle.Freeze(NewFrame());

    /// <summary>
    /// The frame of a surface: <see cref="Frame"/>, the content role everything inside inherits when the surface has
    /// one, and the shadow when it casts one from its style.
    /// </summary>
    internal static Style FrameWith(Elevation shadow, ColorToken content)
    {
        Style style = NewFrame();
        if (content.IsDefined)
            style.Foreground(content);
        if (shadow.IsVisible)
            style.Shadow(shadow);
        return MaterialStyle.Freeze(style);
    }

    private static Style NewFrame() => new Style().FocusVisible(static style => style.FocusVisual());
}
