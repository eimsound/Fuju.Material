using Fuju.Input;

namespace Fuju.Material;

/// <summary>The scroll under an app bar, including movement consumed inside its bound viewport.</summary>
internal class AppBarContent(Scroller scroller) : NestedScrollConnection
{
    private readonly Signal<float> _nested = new(0);
    private float _before;

    internal Scroller Scroller { get; } = scroller;

    // Ours: use the viewport's real position for keys, wheels, scrollbar and programmatic changes.
    // The nested pass supplies any distance scrolled inside that viewport by a child.
    internal float ContentOffset => _nested.Value - Scroller.ScrollOffset.Y;

    public override Point OnPreScroll(Point available, NestedScrollSource source)
    {
        _before = Scroller.ScrollOffset.Y;
        return default;
    }

    // Source: AppBar.kt and FloatingToolbar.kt, onPostScroll adds consumed.y to contentOffset.
    // Ours: an ordinary viewport has already applied its part of the move. A virtual list
    // publishes its estimated offset only at layout, so let that offset report its movement.
    public override Point OnPostScroll(Point consumed, Point available, NestedScrollSource source)
    {
        // Ours: a wheel reaches this pass after the viewport has moved, with no pre-scroll, and
        // only from this viewport or one across it. Its movement is already in the scroll offset.
        if (Scroller is not ListNode && source != NestedScrollSource.Wheel)
        {
            // Match the viewport's single addition. Subtracting its two rounded offsets
            // first would accumulate a fictitious child scroll on every fractional step.
            float child = Scroller.ScrollOffset.Y - (_before - consumed.Y);
            if (child != 0)
            {
                _nested.Value = _nested.Peek() + child;
                OnChildMoved(child);
            }
        }
        return default;
    }

    protected virtual void OnChildMoved(float delta) { }
}
