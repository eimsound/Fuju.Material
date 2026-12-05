using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>The styles a surface's shell carries: the focus ring every state shares.</summary>
public static class MaterialSurfaceStyles
{
    private static Style? s_frame;

    /// <summary>The inset focus ring a focused surface shows.</summary>
    public static Style Frame => s_frame ??= CreateFrame();

    private static Style CreateFrame()
    {
        Style frame = new Style().FocusVisible(static style => style.FocusVisual());
        frame.Freeze();
        return frame;
    }
}
