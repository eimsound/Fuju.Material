using Fuju.Input;

namespace Fuju.Material;

/// <summary>The scroll under an app bar, including movement consumed inside its bound viewport.</summary>
internal class AppBarContent : NestedScrollConnection
{
    private readonly Signal<Scroller?> _bound = new(null);
    private readonly Signal<float> _nested = new(0);
    private float _before;

    internal Scroller? Scroller => _bound.Peek();

    // Ours: use the viewport's real position for keys, wheels, scrollbar and programmatic changes.
    // The nested pass supplies any distance scrolled inside that viewport by a child.
    internal float ContentOffset => _nested.Value - (_bound.Value?.ScrollOffset.Y ?? 0);

    internal void Use(Scroller scroller)
    {
        if (ReferenceEquals(scroller, Scroller))
            return;
        _nested.Value = 0;
        _bound.Value = scroller;
    }

    public override Point OnPreScroll(Point available, NestedScrollSource source)
    {
        _before = Scroller!.ScrollOffset.Y;
        return default;
    }

    // Source: AppBar.kt and FloatingToolbar.kt, onPostScroll adds consumed.y to contentOffset.
    // Ours: an ordinary viewport has already applied its part of the move. A virtual list
    // publishes its estimated offset only at layout, so let that offset report its movement.
    public override Point OnPostScroll(Point consumed, Point available, NestedScrollSource source)
    {
        if (Scroller is { } view and not ListNode)
        {
            float child = consumed.Y - (_before - view.ScrollOffset.Y);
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
