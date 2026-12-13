using Fuju.Controls;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>Material's surface for the core's flyouts and tooltips, and the motion and placement of its menus.</summary>
/// <remarks>
/// A menu's own surface is <see cref="MaterialMenuPresenter.Surface"/>. <see cref="Surface"/> is what a core flyout and
/// a text edit bar take; Compose has neither, so its outline and corner are this package's.
/// </remarks>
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

    /// <summary>The gap between a menu and the node it opens from: none.</summary>
    // Source: internal/MenuPosition.kt, DropdownMenuPositionProvider and ExposedDropdownMenuPositionProvider: a menu's top
    // is at its anchor's bottom (topToAnchorBottom) with DropdownMenu's default offset of 0. The core gives one gap to
    // menus and flyouts alike, so a core flyout opens against its target as well.
    public override float TargetGap => 0;

    /// <inheritdoc/>
    public override Node AnimateMenu(Node surface, PopupNode popup)
    {
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentNullException.ThrowIfNull(popup);
        // Source: ExposedDropdownMenu.kt, exposedDropdownSize(matchAnchorWidth = true): the menu is as wide as its anchor.
        if (MaterialMenuStyles.MatchesAnchorWidth(popup) && popup.AnchorBounds().Width is > 0 and var width)
            surface.Width(width);

        // Source: Menu.kt DropdownMenuContent and DropdownMenuPopupContent: scale 0.8 -> 1 on FastSpatial and alpha 0 -> 1
        // on FastEffects as the menu opens, and the reverse as it closes, about the transform origin
        // calculateTransformOrigin gives: the menu's corner or edge nearest its anchor.
        // Ours: Fuju 0.1.0-preview.16's Enter and Exit take a timed motion, not a spring, and its Scale is about the
        // node's centre (TransformOrigin is not in that release; PopupNode.Side already gives the side the origin needs).
        // So the same two targets run over ThemeMotion.Enter (250 ms) and ThemeMotion.Exit (167 ms) about the centre.
        return surface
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

    /// <inheritdoc/>
    public override Node AnimateToolTip(Node surface) =>
        // Source: Tooltip.kt, Modifier.animateTooltip: a tooltip scales between 0.8 and 1 on FastSpatial and fades
        // between 0 and 1 on FastEffects as it shows and hides. Ours: Fuju's Enter and Exit take a timed motion and no
        // spring, so the same two targets run on the theme's enter and exit motions.
        surface.Enter(static s => s.Opacity(0).Scale(0.8f)).Exit(static s => s.Opacity(0).Scale(0.8f));
}
