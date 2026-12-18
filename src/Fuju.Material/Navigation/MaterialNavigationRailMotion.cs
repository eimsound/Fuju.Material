using Fuju.Animation;

namespace Fuju.Material;

/// <summary>
/// Where a wide navigation rail is between collapsed (0) and expanded (1): one value for its width and one for its
/// destinations, which the reference animates separately.
/// </summary>
/// <remarks>
/// Source: WideNavigationRail.kt, WideNavigationRailLayout animates the rail's width on
/// MotionSchemeKeyTokens.DefaultSpatial, or FastSpatial for a modal rail, and its item spacing and item height on
/// DefaultSpatial; NavigationItem.kt, AnimatedNavigationItem animates each item's iconPositionProgress on DefaultSpatial.
/// The values are fractions of the way rather than the reference's dp, which a spring moves identically.
/// </remarks>
internal sealed class MaterialNavigationRailMotion(bool expanded, bool modal)
{
    private readonly Signal<int> _attached = new(0);
    private readonly Signal<bool> _expanded = new(expanded);
    private Animated<float>? _width;
    private Animated<float>? _items;
    private Node? _node;

    /// <summary>Whether the rail is heading for its expanded form; tracked.</summary>
    public bool Expanded => _expanded.Value;

    /// <summary>Whether the rail is heading for its expanded form, read without tracking, as a layout reads it.</summary>
    public bool ExpandedNow => Reactive.Untracked(() => _expanded.Value);

    /// <summary>The width's fraction of the way; tracked, and past 1 while a spring overshoots.</summary>
    public float Width
    {
        get
        {
            _ = _attached.Value;
            return Math.Max(0, _width?.Value ?? (_expanded.Value ? 1 : 0));
        }
    }

    /// <summary>The destinations' fraction of the way; tracked, and never below 0, as the reference coerces it.</summary>
    public float Items
    {
        get
        {
            _ = _attached.Value;
            return Math.Max(0, _items?.Value ?? (_expanded.Value ? 1 : 0));
        }
    }

    /// <summary>Starts the values on the clock of the rail's window; the springs come from the rail's theme.</summary>
    public void Attach(Node rail)
    {
        _node = rail;
        AnimationClock? clock = rail.WindowHost?.Clock;
        float at = ExpandedNow ? 1 : 0;
        _width = Animated.Create(at, clock);
        _items = Animated.Create(at, clock);
        _attached.Value++;
    }

    /// <summary>Stops the values when the rail leaves its window.</summary>
    public void Detach()
    {
        _width?.Stop();
        _items?.Stop();
        _width = _items = null;
        _attached.Value++;
    }

    /// <summary>Heads for a form.</summary>
    /// <param name="expanded">The form.</param>
    /// <param name="animate">Whether to move there on the springs rather than at once.</param>
    /// <returns>Whether the rail arrived, rather than being sent elsewhere on the way.</returns>
    public async Task<bool> MoveTo(bool expanded, bool animate)
    {
        _expanded.Value = expanded;
        float target = expanded ? 1 : 0;
        if (_width is not { } width || _items is not { } items)
            return true;
        if (!animate)
        {
            width.SnapTo(target);
            items.SnapTo(target);
            return true;
        }

        _ = items.AnimateTo(target, MaterialMotionTokens.SpatialDefault.At(_node));
        return await width.AnimateTo(target, (modal ? MaterialMotionTokens.SpatialFast : MaterialMotionTokens.SpatialDefault).At(_node));
    }
}
