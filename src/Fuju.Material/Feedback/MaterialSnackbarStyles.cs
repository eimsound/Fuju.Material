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

    /// <summary>The snackbar's surface: its level 3 shadow.</summary>
    public static Style Surface => s_surface ??= BuildSurface();

    private static Style BuildSurface()
    {
        // Source: Snackbar.kt, Snackbar: shadowElevation = SnackbarTokens.ContainerElevation, ElevationTokens.Level3
        // (6 dp). Ours: the shadow that stands for 6 dp is the package's, the one a resting FAB casts at the same level.
        Elevation shadow = MaterialFabStyles.Level3;
        var style = new Style().Shadow(shadow);
        style.Freeze();
        return style;
    }
}
