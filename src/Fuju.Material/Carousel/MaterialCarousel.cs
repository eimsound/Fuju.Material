using Fuju;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Input;
using Fuju.Platform;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>How a carousel comes to rest after it is scrolled.</summary>
/// <remarks>Source: carousel/Carousel.kt, <c>CarouselDefaults.singleAdvanceFlingBehavior</c>,
/// <c>multiBrowseFlingBehavior</c> and <c>noSnapFlingBehavior</c>.</remarks>
public enum MaterialCarouselFling
{
    /// <summary>A fling moves to the next or the previous item and no further.</summary>
    SingleAdvance,

    /// <summary>A fling runs its course, and the carousel then settles on an item.</summary>
    MultiBrowse,

    /// <summary>The carousel stays where the scroll leaves it.</summary>
    None,
}

/// <summary>The Material carousels: keyline carousels that mask their items, and plain lists of cards.</summary>
/// <remarks>
/// <para>
/// Source: carousel/Carousel.kt, <c>HorizontalMultiBrowseCarousel</c>, <c>HorizontalUncontainedCarousel</c> and
/// <c>HorizontalCenteredHeroCarousel</c>. Every item is measured once at the large size and shown through a mask
/// whose size and position follow the keylines; the mask is the item's node, so its bounds, its hit area and its
/// focus are what is seen.
/// </para>
/// <para>
/// Ours: the equal-width snapping list, the mixed-width list and the full-screen form have no counterpart in the
/// source; they are lists of cards that share the carousel's settling.
/// </para>
/// </remarks>
public static class MaterialCarousel
{
    private enum KeylineForm
    {
        MultiBrowse,
        Uncontained,
        CenteredHero,
    }

    /// <summary>Creates an equal-card horizontal list that settles on a card.</summary>
    /// <param name="items">Carousel item nodes, in reading order.</param>
    /// <param name="itemWidth">Stable width shared by every card in logical pixels.</param>
    /// <param name="accessibleName">Accessible name for the carousel region.</param>
    /// <param name="itemSpacing">Gap between items.</param>
    /// <param name="state">The state that reports and moves the item shown.</param>
    /// <param name="userScrollEnabled">Whether the user may scroll the carousel; by default always.</param>
    internal static Node Horizontal(MaterialCarouselItems items, float itemWidth = 140,
        string? accessibleName = null, float itemSpacing = 8, MaterialCarouselState? state = null,
        Func<bool>? userScrollEnabled = null)
    {
        Validate(items, accessibleName, itemSpacing);
        if (!float.IsFinite(itemWidth) || itemWidth <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(itemWidth), "Card width must be finite and positive.");
        }

        return Create(items, accessibleName, MaterialCarouselFling.MultiBrowse, default,
            cells => new ListStrip(cells, itemWidth, itemSpacing, panes: null, itemWidths: null, fullScreen: false),
            parallaxCornerRadius: null, state: state, userScrollEnabled: userScrollEnabled);
    }

    /// <summary>Free-scrolling list whose items keep their own widths, for a mixed-aspect row.</summary>
    /// <remarks>Ours: the source's carousels give every item one width; a row of mixed aspects is a list whose items
    /// take the source's parallax scroll effect (carousel/CarouselParallaxScrollEffect.kt).</remarks>
    internal static Node HorizontalMixed(Node[] items, float[] itemWidths, string? accessibleName = null,
        float itemSpacing = 8, float itemCornerRadius = 0, MaterialCarouselState? state = null,
        Func<bool>? userScrollEnabled = null)
    {
        Validate(items, accessibleName, itemSpacing);
        ArgumentNullException.ThrowIfNull(itemWidths);
        if (itemWidths.Length != items.Length)
        {
            throw new ArgumentException("Every item needs its own width.", nameof(itemWidths));
        }

        for (int i = 0; i < itemWidths.Length; i++)
        {
            if (!float.IsFinite(itemWidths[i]) || itemWidths[i] <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(itemWidths),
                    "Item widths must be finite and positive.");
            }
        }

        ValidateCornerRadius(itemCornerRadius);
        MaterialCarouselParallaxPane[] panes = new MaterialCarouselParallaxPane[items.Length];
        return Create(items, accessibleName, MaterialCarouselFling.None, default,
            cells => new ListStrip(cells, 0, itemSpacing, panes, itemWidths, fullScreen: false),
            itemCornerRadius, panes, state: state, userScrollEnabled: userScrollEnabled);
    }

    /// <summary>Edge-to-edge list whose items fill its width and settle one at a time.</summary>
    /// <remarks>Ours: the Material 3 guidelines' full-screen carousel, a 16 dp gap and a page per item; the source
    /// has no full-screen form.</remarks>
    internal static Node HorizontalFullScreen(MaterialCarouselItems items, string? accessibleName = null, float itemSpacing = 16,
        MaterialCarouselState? state = null, Func<bool>? userScrollEnabled = null)
    {
        Validate(items, accessibleName, itemSpacing);
        return Create(items, accessibleName, MaterialCarouselFling.SingleAdvance, default,
            cells => new ListStrip(cells, 0, itemSpacing, panes: null, itemWidths: null, fullScreen: true),
            parallaxCornerRadius: null, state: state, userScrollEnabled: userScrollEnabled);
    }

    /// <summary>Carousel of large items followed by a medium and a small one.</summary>
    internal static Node HorizontalMultiBrowse(MaterialCarouselItems items, float preferredItemWidth, string? accessibleName,
        float itemSpacing, float minSmallItemWidth, float maxSmallItemWidth, Insets contentPadding,
        float itemCornerRadius, MaterialCarouselFling fling, MaterialCarouselState? state = null,
        Func<bool>? userScrollEnabled = null) =>
        CreateKeyline(items, KeylineForm.MultiBrowse, preferredItemWidth, accessibleName, itemSpacing,
            minSmallItemWidth, maxSmallItemWidth, contentPadding, itemCornerRadius, fling, state, userScrollEnabled);

    /// <summary>Carousel of whole items of one width with the last one cut off.</summary>
    internal static Node HorizontalUncontained(MaterialCarouselItems items, float itemWidth, string? accessibleName,
        float itemSpacing, Insets contentPadding, float itemCornerRadius, MaterialCarouselFling fling,
        MaterialCarouselState? state = null, Func<bool>? userScrollEnabled = null) =>
        CreateKeyline(items, KeylineForm.Uncontained, itemWidth, accessibleName, itemSpacing,
            MaterialCarouselKeylines.MinSmallItemSize, MaterialCarouselKeylines.MaxSmallItemSize, contentPadding,
            itemCornerRadius, fling, state, userScrollEnabled);

    /// <summary>Carousel of one large item with a small item on each side.</summary>
    internal static Node HorizontalCenteredHero(MaterialCarouselItems items, float? preferredItemWidth, string? accessibleName,
        float itemSpacing, float minSmallItemWidth, float maxSmallItemWidth, Insets contentPadding,
        float itemCornerRadius, MaterialCarouselFling fling, MaterialCarouselState? state = null,
        Func<bool>? userScrollEnabled = null) =>
        CreateKeyline(items, KeylineForm.CenteredHero, preferredItemWidth, accessibleName, itemSpacing,
            minSmallItemWidth, maxSmallItemWidth, contentPadding, itemCornerRadius, fling, state, userScrollEnabled);

    private static Node CreateKeyline(MaterialCarouselItems items, KeylineForm form, float? preferredItemWidth,
        string? accessibleName, float itemSpacing, float minSmallItemWidth, float maxSmallItemWidth,
        Insets contentPadding, float itemCornerRadius, MaterialCarouselFling fling, MaterialCarouselState? state,
        Func<bool>? userScrollEnabled)
    {
        Validate(items, accessibleName, itemSpacing);
        if (preferredItemWidth is { } width && (!float.IsFinite(width) || width <= 0))
        {
            throw new ArgumentOutOfRangeException(nameof(preferredItemWidth),
                "The item width must be finite and positive.");
        }

        if (!float.IsFinite(minSmallItemWidth) || minSmallItemWidth < 0 || !float.IsFinite(maxSmallItemWidth) ||
            maxSmallItemWidth < minSmallItemWidth)
        {
            throw new ArgumentOutOfRangeException(nameof(minSmallItemWidth),
                "The small item widths must be finite, non-negative and in order.");
        }

        if (!IsPadding(contentPadding.Start) || !IsPadding(contentPadding.Top) || !IsPadding(contentPadding.End) ||
            !IsPadding(contentPadding.Bottom))
        {
            throw new ArgumentOutOfRangeException(nameof(contentPadding),
                "The content padding must be finite and non-negative.");
        }

        ValidateCornerRadius(itemCornerRadius);
        return Create(items, accessibleName, fling, contentPadding,
            cells => new KeylineStrip(cells, form, preferredItemWidth, itemSpacing, minSmallItemWidth,
                maxSmallItemWidth, contentPadding.Start, contentPadding.End),
            parallaxCornerRadius: null, panes: null, maskCornerRadius: itemCornerRadius, state: state,
            userScrollEnabled: userScrollEnabled);
    }

    private static bool IsPadding(float value) => float.IsFinite(value) && value >= 0;

    private static void Validate(MaterialCarouselItems items, string? accessibleName, float itemSpacing)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (accessibleName is not null)
            ArgumentException.ThrowIfNullOrWhiteSpace(accessibleName);
        if (items.Nodes is { Length: 0 })
        {
            throw new ArgumentException("At least one item is required.", nameof(items));
        }

        if (!float.IsFinite(itemSpacing) || itemSpacing < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(itemSpacing), "Spacing must be finite and non-negative.");
        }
    }

    private static void ValidateCornerRadius(float itemCornerRadius)
    {
        if (!float.IsFinite(itemCornerRadius) || itemCornerRadius < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(itemCornerRadius),
                "The corner radius must be finite and non-negative.");
        }
    }

    private static Node Create(MaterialCarouselItems items, string? accessibleName, MaterialCarouselFling fling,
        Insets contentPadding, Func<CellSource, CarouselStrip> createStrip, float? parallaxCornerRadius,
        MaterialCarouselParallaxPane[]? panes = null, float? maskCornerRadius = null,
        MaterialCarouselState? state = null, Func<bool>? userScrollEnabled = null)
    {
        CarouselViewport? viewport = null;
        CarouselStrip? strip = null;
        string Name() => accessibleName ?? MaterialText.Carousel;
        string Item(int index)
        {
            UiDateFormats digits = UiLocale.Current.Dates;
            return MaterialText.CarouselItem(Name(), digits.LocalizeDigits((index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture)),
                digits.LocalizeDigits((strip?.Count ?? 0).ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }

        MaterialCarouselCell Wrap(int index, Node content)
        {
            if (panes is not null)
            {
                MaterialCarouselParallaxPane pane = new(content, parallaxCornerRadius ?? 0);
                panes[index] = pane;
                content = pane;
            }

            MaterialCarouselCell cell = new(index, content, maskCornerRadius ?? 0, masks: maskCornerRadius is not null);
            cell.Role(SemanticRole.Group)
                .AccessibleName(() => Item(index))
                .OnControlKeyDown(e =>
                {
                    if (e.Kind != KeyEventKind.Down || e.Handled || strip is null ||
                        e.Key.Named is not (NamedKey.ArrowLeft or NamedKey.ArrowRight))
                    {
                        return;
                    }

                    int direction = e.Key.Named == NamedKey.ArrowRight ? 1 : -1;
                    if (cell.IsRightToLeft)
                    {
                        direction = -direction;
                    }

                    int target = Math.Clamp(index + direction, 0, strip.Count - 1);
                    strip.Realize(target).Focus();
                    viewport?.ScrollToItem(target);
                    e.Handled = true;
                })
                .Focusable(true);
            return cell;
        }

        strip = createStrip(new CellSource(items, Wrap, Scope.Current));
        viewport = new CarouselViewport(strip, fling, state, userScrollEnabled);
        // Source: carousel/Carousel.kt, Carousel: the pager takes the cross-axis padding, the strategy the rest.
        // Ours: the role is a group described as a carousel, because Fuju has no carousel role
        // (the source sets Role.Carousel).
        return viewport
            .Padding(0, contentPadding.Top, 0, contentPadding.Bottom)
            .Role(SemanticRole.Group).DefaultName(Name)
            .Semantics(static s => s.RoleDescription(MaterialText.Carousel))
            .TestId("material-carousel");
    }

    /// <summary>Makes the cells of a carousel's items, building an item first when the items are built on demand.</summary>
    private sealed class CellSource(MaterialCarouselItems items, Func<int, Node, MaterialCarouselCell> wrap, Scope? owner)
    {
        internal MaterialCarouselItems Items { get; } = items;

        /// <summary>The cell of an item, and the scope its item was built in, if it was built here.</summary>
        internal MaterialCarouselCell Make(int index, Node anchor, out Scope? scope)
        {
            if (Items.Nodes is { } nodes)
            {
                scope = null;
                return wrap(index, nodes[index]);
            }

            // As a lazy list builds a row: in a scope of its own, disposed with the item when it leaves.
            Scope built = new(owner, anchor);
            try
            {
                Node content = built.Run(() => Items.Content!(index)) ??
                    throw new InvalidOperationException("A carousel's item builder returned null.");
                scope = built;
                return wrap(index, content);
            }
            catch
            {
                built.Dispose();
                throw;
            }
        }
    }

    /// <summary>The scroll view around a strip, and the settling after a scroll.</summary>
    private sealed class CarouselViewport : Layout, IAnimator, ICarouselScroller
    {
        // Source: carousel/Carousel.kt, CarouselDefaults.singleAdvanceFlingBehavior:
        // spring(stiffness = Spring.StiffnessMediumLow) with the default damping ratio of 1 and Float's default
        // visibility threshold of 0.01.
        private static readonly Spring SettleSpring = new(400, 1, .01f);

        // Source: foundation pager/PagerState.kt, DefaultPositionThreshold.
        private const float PositionThreshold = 56;

        // Source: foundation gestures/snapping/PagerSnapLayoutInfoProvider.kt, snapPositionalThreshold.
        private const float SnapPositionalThreshold = .5f;

        // Ours: wheel, key and programmatic scrolling settle after a pause. A pan ends on lift.
        private static readonly TimeSpan Quiet = TimeSpan.FromMilliseconds(120);

        private readonly ScrollViewNode _scroll;
        private readonly CarouselStrip _strip;
        private readonly MaterialCarouselFling _fling;
        private AnimationClock? _clock;
        private Animated<float>? _settle;
        private float _snapsTo = float.NaN;
        private bool _snapsForward;
        private Effect? _offsetEffect;
        private Effect? _settleEffect;
        private Effect? _countEffect;
        private readonly Func<int>? _items;
        private int _generation;
        private bool _settling;
        private float _lastSet = float.NaN;
        private float _lastOffset;
        private float _restOffset;
        private readonly Func<float> _readOffset;
        private Track _approach;
        private TimeSpan? _approachAt;
        private float _approachEnd;
        private bool _moving;
        private bool _gesture;
        private bool _panning;
        private bool _swallowMomentum;
        private TimeSpan? _quietUntil;
        private int _currentItem;
        private readonly MaterialCarouselState? _state;
        private readonly Func<bool>? _userScrollEnabled;
        private int? _pendingItem;
        private bool _laidOut;
        private TaskCompletionSource<bool>? _animation;
        private bool _arranging;

        internal CarouselViewport(CarouselStrip strip, MaterialCarouselFling fling, MaterialCarouselState? state,
            Func<bool>? userScrollEnabled)
        {
            _strip = strip;
            _fling = fling;
            _state = state;
            _items = strip.ItemCount;
            _userScrollEnabled = userScrollEnabled;
            _scroll = ScrollView(strip, ScrollAxes.Horizontal).ScrollBars(false).Clip();
            _readOffset = () => _scroll.ScrollOffset.X;
            _scroll.NestedScroll(new CarouselConnection(this));
            _scroll.OnScroll(BeforeScroll, first: true);
            // Runs after the scroll view's own handler, which has by then moved the content.
            _scroll.OnScroll(AfterScroll);
            if (userScrollEnabled is not null)
            {
                _scroll.OnControlKeyDown(RefuseScrollKey, first: true);
                _scroll.Semantics(new ScrollSemantics(this));
            }

            AddChild(_scroll);
        }

        private bool Snaps => _fling != MaterialCarouselFling.None;

        /// <summary>Whether the user may scroll the carousel; read where it is asked, untracked.</summary>
        // Source: carousel/Carousel.kt, userScrollEnabled: "whether the scrolling via the user gestures or
        // accessibility actions is allowed". The carousel still moves for its state and for the keyboard focus.
        private bool UserScrolls => _userScrollEnabled is not { } enabled || Reactive.Untracked(enabled);

        /// <summary>Takes the scroll view's own keys while the user may not scroll.</summary>
        // Ours: the scroll view has no switch for its keys, so they are taken before it sees them, and an enclosing
        // scroller does not see them either.
        private void RefuseScrollKey(KeyEventArgs e)
        {
            if (e.Kind != KeyEventKind.Down || e.Handled || UserScrolls ||
                (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) != 0)
            {
                return;
            }

            if (e.Key == Key.Space || e.Key.Named is NamedKey.ArrowLeft or NamedKey.ArrowRight or NamedKey.PageUp or
                NamedKey.PageDown or NamedKey.Home or NamedKey.End)
            {
                e.Handled = true;
            }
        }

        /// <summary>Leaves the scroll actions out while the user may not scroll.</summary>
        private sealed class ScrollSemantics(CarouselViewport viewport) : ISemanticBehaviour
        {
            private const SemanticActions Scrolls = SemanticActions.SetScrollOffset | SemanticActions.ScrollLeft |
                SemanticActions.ScrollRight | SemanticActions.ScrollUp | SemanticActions.ScrollDown;

            public void Describe(SemanticsBuilder semantics)
            {
                // Tracked, so the actions come back when scrolling is allowed again.
                if (viewport._userScrollEnabled is { } enabled && !enabled())
                {
                    semantics.RemoveActions(Scrolls);
                }
            }

            public bool Perform(Node node, in SemanticActionRequest request) =>
                !viewport.UserScrolls && request.Action is SemanticAction.SetScrollOffset or
                    SemanticAction.ScrollLeft or SemanticAction.ScrollRight or SemanticAction.ScrollUp or
                    SemanticAction.ScrollDown;
        }

        void ICarouselScroller.JumpTo(int item)
        {
            if (!_laidOut || !IsMounted || _strip.Count == 0)
            {
                _pendingItem = item;
                InvalidateLayout();
                return;
            }

            Finish(false);
            _approach.Stop();
            StopSettle();
            _moving = false;
            MoveTo(_strip.SnapOffset(Math.Clamp(item, 0, _strip.Count - 1)));
            Rest();
        }

        Task<bool> ICarouselScroller.AnimateTo(int item, Spring spring)
        {
            if (!_laidOut || !IsMounted || _strip.Count == 0)
            {
                ((ICarouselScroller)this).JumpTo(item);
                return Task.FromResult(true);
            }

            item = Math.Clamp(item, 0, _strip.Count - 1);
            // Source: foundation pager/PagerState.kt, animateScrollToPage: a page MaxPagesForAnimateScroll (3) or
            // more pages beyond those shown is first jumped to within one screen of pages of it.
            float offset = CurrentOffset();
            float width = _scroll.Bounds.Width;
            (int first, int last) = _strip.ShownRange(offset, width);
            bool forward = item > first;
            if (((forward && item > last) || (!forward && item < first)) && Math.Abs(item - first) >= 3)
            {
                int shown = last - first + 1;
                int near = forward ? Math.Max(item - shown, first) : Math.Min(item + shown, first);
                _approach.Stop();
                StopSettle();
                MoveTo(_strip.SnapOffset(near));
            }

            Finish(false);
            // A continuation of the scroll this one replaces runs after it has started, so a scroll the continuation
            // starts replaces this one rather than being overwritten by it.
            TaskCompletionSource<bool> done = new(TaskCreationOptions.RunContinuationsAsynchronously);
            _animation = done;
            StartSettle(_strip.SnapOffset(item), spring);
            return done.Task;
        }

        /// <summary>Takes a new number of items: the carousel keeps to the item it was on, or the last one.</summary>
        private void CountChanged(int count)
        {
            int before = _strip.Count;
            if (count == before)
            {
                return;
            }

            // The item under the carousel now, which _currentItem is only once the carousel has come to rest.
            int shown = before > 0 && _laidOut ? _strip.ItemAt(CurrentOffset(), MaxOffset()) : _currentItem;
            _strip.SetCount(count);
            _state?.SetItemCount(this, count);
            if (count == 0)
            {
                // Source: foundation pager/PagerState.kt: without pages the current page is the first.
                _currentItem = 0;
                _pendingItem = 0;
                _state?.SetCurrentItem(this, 0);
                return;
            }

            // Source: foundation lazy layouts keep their first visible item and its offset when the items change, and a
            // pager's animateScrollToPage goes on. Ours: a carousel that does not snap keeps its offset, which the
            // scroll view keeps within the new range; one that snaps keeps a scroll in progress while the items
            // grow, and otherwise rests on the item it shows, or the last.
            if (!Snaps || (count > before && (_moving || _settling || _animation is not null)))
            {
                InvalidateLayout();
                return;
            }

            Finish(false);
            _approach.Stop();
            StopSettle();
            _moving = false;
            _pendingItem ??= Math.Min(shown, count - 1);
            InvalidateLayout();
        }

        /// <summary>Ends the animated scroll a state asked for, if one is running.</summary>
        private void Finish(bool reached)
        {
            TaskCompletionSource<bool>? animation = _animation;
            _animation = null;
            animation?.TrySetResult(reached);
        }

        /// <summary>Brings an item into view for the keyboard focus.</summary>
        internal void ScrollToItem(int index)
        {
            if (!Snaps && _strip.IsWhollyShown(index, CurrentOffset(), _scroll.Bounds.Width))
            {
                return;
            }

            Finish(false);
            StartSettle(_strip.SnapOffset(index));
        }

        private float CurrentOffset() => Reactive.Untracked(_readOffset);

        private float MaxOffset() => Reactive.Untracked(() => _scroll.MaxScrollOffset.X);

        protected override void OnMount()
        {
            if (_state is not null)
            {
                _state.Attach(this, _strip.Count);
                _pendingItem ??= _state.TakeRequested();
                InvalidateLayout();
            }

            if (_items is { } items)
            {
                _countEffect = Effect.Start(() =>
                {
                    int count = Math.Max(0, items());
                    Reactive.Untracked(() =>
                    {
                        CountChanged(count);
                        return count;
                    });
                });
            }

            _clock = WindowHost?.Clock;
            _lastOffset = _restOffset = CurrentOffset();
            _settle = Animated.Create(_lastOffset, _clock);
            _offsetEffect = Effect.Start(() => OnOffset(_scroll.ScrollOffset.X));
            _settleEffect = Effect.Start(() =>
            {
                float value = _settle.Value;
                if (_settling)
                {
                    MoveTo(Coerced(value));
                }
            });
        }

        protected override void OnUnmount()
        {
            Finish(false);
            _state?.Detach(this);
            _laidOut = false;
            _clock?.Remove(this);
            _generation++;
            _settle?.Stop();
            _offsetEffect?.Dispose();
            _settleEffect?.Dispose();
            _countEffect?.Dispose();
            _offsetEffect = _settleEffect = _countEffect = null;
            _settle = null;
            _clock = null;
            _approach.Stop();
            _settling = _moving = _gesture = _panning = _swallowMomentum = false;
        }

        /// <summary>Scrolls as the settling's own move, which <see cref="OnOffset"/> then does not take for the
        /// user's.</summary>
        private void MoveTo(float offset)
        {
            _scroll.ScrollTo(offset, 0);
            _lastSet = _lastOffset = CurrentOffset();
            if (!_arranging)
            {
                // The items at the new place are built now, not when the offset's effect next runs. During layout
                // the strip has been measured already; the effect lays it out again after.
                _strip.SetDisplayOffset(_lastOffset);
            }
        }

        private void OnOffset(float offset)
        {
            _strip.SetDisplayOffset(offset);
            if (_laidOut)
            {
                _state?.SetCurrentItem(this, _strip.ItemAt(offset, MaxOffset()));
            }

            if (!float.IsNaN(_lastSet) && MathF.Abs(offset - _lastSet) < .01f ||
                MathF.Abs(offset - _lastOffset) < .01f)
            {
                return;
            }

            if (!Snaps)
            {
                // Something else moved a carousel that does not snap: an animated scroll gives way to it, as a
                // pager's animateScrollToPage is cancelled by a scroll with higher priority, and nothing settles after.
                Finish(false);
                StopSettle();
                _lastOffset = offset;
                _lastSet = float.NaN;
                return;
            }

            // Something else moved the content: a wheel, a trackpad, a finger, a key or the application.
            Finish(false);
            float previous = _lastOffset;
            _approach.Stop();
            _lastOffset = offset;
            _lastSet = float.NaN;
            if (_settling)
            {
                StopSettle();
            }

            if (!_moving)
            {
                _moving = true;
                _restOffset = previous;
            }

            if (!_panning && !_gesture)
                Schedule();
        }

        // Source: Carousel.kt, CarouselDefaults.singleAdvanceFlingBehavior and
        // multiBrowseFlingBehavior. The content follows the finger. Only release starts a snap.
        private sealed class CarouselConnection(CarouselViewport viewport) : NestedScrollConnection
        {
            public override Point OnPreScroll(Point available, NestedScrollSource source)
            {
                if (!viewport.UserScrolls)
                {
                    // Ours: the scroll view has no switch for a finger's pan, so the pan is taken before it moves
                    // the content, and an enclosing scroller along the same axis does not get it either.
                    return new Point(available.X, 0);
                }

                if (!viewport.Snaps)
                {
                    return default;
                }

                if (source == NestedScrollSource.Drag && available.X != 0 && !viewport._panning)
                {
                    viewport.Finish(false);
                    viewport._panning = true;
                    viewport._approach.Stop();
                    viewport.StopSettle();
                    // Ours: a finger can catch a previous fling between two cards.
                    // Measure this drag from where it caught the carousel.
                    viewport._restOffset = viewport.CurrentOffset();
                }
                return default;
            }

            public override Point OnPostScroll(Point consumed, Point available, NestedScrollSource source)
            {
                // Ours: a release can arrive before the next reactive layout. Read the
                // scroller's actual position now, including a partial move at the edge.
                if (viewport._panning && consumed.X != 0)
                    viewport.OnOffset(viewport._scroll.ScrollOffset.X);
                return default;
            }

            public override Point OnPreFling(Point available) =>
                !viewport.UserScrolls ? new Point(available.X, 0) : new(viewport.EndPan(available.X), 0);

            public override void OnCancel() => viewport.EndPan(0);
        }

        private float EndPan(float speed)
        {
            if (!_panning)
                return 0;
            _panning = false;
            if (!_moving)
                return 0;

            // Source: PagerSnapLayoutInfoProvider.kt, searchForSnappingBounds and
            // calculateFinalSnappingBound. A positive velocity in page order advances.
            float velocity = IsRightToLeft ? speed : -speed;
            float from = CurrentOffset();
            if ((velocity < 0 && from <= 0) || (velocity > 0 && from >= MaxOffset()))
            {
                // Ours: a fling through an edge is still available to an enclosing scroller.
                _moving = false;
                Rest();
                return 0;
            }
            if (MathF.Abs(velocity) < MaterialFling.PagerVelocity)
                Release(0, velocity);
            else if (_fling == MaterialCarouselFling.SingleAdvance || !StartApproach(from, velocity))
                Release(MathF.Sign(velocity), velocity);
            return speed;
        }

        // Source: PagerSnapLayoutInfoProvider.kt, calculateApproachOffset. Count whole
        // pages including spacing. Coast through all but the last one, then snap.
        private bool StartApproach(float from, float velocity)
        {
            float stride = _strip.PageStride;
            if (stride <= 0 || _clock is null)
                return false;
            float distance = MaterialFling.Start(ref _approach, from, velocity);
            int pages = (int)MathF.Min(_strip.Count, MathF.Abs(distance) / stride);
            if (pages <= 1)
            {
                _approach.Stop();
                return false;
            }

            _approachEnd = Math.Clamp(from + (MathF.Sign(velocity) * (pages - 1) * stride), 0, MaxOffset());
            _approachAt = null;
            if (_clock.ReducesMotion)
            {
                _approach.Stop();
                MoveTo(_approachEnd);
                return false;
            }
            _clock.Add(this);
            return true;
        }

        private bool AdvanceApproach(TimeSpan now, bool reduceMotion)
        {
            bool forward = _approach.Target.X > _approachEnd;
            float previous = _approach.Value.X;
            TimeSpan? previousAt = _approachAt;
            bool running = _approach.Advance(now, reduceMotion);
            float next = _approach.Value.X;
            _approachAt = now;
            if (running && (forward ? next < _approachEnd : next > _approachEnd))
            {
                MoveTo(next);
                return true;
            }
            // Source: SnapFlingBehavior.kt, performFling: the snap reuses the approach's velocity. The approach is a
            // timed curve, which has no velocity of its own: take its last frame's.
            double seconds = previousAt is { } at ? (now - at).TotalSeconds : 0;
            float left = running && seconds > 0 ? (float)((next - previous) / seconds) : 0;
            _approachAt = null;
            _approach.Stop();
            MoveTo(_approachEnd);
            Release(forward ? 1 : -1, left);
            return false;
        }

        private void Schedule()
        {
            if (_clock is null)
            {
                return;
            }

            // Ours: the fingers may have rested on the trackpad for seconds. Start
            // the quiet interval on the first frame after release.
            _quietUntil = null;
            _clock.Add(this);
        }

        /// <summary>Takes a trackpad's momentum away from the scroll view when one fling may advance one item.</summary>
        // Ours: trackpad events carry deltas. System momentum after the fingers lift stands for a fling
        // faster than the source's minimum, and its direction for the fling's; the momentum itself is not applied,
        // as the source's single advance has no decay to run (PagerSnapLayoutInfoProvider.calculateApproachOffset
        // is zero within one page).
        private void BeforeScroll(ScrollEventArgs e)
        {
            if (!UserScrolls)
            {
                // Ours: the wheel and the trackpad are taken before the scroll view moves the content. What scrolls a
                // page around the carousel goes on to it.
                e.Handled |= WouldScroll(e);
                return;
            }

            if (_fling != MaterialCarouselFling.SingleAdvance)
            {
                return;
            }

            if (!e.IsMomentum)
            {
                if (e.Phase is ScrollPhase.MayBegin or ScrollPhase.Began or ScrollPhase.None)
                {
                    _swallowMomentum = false;
                }

                return;
            }

            float dx = IsRightToLeft ? -e.DeltaX : e.DeltaX;
            if (_swallowMomentum)
            {
                e.Handled = true;
                return;
            }

            if (MathF.Abs(dx) < .001f || !_moving)
            {
                return;
            }

            _swallowMomentum = true;
            e.Handled = true;
            Release(MathF.Sign(dx));
        }

        // Ours: as Fuju's Scroller divides a slanting event. One nearer the vertical belongs to a container around the
        // carousel that scrolls that way; with none, the carousel would take its horizontal part.
        private bool WouldScroll(ScrollEventArgs e)
        {
            if (e.DeltaX == 0)
            {
                return (e.Modifiers & KeyModifiers.Shift) != 0 && !e.IsPrecise && e.DeltaY != 0;
            }

            if (MathF.Abs(e.DeltaX) > MathF.Abs(e.DeltaY))
            {
                return true;
            }

            for (Node? node = _scroll.Parent; node is not null; node = node.Parent)
            {
                if (node is Scroller outer && (outer.Axes & ScrollAxes.Vertical) != 0 && outer.MaxScrollOffset.Y > 0)
                {
                    return false;
                }
            }

            return true;
        }

        private void AfterScroll(ScrollEventArgs e)
        {
            if (!Snaps || e.IsMomentum)
            {
                return;
            }

            switch (e.Phase)
            {
                // The scroll view has taken the event if it was its own.
                case ScrollPhase.Began or ScrollPhase.Changed when e.Handled:
                    _gesture = true;
                    break;
                case ScrollPhase.Ended or ScrollPhase.Cancelled when _gesture:
                    _gesture = false;
                    if (!_moving)
                    {
                        // The fingers lifted where they landed, on a settling they had stopped.
                        _moving = true;
                        _restOffset = _lastOffset;
                    }

                    Schedule();
                    break;
            }
        }

        bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
        {
            if (_gesture || _panning || !Snaps || !_moving)
                return false;
            if (_approach.IsActive)
                return AdvanceApproach(now, reduceMotion);
            if (_scroll.IsScrollAnimating)
            {
                _quietUntil = now + Quiet;
                return true;
            }

            _quietUntil ??= now + Quiet;
            if (now < _quietUntil.Value)
            {
                return true;
            }

            Release(0);
            return false;
        }

        /// <summary>The scroll has ended: settles on an item.</summary>
        /// <param name="flingDirection">The direction of a fling, or zero when the content was let go at rest.</param>
        /// <param name="velocity">The speed a released drag leaves for the snap, along the offset.</param>
        private void Release(float flingDirection, float velocity = 0)
        {
            _moving = false;
            float offset = CurrentOffset();
            float max = MaxOffset();
            // Source: PagerSnapLayoutInfoProvider.searchForSnappingBounds: the nearest rest positions at and on
            // either side of where the content is.
            float lower = float.NegativeInfinity;
            float upper = float.PositiveInfinity;
            for (int i = 0; i < _strip.Count; i++)
            {
                float snap = Math.Clamp(_strip.SnapOffset(i), 0, max);
                if (snap <= offset && snap > lower)
                {
                    lower = snap;
                }

                if (snap >= offset && snap < upper)
                {
                    upper = snap;
                }
            }

            lower = float.IsNegativeInfinity(lower) ? upper : lower;
            upper = float.IsPositiveInfinity(upper) ? lower : upper;
            float target;
            if (flingDirection != 0)
            {
                // Source: PagerSnapLayoutInfoProvider.calculateFinalSnappingBound, FinalSnappingItem.NextItem and
                // PreviousItem.
                target = flingDirection > 0 ? upper : lower;
            }
            else
            {
                // Source: calculateFinalSnappingBound, FinalSnappingItem.ClosestItem. The source measures the
                // finger's travel; here it is how far the content has moved since it last rested.
                float page = _strip.PageSize;
                float travel = offset - _restOffset;
                bool forward = travel > 0;
                float fromSnapped = page > 0 ? travel / page : 0;
                float overflow = fromSnapped - MathF.Truncate(fromSnapped);
                float thresholdFraction = page > 0 ? MathF.Min(PositionThreshold, page / 2f) / page : 0;
                if (MathF.Abs(overflow) > SnapPositionalThreshold)
                {
                    target = forward ? upper : lower;
                }
                else if (MathF.Abs(fromSnapped) >= thresholdFraction)
                {
                    target = forward ? lower : upper;
                }
                else
                {
                    target = MathF.Abs(lower - offset) < MathF.Abs(upper - offset) ? lower : upper;
                }
            }

            StartSettle(target, velocity: velocity, fling: true);
        }

        private void StartSettle(float target, Spring? spring = null, float velocity = 0, bool fling = false)
        {
            _approach.Stop();
            _moving = false;
            target = Math.Clamp(target, 0, MaxOffset());
            float from = CurrentOffset();
            if (_settle is null || _clock is null || _clock.ReducesMotion || MathF.Abs(target - from) < .01f)
            {
                StopSettle();
                MoveTo(target);
                Rest();
                return;
            }

            if (_scroll.IsScrollAnimating)
            {
                // A glide or a fling of the scroll view's own ends here.
                MoveTo(from);
            }

            bool retarget = _settling;
            if (!retarget)
            {
                // A settling that is retargeted keeps its velocity; a new one starts at the release's.
                _settle.SnapTo(from);
            }

            _settling = true;
            // Source: SnapFlingBehavior.kt, animateWithTarget: coerceToTarget stops a fling's snap at its item.
            _snapsTo = fling ? target : float.NaN;
            _snapsForward = target >= from;
            _lastSet = _lastOffset = from;
            _ = Settle(++_generation, target, spring ?? SettleSpring, retarget ? null : velocity);
        }

        private async Task Settle(int generation, float target, Spring spring, float? velocity)
        {
            await (velocity is { } start
                ? _settle!.AnimateTo(target, spring, new System.Numerics.Vector4(start, 0, 0, 0))
                : _settle!.AnimateTo(target, spring));
            if (generation != _generation || !_settling)
            {
                return;
            }

            _settling = false;
            MoveTo(target);
            Rest();
        }

        private float Coerced(float value)
        {
            float target = _snapsTo;
            if (float.IsNaN(target))
                return value;
            return _snapsForward ? MathF.Min(value, target) : MathF.Max(value, target);
        }

        private void StopSettle()
        {
            if (!_settling)
            {
                return;
            }

            _settling = false;
            _generation++;
            _settle?.Stop();
        }

        private void Rest()
        {
            _restOffset = _lastOffset;
            _currentItem = _strip.ItemAt(_lastOffset, MaxOffset());
            _state?.SetCurrentItem(this, _currentItem);
            Finish(true);
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            _arranging = true;
            try
            {
                return ArrangeScroll(children, constraints);
            }
            finally
            {
                _arranging = false;
            }
        }

        private Size ArrangeScroll(LayoutChildren children, Constraints constraints)
        {
            LayoutChild child = children[0];
            bool resized = _strip.SetViewportWidth(constraints.MaxWidth);
            // Before the strip is measured: the items for this width are its children when it is.
            _strip.Reconcile();
            child.Measure(constraints);
            if (IsMounted && _pendingItem is { } pending && _strip.Count > 0)
            {
                // A state's item, before the carousel was laid out: it starts there.
                _pendingItem = null;
                _approach.Stop();
                StopSettle();
                _moving = false;
                _currentItem = Math.Clamp(pending, 0, _strip.Count - 1);
                MoveTo(_strip.SnapOffset(_currentItem));
                _restOffset = _lastOffset;
                _state?.SetCurrentItem(this, _currentItem);
            }
            else if (resized && Snaps && !_moving && !_settling && IsMounted && _strip.Count > 0)
            {
                // The item the carousel rested on stays the one it rests on at the new size.
                MoveTo(_strip.SnapOffset(_currentItem));
                _restOffset = _lastOffset;
            }

            _laidOut = IsMounted;

            child.Place(0, 0);
            return constraints.Constrain(child.Size);
        }
    }

    /// <summary>The scrolled content of a carousel: it sizes and places the items' cells.</summary>
    /// <remarks>
    /// Items made up front are all its children. Items built on demand are built when any part of them comes into
    /// view and destroyed, with their scope, when they leave it; one item either side of those in view is kept
    /// ready, and so is the item that holds the keyboard focus.
    /// Ours: the source's pager keeps <c>maxNonFocalVisibleItemCount</c> pages beyond those it shows; this counts the
    /// items whose masks show instead.
    /// </remarks>
    private abstract class CarouselStrip : Layout
    {
        private readonly CellSource _source;
        private readonly List<Realized> _realized = [];
        private int _count;

        protected CarouselStrip(CellSource source)
        {
            _source = source;
            if (source.Items.Nodes is { } nodes)
            {
                _count = nodes.Length;
                for (int i = 0; i < nodes.Length; i++)
                {
                    Realize(i);
                }
            }
        }

        private sealed class Realized(int index, MaterialCarouselCell cell, Scope? scope)
        {
            internal int Index { get; } = index;
            internal MaterialCarouselCell Cell { get; } = cell;
            internal Scope? Scope { get; } = scope;
        }

        /// <summary>The number of items.</summary>
        internal int Count => _count;

        /// <summary>Whether items are built as they come into view.</summary>
        internal bool IsLazy => _source.Items.IsLazy;

        /// <summary>Reads the number of items built on demand; <see langword="null"/> for items made up front.</summary>
        internal Func<int>? ItemCount => _source.Items.Count;

        /// <summary>The number of items whose cells are children now.</summary>
        internal int RealizedCount => _realized.Count;

        /// <summary>The size of a page: the distance the travel of a scroll is measured against.</summary>
        internal abstract float PageSize { get; }

        /// <summary>The distance from the start of a page to the start of the next.</summary>
        internal abstract float PageStride { get; }

        /// <summary>The scroll offset the items are laid out at.</summary>
        protected abstract float LayoutOffset { get; }

        /// <summary>The width the items are laid out in.</summary>
        protected abstract float LayoutWidth { get; }

        /// <summary>Takes the width the carousel is given; true when it changed what the strip lays out.</summary>
        internal abstract bool SetViewportWidth(float width);

        internal abstract void SetDisplayOffset(float offset);

        /// <summary>The scroll offset at which an item rests.</summary>
        internal abstract float SnapOffset(int index);

        /// <summary>Whether an item is wholly shown at a scroll offset.</summary>
        internal abstract bool IsWhollyShown(int index, float offset, float viewport);

        /// <summary>Where an item's visible part starts in the carousel, flow-relative, and how wide it is, at a
        /// scroll offset.</summary>
        internal abstract void Extent(int index, float offset, out float start, out float size);

        /// <summary>Forgets what was worked out from the number of items.</summary>
        protected virtual void OnCountChanged()
        {
        }

        /// <summary>The cell of an item, building the item if it is not built.</summary>
        internal MaterialCarouselCell Realize(int index)
        {
            int position = Search(index);
            if (position >= 0)
            {
                return _realized[position].Cell;
            }

            position = ~position;
            MaterialCarouselCell cell = _source.Make(index, this, out Scope? scope);
            _realized.Insert(position, new Realized(index, cell, scope));
            InsertChild(position, cell);
            return cell;
        }

        /// <summary>Takes a new number of items built on demand: the items built are built again.</summary>
        // Ours: the items are known by their index alone, so any of them may now be another item.
        internal void SetCount(int count)
        {
            count = Math.Max(0, count);
            if (count == _count)
            {
                return;
            }

            Node? focused = WindowHost?.FocusedNode;
            int focusedIndex = -1;
            List<int>? path = null;
            for (int i = _realized.Count - 1; i >= 0; i--)
            {
                if (Holds(_realized[i].Cell, focused))
                {
                    focusedIndex = _realized[i].Index;
                    path = PathTo(_realized[i].Cell, focused!);
                }

                Destroy(i);
            }

            _count = count;
            OnCountChanged();
            InvalidateLayout();
            Reconcile();
            // Source: foundation lazy layouts key an item by its index when given no key, so the item at the focused
            // index keeps its place, and the focus inside it. Ours: it is built again, so the focus goes to the node in
            // the same place in it when that node takes the focus, and to its cell otherwise.
            if (focusedIndex >= 0 && focusedIndex < count)
            {
                MaterialCarouselCell cell = Realize(focusedIndex);
                if (path is null || Follow(cell, path) is not { IsFocusable: true } inner || !inner.Focus())
                    cell.Focus();
            }
        }

        /// <summary>The child positions that lead from a cell down to a node inside it.</summary>
        private static List<int> PathTo(Node cell, Node node)
        {
            var path = new List<int>();
            for (Node current = node; current != cell && current.Parent is { } parent; current = parent)
                path.Insert(0, IndexIn(parent, current));
            return path;
        }

        private static int IndexIn(Node parent, Node child)
        {
            int index = 0;
            foreach (Node sibling in parent.Children)
            {
                if (sibling == child)
                    return index;
                index++;
            }

            return -1;
        }

        private static Node? Follow(Node cell, List<int> path)
        {
            Node? node = cell;
            foreach (int index in path)
            {
                Node? next = null;
                int at = 0;
                foreach (Node child in node!.Children)
                {
                    if (at++ == index)
                    {
                        next = child;
                        break;
                    }
                }

                if ((node = next) is null)
                    return null;
            }

            return node;
        }

        /// <summary>Builds the items in view and destroys the others, when items are built on demand.</summary>
        internal void Reconcile()
        {
            float width = LayoutWidth;
            if (!IsLazy || _count == 0 || !(width > 0))
            {
                return;
            }

            (int first, int last) = ShownRange(LayoutOffset, width);
            first = Math.Max(0, first - 1);
            last = Math.Min(_count - 1, last + 1);
            Node? focused = WindowHost?.FocusedNode;
            for (int i = _realized.Count - 1; i >= 0; i--)
            {
                Realized item = _realized[i];
                if ((item.Index < first || item.Index > last) && !Holds(item.Cell, focused))
                {
                    Destroy(i);
                }
            }

            for (int index = first; index <= last; index++)
            {
                Realize(index);
            }
        }

        private static bool Holds(Node cell, Node? focused)
        {
            for (Node? node = focused; node is not null; node = node.Parent)
            {
                if (node == cell)
                {
                    return true;
                }
            }

            return false;
        }

        private void Destroy(int position)
        {
            Realized item = _realized[position];
            _realized.RemoveAt(position);
            RemoveChildAt(position);
            item.Scope?.Dispose();
        }

        private int Search(int index)
        {
            int low = 0;
            int high = _realized.Count - 1;
            while (low <= high)
            {
                int middle = (low + high) / 2;
                int at = _realized[middle].Index;
                if (at == index)
                    return middle;
                if (at < index)
                    low = middle + 1;
                else
                    high = middle - 1;
            }

            return ~low;
        }

        /// <summary>The first and the last item any part of which is in a viewport at a scroll offset.</summary>
        // The items' ends and starts grow with their index, so each bound is a binary search.
        internal (int First, int Last) ShownRange(float offset, float viewport)
        {
            int count = Count;
            if (count == 0)
            {
                return (0, -1);
            }

            int low = 0;
            int high = count - 1;
            while (low < high)
            {
                int middle = (low + high) / 2;
                Extent(middle, offset, out float start, out float size);
                if (start + size > .01f)
                    high = middle;
                else
                    low = middle + 1;
            }

            int first = low;
            high = count - 1;
            while (low < high)
            {
                int middle = (low + high + 1) / 2;
                Extent(middle, offset, out float start, out _);
                if (start < viewport - .01f)
                    low = middle;
                else
                    high = middle - 1;
            }

            return (first, Math.Max(first, low));
        }

        /// <summary>The item whose rest position is nearest a scroll offset; of two as near, the first.</summary>
        // The rest positions grow with the index, so this is a binary search for the first at or past the offset.
        internal int ItemAt(float offset, float max)
        {
            if (_count == 0)
            {
                return 0;
            }

            float Rest(int i) => Math.Clamp(SnapOffset(i), 0, max);
            int low = 0;
            int high = _count - 1;
            while (low < high)
            {
                int middle = (low + high) / 2;
                if (Rest(middle) >= offset)
                    high = middle;
                else
                    low = middle + 1;
            }

            return low > 0 && MathF.Abs(Rest(low - 1) - offset) <= MathF.Abs(Rest(low) - offset) ? low - 1 : low;
        }

        /// <summary>The cell a child is.</summary>
        protected static MaterialCarouselCell CellOf(LayoutChild child) => (MaterialCarouselCell)child.Node;
    }

    /// <summary>Lays items out by a keyline strategy: each is measured at the large size inside a cell that is as
    /// wide as the item's mask and sits where the keylines put it.</summary>
    /// <remarks>Source: carousel/Carousel.kt, <c>CarouselPageSize</c> and <c>Modifier.carouselItem</c>.</remarks>
    private sealed class KeylineStrip : CarouselStrip
    {
        private readonly KeylineForm _form;
        private readonly float? _preferredItemWidth;
        private readonly float _spacing;
        private readonly float _minSmall;
        private readonly float _maxSmall;
        private readonly float _beforePadding;
        private readonly float _afterPadding;
        private MaterialCarouselStrategy? _strategy;
        private float _strategyWidth = float.NaN;
        private float _viewportWidth = float.NaN;
        private float _displayOffset;

        internal KeylineStrip(CellSource items, KeylineForm form, float? preferredItemWidth,
            float spacing, float minSmall, float maxSmall, float beforePadding, float afterPadding)
            : base(items)
        {
            _form = form;
            _preferredItemWidth = preferredItemWidth;
            _spacing = spacing;
            _minSmall = minSmall;
            _maxSmall = maxSmall;
            _beforePadding = beforePadding;
            _afterPadding = afterPadding;
        }

        internal override float PageSize => Strategy().ItemMainAxisSize;
        internal override float PageStride => PageSize + _spacing;

        protected override float LayoutOffset => _displayOffset;

        protected override float LayoutWidth => float.IsFinite(_viewportWidth)
            ? MathF.Max(0, _viewportWidth)
            : _preferredItemWidth ?? 0;

        protected override void OnCountChanged() => _strategy = null;

        internal override bool SetViewportWidth(float width)
        {
            if (!float.IsFinite(width) || float.IsFinite(_viewportWidth) && MathF.Abs(_viewportWidth - width) < .01f)
            {
                return false;
            }

            _viewportWidth = width;
            InvalidateLayout();
            return true;
        }

        internal override void SetDisplayOffset(float offset)
        {
            if (offset == _displayOffset)
            {
                return;
            }

            _displayOffset = offset;
            // The masks change size with the scroll, so the cells are laid out again; every item is still
            // measured at the one large size.
            InvalidateLayout();
            Reconcile();
        }

        internal override float SnapOffset(int index) => Strategy().SnapScrollOffset(index, Count);

        internal override void Extent(int index, float offset, out float start, out float size)
        {
            MaterialCarouselStrategy strategy = Strategy();
            if (!strategy.IsValid)
            {
                start = size = 0;
                return;
            }

            float max = strategy.MaxScrollOffset(Count);
            Mask(strategy, index, Math.Clamp(offset, 0, max), max, out start, out size);
            size = MathF.Max(0, size);
        }

        internal override bool IsWhollyShown(int index, float offset, float viewport)
        {
            MaterialCarouselStrategy strategy = Strategy();
            if (!strategy.IsValid)
            {
                return true;
            }

            Mask(strategy, index, offset, strategy.MaxScrollOffset(Count), out float start, out float size);
            return size >= strategy.ItemMainAxisSize - .01f && start >= -.01f &&
                start + size <= strategy.AvailableSpace + .01f;
        }

        private MaterialCarouselStrategy Strategy()
        {
            // Ours: without a bounded width there is no container to arrange in; the preferred width stands for it.
            float available = LayoutWidth;
            if (_strategy is not null && available == _strategyWidth)
            {
                return _strategy;
            }

            MaterialCarouselKeylineList keylines = _form switch
            {
                KeylineForm.MultiBrowse => MaterialCarouselKeylines.MultiBrowse(
                    available, _preferredItemWidth!.Value, _spacing, Math.Max(1, Count), _minSmall, _maxSmall),
                KeylineForm.Uncontained => MaterialCarouselKeylines.Uncontained(
                    available, _preferredItemWidth!.Value, _spacing),
                _ => MaterialCarouselKeylines.Hero(
                    available, _preferredItemWidth, _spacing, Math.Max(1, Count), isCentered: true, _minSmall, _maxSmall),
            };
            _strategyWidth = available;
            return _strategy = new MaterialCarouselStrategy(keylines, available, _spacing, _beforePadding, _afterPadding);
        }

        /// <summary>Where an item's mask starts in the container, and how wide it is.</summary>
        // Source: carousel/Carousel.kt, Modifier.carouselItem: the mask is centred on the item, and the item is
        // moved so that its centre is on the keyline interpolated for it.
        private void Mask(MaterialCarouselStrategy strategy, int index, float scrollOffset, float maxScrollOffset,
            out float start, out float size)
        {
            MaterialCarouselKeylineList keylines = strategy.KeylinesAt(scrollOffset, maxScrollOffset);
            float itemSizeWithSpacing = strategy.ItemMainAxisSize + strategy.ItemSpacing;
            float unadjustedCenter = (index * itemSizeWithSpacing) + (strategy.ItemMainAxisSize / 2f) - scrollOffset;
            MaterialCarouselKeyline before = keylines.KeylineBefore(unadjustedCenter);
            MaterialCarouselKeyline after = keylines.KeylineAfter(unadjustedCenter);
            bool isOutOfKeylineBounds = before == after;
            float progress = isOutOfKeylineBounds
                ? 1f
                : (unadjustedCenter - before.UnadjustedOffset) / (after.UnadjustedOffset - before.UnadjustedOffset);
            MaterialCarouselKeyline keyline = MaterialCarouselKeyline.Lerp(before, after, progress);
            float translation = keyline.Offset - unadjustedCenter;
            if (isOutOfKeylineBounds)
            {
                translation += (unadjustedCenter - keyline.UnadjustedOffset) / keyline.Size;
            }

            size = keyline.Size;
            start = unadjustedCenter + translation - (size / 2f);
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            MaterialCarouselStrategy strategy = Strategy();
            if (!strategy.IsValid || Count == 0)
            {
                // Source: carousel/Carousel.kt, Modifier.carouselItem: without a strategy an item takes no room.
                for (int i = 0; i < children.Count; i++)
                {
                    CellOf(children[i]).SetItemSize(0);
                    children[i].Measure(new Constraints(0, 0, constraints.MinHeight, constraints.MaxHeight));
                    children[i].Place(0, 0);
                }

                return constraints.Constrain(default);
            }

            // Ours: the source rounds the item size to a whole pixel for its pager; logical sizes here are not
            // rounded.
            float itemSize = strategy.ItemMainAxisSize;
            float maxScrollOffset = strategy.MaxScrollOffset(Count);
            float scrollOffset = Math.Clamp(_displayOffset, 0, maxScrollOffset);
            float height = 0;
            for (int i = 0; i < children.Count; i++)
            {
                LayoutChild child = children[i];
                MaterialCarouselCell cell = CellOf(child);
                Mask(strategy, cell.Index, scrollOffset, maxScrollOffset, out float start, out float size);
                size = MathF.Max(0, size);
                cell.SetItemSize(itemSize);
                child.Measure(new Constraints(size, size, constraints.MinHeight, constraints.MaxHeight));
                // The scroll view moves the strip by the scroll offset; the mask's place is in the container.
                child.Place(scrollOffset + start, 0);
                height = MathF.Max(height, child.Size.Height);
            }

            // Source: carousel/Carousel.kt, calculateMaxScrollOffset: the items scroll as if each kept the large
            // size.
            float extent = (itemSize * Count) + (strategy.ItemSpacing * (Count - 1));
            return constraints.Constrain(new Size(extent, height));
        }
    }

    /// <summary>Lays cards out side by side at their own widths.</summary>
    /// <remarks>Ours: the lists of cards the source has no carousel for.</remarks>
    private sealed class ListStrip : CarouselStrip
    {
        // Ours: an equal-width list leaves this much of the next card in view, and drops it below a narrow card.
        private const float PeekWidth = 32;
        private const float MinimumCardWidth = 64;

        private readonly float _requestedWidth;
        private readonly float _spacing;
        private readonly MaterialCarouselParallaxPane[]? _panes;
        private readonly float[]? _itemWidths;
        private readonly float[]? _starts;
        private readonly bool _fullScreen;
        private float _viewportWidth = float.NaN;
        private float _cardWidth;
        private float _displayOffset;
        private float _itemHeight;

        internal ListStrip(CellSource items, float requestedWidth, float spacing,
            MaterialCarouselParallaxPane[]? panes, float[]? itemWidths, bool fullScreen)
            : base(items)
        {
            _requestedWidth = requestedWidth;
            _spacing = spacing;
            _panes = panes;
            _itemWidths = itemWidths;
            _fullScreen = fullScreen;
            if (itemWidths is not null)
            {
                _starts = new float[itemWidths.Length];
                float x = 0;
                for (int i = 0; i < itemWidths.Length; i++)
                {
                    _starts[i] = x;
                    x += MathF.Max(1, itemWidths[i]) + spacing;
                }
            }

            _cardWidth = CardWidth(float.NaN);
        }

        internal override float PageSize => _cardWidth;
        internal override float PageStride => _cardWidth + _spacing;

        protected override float LayoutOffset => _displayOffset;

        protected override float LayoutWidth => Available();

        internal override float SnapOffset(int index) => index * PageStride;

        // The first pass can be unbounded; keep a useful preferred card until a finite viewport arrives.
        private float Available() => float.IsFinite(_viewportWidth)
            ? MathF.Max(0, _viewportWidth)
            : _requestedWidth + PeekWidth + _spacing;

        private float CardWidth(float maxWidth)
        {
            float available = Available();
            if (_fullScreen)
            {
                return available > 0 ? available : MathF.Max(1, float.IsFinite(maxWidth) ? maxWidth : 1);
            }

            float withPeek = available - PeekWidth - _spacing;
            return withPeek >= MinimumCardWidth
                ? MathF.Min(_requestedWidth, withPeek)
                : MathF.Min(_requestedWidth, available); // At very narrow widths keep a complete card; omit peek.
        }

        internal override bool IsWhollyShown(int index, float offset, float viewport)
        {
            Extent(index, offset, out float start, out float width);
            return start >= -.01f && start + width <= viewport + .01f;
        }

        internal override void Extent(int index, float offset, out float start, out float size)
        {
            if (_itemWidths is { } widths)
            {
                start = _starts![index] - offset;
                size = MathF.Max(1, widths[index]);
                return;
            }

            start = (index * (_cardWidth + _spacing)) - offset;
            size = _cardWidth;
        }

        internal override void SetDisplayOffset(float offset)
        {
            if (MathF.Abs(offset - _displayOffset) < .01f)
            {
                return;
            }

            _displayOffset = offset;
            UpdateParallax();
            Reconcile();
        }

        private void UpdateParallax()
        {
            if (_panes is null || !(_itemHeight > 0) || _itemWidths is not { } widths)
            {
                return;
            }

            float viewport = float.IsFinite(_viewportWidth) ? MathF.Max(0, _viewportWidth) : 0;
            for (int i = 0; i < _panes.Length; i++)
            {
                _panes[i].SetParallax(MaterialCarouselParallax.Calculate(
                    _starts![i] - _displayOffset, MathF.Max(1, widths[i]), _itemHeight, 0, viewport));
            }
        }

        internal override bool SetViewportWidth(float width)
        {
            if (!float.IsFinite(width) || float.IsFinite(_viewportWidth) && MathF.Abs(_viewportWidth - width) < .1f)
            {
                return false;
            }

            _viewportWidth = width;
            if (_itemWidths is not null)
            {
                UpdateParallax();
                return false;
            }

            _cardWidth = CardWidth(width);
            InvalidateLayout();
            return true;
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            if (_itemWidths is null)
            {
                _cardWidth = CardWidth(constraints.MaxWidth);
            }

            _itemHeight = 0;
            for (int i = 0; i < children.Count; i++)
            {
                LayoutChild child = children[i];
                MaterialCarouselCell cell = CellOf(child);
                Extent(cell.Index, 0, out float x, out float width);
                cell.SetItemSize(width);
                child.Measure(new Constraints(width, width, constraints.MinHeight, constraints.MaxHeight));
                child.Place(x, 0);
                if (i == 0)
                {
                    _itemHeight = child.Size.Height;
                }
            }

            float extent = 0;
            if (Count > 0)
            {
                Extent(Count - 1, 0, out float lastStart, out float lastWidth);
                extent = lastStart + lastWidth;
            }

            UpdateParallax();
            // An equal-width list can rest on its last card at the start of the viewport.
            float reserve = _fullScreen || _itemWidths is not null ? 0 : MathF.Max(0, Available() - _cardWidth);
            return constraints.Constrain(new Size(extent + reserve, _itemHeight));
        }
    }
}
