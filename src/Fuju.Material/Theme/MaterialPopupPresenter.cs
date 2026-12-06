using Fuju.Controls;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>Material's minimal surface treatment for core popups.</summary>
public class MaterialPopupPresenter : PopupPresenter
{
    private Style? _surface;

    /// <inheritdoc/>
    public override Style Surface => _surface ??= Frozen(new Style()
        .Background(ThemeColors.Surface)
        .Border(1, ThemeColors.SurfaceBorder)
        .Foreground(ThemeColors.Foreground)
        .BackgroundInsideBorder()
        .CornerRadius(MaterialCorners.Small)
        .Elevation(ThemeElevation.Popup));

    /// <inheritdoc/>
    public override Node AnimateMenu(Node surface, PopupNode popup)
    {
        // Every menu this design draws, including the core's .MenuFlyout, takes the Material surface and motion;
        // MaterialMenus.Attach(..., variant) only picks the vibrant treatment over the standard one.
        // Source: Menu.kt DropdownMenu: scale 0.8 -> 1 on FastSpatial and alpha 0 -> 1 on FastEffects as it opens, and
        // the reverse as it closes. Ours: Fuju's Enter/Exit take a timed motion and scale about the node's centre, so the
        // same two targets run on 250 ms in and 167 ms out rather than the reference's springs about the anchor corner.
        MaterialMenus.Variant variant = MaterialMenuStyles.TryGet(popup, out var registered)
            ? registered
            : MaterialMenus.Variant.Standard;
        return surface.Style(variant == MaterialMenus.Variant.Vibrant ? MaterialMenuStyles.Vibrant : MaterialMenuStyles.Standard)
            .Enter(static s => s.Opacity(0).Scale(0.8f))
            .Exit(static s => s.Opacity(0).Scale(0.8f));
    }

    /// <inheritdoc/>
    /// <remarks>
    /// A plain tooltip has no shadow (<c>Tooltip.kt</c>'s <c>shadowElevation</c> is <c>0.dp</c>), so its window needs no
    /// room around the surface. That matters because the core opens a pointer tooltip above a square that reaches 20 px
    /// below the pointer: a shadow margin wider than that puts the popup's window under the pointer, the pointer leaves
    /// the node for the window's margin, and the tooltip closes and reopens in a loop.
    /// </remarks>
    public override float ToolTipShadowMargin => 0;

    /// <inheritdoc/>
    public override Node ToolTip(Node content) => MaterialTooltipStyles.Plain(content);
}
