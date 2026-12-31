using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>Material's look for the core's scroll bars: a rounded thumb in the outline role, without a track or arrows.</summary>
/// <remarks>
/// Compose has only the bar that shows a position (<see cref="MaterialUI.NonInteractiveScrollbar"/>), whose thumb and
/// timing these bars take. They stay the core's to use: the thumb is dragged, and pressing beside it pages.
/// </remarks>
public class MaterialScrollBarPresenter : ScrollBarPresenter
{
    // Source: Scrollbar.kt, NonInteractiveScrollbarNode.draw, tween(ThumbFadeDurationMillis) with FastOutSlowInEasing.
    private static readonly Motion s_fade = Motion.Milliseconds(MaterialScrollbarDefaults.ThumbFadeDurationMillis, MaterialMotion.Legacy);

    /// <inheritdoc/>
    public override float ArrowLength => 0;

    /// <inheritdoc/>
    // Source: NonInteractiveScrollbarDefaults.ThumbMinLength, without the space the core counts with the thumb.
    public override float MinimumThumbLength => MaterialScrollbarDefaults.ThumbMinLength + (2 * ThumbMargin);

    /// <inheritdoc/>
    public override float CollapsedThumbThickness => MaterialScrollbarDefaults.Thickness;

    /// <inheritdoc/>
    // Ours: Compose's bar takes no pointer. Under one it is twice as thick, to be easier to hold.
    public override float ExpandedThumbThickness => 2 * MaterialScrollbarDefaults.Thickness;

    /// <inheritdoc/>
    // Source: NonInteractiveScrollbarDefaults.MainAxisTrackInset. Ours: the core gives the edge beside the bar the same.
    public override float ThumbMargin => MaterialScrollbarDefaults.MainAxisTrackInset;

    /// <inheritdoc/>
    public override TimeSpan HideDelay => TimeSpan.FromMilliseconds(MaterialScrollbarDefaults.ThumbFadeDelayMillis);

    /// <inheritdoc/>
    public override Motion FadeMotion => s_fade;

    /// <summary>Draws nothing: a Material bar has no track.</summary>
    /// <param name="context">Where to draw.</param>
    /// <param name="theme">The bar's theme.</param>
    /// <param name="bar">The bar's state.</param>
    // Source: NonInteractiveScrollbarDefaults.trackColor, unspecified.
    public override void PaintTrack(PaintContext context, Theme theme, in ScrollBarPaint bar)
    {
    }

    /// <inheritdoc/>
    public override void PaintThumb(PaintContext context, Theme theme, in ScrollBarPaint bar)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(theme);
        // The core's token is the outline role in a Material theme (MaterialDesign.SetCoreTokens), and a disabled one has
        // the opacity of disabled content already.
        Color color = theme.Get(bar.IsEnabled ? ScrollBarColors.Thumb : ScrollBarColors.ThumbDisabled);
        // Ours: opaque in high contrast, whose colours are the user's.
        float opacity = bar.IsEnabled && theme.Variant != ThemeVariant.HighContrast ? MaterialScrollbarDefaults.ThumbOpacity : 1;
        Rect thumb = ThumbBounds(bar);
        context.FillQuad(thumb, color.WithAlpha(color.A * opacity * bar.Visibility), default, default,
            new CornerRadii((bar.IsVertical ? thumb.Width : thumb.Height) / 2));
    }
}
