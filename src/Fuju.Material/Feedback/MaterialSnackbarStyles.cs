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
        // (6 dp), in MaterialElevation's shadow for the level.
        Elevation shadow = MaterialElevation.Level3Shadow;
        var style = new Style().Shadow(shadow);
        style.Freeze();
        return style;
    }
}
