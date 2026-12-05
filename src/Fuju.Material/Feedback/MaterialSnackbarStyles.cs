using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>The shared surface style of a Material snackbar.</summary>
public static class MaterialSnackbarStyles
{
    private static Style? s_surface;

    // Source: SnackbarTokens.ContainerElevation is level 3 (6 dp). Ours: desktop shadow approximation.
    /// <summary>The snackbar's surface: the inverse-surface background and the level-3 shadow.</summary>
    public static Style Surface => s_surface ??= BuildSurface();

    private static Style BuildSurface()
    {
        var shadow = new Elevation(
            new Shadow(0, 2, new Color(0, 0, 0, 0.30f)), // Ours: ambient shadow approximation.
            new Shadow(1, 3, new Color(0, 0, 0, 0.15f))); // Ours: directional shadow approximation.
        var style = new Style().Shadow(shadow);
        style.Freeze();
        return style;
    }
}
