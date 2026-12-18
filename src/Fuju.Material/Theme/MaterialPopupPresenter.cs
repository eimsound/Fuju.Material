// The menu transform origin is adapted from androidx.compose.material3 1.5.0, Copyright (C) 2021 The Android Open
// Source Project, licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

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
        if (popup.Behaviour is MenuBehaviour { Target: MaterialTextFieldNode field } &&
            field.DropdownWidth is { } width && MenuBehaviour.Of(field)?.Popup == popup)
        {
            surface.Width(() =>
            {
                // Track the field's layout and keep the outer padding and transforms of the actual anchor.
                _ = width.Value;
                return popup.AnchorBounds().Width;
            });
        }

        // Source: Menu.kt DropdownMenuContent and DropdownMenuPopupContent: scale 0.8 -> 1 on FastSpatial and alpha 0 -> 1
        // on FastEffects as the menu opens, and the reverse as it closes, about the transform origin
        // calculateTransformOrigin gives: the menu's corner or edge nearest its anchor.
        return surface
            .TransformOrigin(() => MenuOrigin(popup.AnchorBounds(), popup.Placement))
            .Enter(static s => s.Opacity(0).Scale(0.8f), MaterialMotionTokens.SpatialFast)
            .EnterTiming(StyleProperties.Opacity, MaterialMotionTokens.EffectsFast, TimeSpan.Zero)
            .Exit(static s => s.Opacity(0).Scale(0.8f), MaterialMotionTokens.SpatialFast)
            .ExitTiming(StyleProperties.Opacity, MaterialMotionTokens.EffectsFast, TimeSpan.Zero);
    }

    // Source: Menu.kt, calculateTransformOrigin. Read both rectangles in the owner's coordinates, after any flip
    // or slide. On an axis where they overlap, keep the middle of the intersection fixed through the scale.
    private static Point MenuOrigin(Rect anchor, Rect menu) =>
        new(Pivot(anchor.X, anchor.Right, menu.X, menu.Width),
            Pivot(anchor.Y, anchor.Bottom, menu.Y, menu.Height));

    private static float Pivot(float start, float end, float offset, float length)
    {
        if (offset >= end)
            return 0;
        if (offset + length <= start)
            return 1;
        if (length == 0)
            return 0;
        float centre = (Math.Max(start, offset) + Math.Min(end, offset + length)) / 2;
        return (centre - offset) / length;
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
        // between 0 and 1 on FastEffects as it shows and hides.
        surface.Enter(static s => s.Opacity(0).Scale(0.8f), MaterialMotionTokens.SpatialFast)
            .EnterTiming(StyleProperties.Opacity, MaterialMotionTokens.EffectsFast, TimeSpan.Zero)
            .Exit(static s => s.Opacity(0).Scale(0.8f), MaterialMotionTokens.SpatialFast)
            .ExitTiming(StyleProperties.Opacity, MaterialMotionTokens.EffectsFast, TimeSpan.Zero);
}
