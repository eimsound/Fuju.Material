using Fuju.Animation;

namespace Fuju.Material;

/// <summary>The state of a carousel: the item it shows, and jumps and animated scrolls to another item.</summary>
/// <remarks>
/// <para>
/// Source: carousel/CarouselState.kt, <c>CarouselState</c>: <c>currentItem</c>, <c>scrollToItem</c> and
/// <c>animateScrollToItem</c>. Give it to one carousel at a time; a carousel it is given to later takes it over.
/// </para>
/// <para>
/// Ours: the number of items is given to the carousel, with its items, and is read here as
/// <see cref="ItemCount"/>; the source's state takes it. A state starts on a whole item, without the source's
/// <c>currentItemOffsetFraction</c>.
/// </para>
/// </remarks>
public sealed class MaterialCarouselState
{
    private readonly Signal<int> _currentItem;
    private readonly Signal<int> _itemCount = new(0);
    private ICarouselScroller? _carousel;
    private int _requested;

    /// <summary>Creates the state of a carousel.</summary>
    /// <param name="currentItem">The item the carousel starts on; it is clamped to the items there are.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="currentItem"/> is negative.</exception>
    public MaterialCarouselState(int currentItem = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(currentItem);
        _requested = currentItem;
        _currentItem = new Signal<int>(currentItem);
    }

    /// <summary>The item whose rest position is nearest where the carousel is. It changes during a scroll, by a
    /// gesture or an animation, and reading it is tracked.</summary>
    /// <remarks>Source: CarouselState.kt, <c>currentItem</c>, which is the pager's <c>currentPage</c>.</remarks>
    public int CurrentItem => _currentItem.Value;

    /// <summary>The number of items of the carousel the state is given to, or zero before it is shown. Reading it is
    /// tracked.</summary>
    public int ItemCount => _itemCount.Value;

    /// <summary>Moves the carousel to rest on an item at once.</summary>
    /// <remarks>Source: CarouselState.kt, <c>scrollToItem</c>. An item past the last is the last item. Before the
    /// carousel is shown, this is the item it starts on.</remarks>
    /// <param name="item">The index of the item.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="item"/> is negative.</exception>
    public void ScrollToItem(int item)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(item);
        if (_carousel is { } carousel)
        {
            carousel.JumpTo(item);
            return;
        }

        _requested = item;
        _currentItem.Value = item;
    }

    /// <summary>Scrolls the carousel to rest on an item, on a spring.</summary>
    /// <remarks>
    /// Source: CarouselState.kt, <c>animateScrollToItem</c>, whose default is <c>spring()</c>, and
    /// foundation pager/PagerState.kt, <c>animateScrollToPage</c>: an item more than a screen of items away is first
    /// jumped to within a screen of it, so the items between are not built. Before the carousel is shown, this moves
    /// it as <see cref="ScrollToItem"/> does.
    /// </remarks>
    /// <param name="item">The index of the item; an index past the last is the last item.</param>
    /// <param name="animationSpec">The spring to move on; by default a critically damped spring of medium
    /// stiffness.</param>
    /// <returns>A task that completes when the carousel comes to rest: with <see langword="true"/> on the item, or
    /// <see langword="false"/> when a gesture, another scroll or the carousel's removal stopped it first.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="item"/> is negative.</exception>
    public Task<bool> AnimateScrollToItem(int item, Spring? animationSpec = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(item);
        if (_carousel is { } carousel)
        {
            // Source: animation/core/AnimationSpec.kt, spring(): DampingRatioNoBouncy, StiffnessMedium and Float's
            // visibility threshold of 0.01.
            return carousel.AnimateTo(item, animationSpec ?? new Spring(1500, 1, .01f));
        }

        ScrollToItem(item);
        return Task.FromResult(true);
    }

    /// <summary>The item a carousel taking this state starts on.</summary>
    internal int TakeRequested() => _requested;

    internal void Attach(ICarouselScroller carousel, int itemCount)
    {
        _carousel = carousel;
        _itemCount.Value = itemCount;
    }

    internal void Detach(ICarouselScroller carousel)
    {
        if (_carousel != carousel)
        {
            return;
        }

        _carousel = null;
        _requested = Reactive.Untracked(() => _currentItem.Value);
    }

    internal void SetCurrentItem(ICarouselScroller carousel, int item)
    {
        if (_carousel == carousel && Reactive.Untracked(() => _currentItem.Value) != item)
        {
            _currentItem.Value = item;
        }
    }

    internal void SetItemCount(ICarouselScroller carousel, int count)
    {
        if (_carousel == carousel && Reactive.Untracked(() => _itemCount.Value) != count)
        {
            _itemCount.Value = count;
        }
    }
}

/// <summary>What a carousel does for its <see cref="MaterialCarouselState"/>.</summary>
internal interface ICarouselScroller
{
    void JumpTo(int item);

    Task<bool> AnimateTo(int item, Spring spring);
}
