using Fuju;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>A horizontal carousel with equal-width cards and snap scrolling.</summary>
/// <remarks>HorizontalUncontained uses equal-width cards with a fixed leading peek reserve; it is not a full
/// Compose keyline strategy. Horizontal and HorizontalMultiBrowse provide their own snapping behavior.</remarks>
public static class MaterialCarousel
{
    /// <summary>Creates an equal-card horizontal carousel with keyboard and scroll snapping.</summary>
    /// <param name="items">Carousel item nodes, in reading order.</param>
    /// <param name="itemWidth">Stable width shared by every card in logical pixels.</param>
    /// <param name="accessibleName">Accessible name for the carousel region.</param>
    /// <param name="itemSpacing">Gap between items.</param>
    /// <param name="parallax">Whether each item is masked and moved as it enters and leaves the viewport.</param>
    internal static Node Horizontal(Node[] items, float itemWidth = 140,
        string accessibleName = "Carousel", float itemSpacing = 8, bool parallax = false)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentException.ThrowIfNullOrWhiteSpace(accessibleName);
        if (items.Length == 0)
        {
            throw new ArgumentException("At least one item is required.", nameof(items));
        }
        if (!float.IsFinite(itemWidth) || itemWidth <= 0 || !float.IsFinite(itemSpacing) || itemSpacing < 0)
            throw new ArgumentOutOfRangeException(nameof(itemWidth), "Card width and spacing must be finite and non-negative.");

        CarouselSites sites = new();
        MaterialCarouselParallaxPane[]? panes = parallax ? new MaterialCarouselParallaxPane[items.Length] : null;
        Node[] cells = CreateCells(items, accessibleName, sites, panes);
        CarouselStrip strip = new(cells, itemWidth, itemSpacing, panes: panes);
        CarouselViewport viewport = new(strip);
        sites.Viewport = viewport;
        return viewport
            .Role(SemanticRole.Group).AccessibleName(accessibleName).TestId("material-carousel");
    }

    /// <summary>The viewport the cells scroll, shared with the key handlers that the cells create.</summary>
    private sealed class CarouselSites
    {
        internal CarouselViewport? Viewport;
    }

    /// <summary>Builds one focusable, named cell per item, wrapping the content in a parallax pane when asked.</summary>
    private static Node[] CreateCells(Node[] items, string accessibleName, CarouselSites sites,
        MaterialCarouselParallaxPane[]? panes)
    {
        Node[] cells = new Node[items.Length];
        for (int i = 0; i < items.Length; i++)
        {
            int index = i;
            Node content = items[i];
            if (panes is not null)
            {
                MaterialCarouselParallaxPane pane = new(content);
                panes[i] = pane;
                content = pane;
            }
            cells[i] = Stack(content)
                .AlignItems(Align.Stretch).Role(SemanticRole.Group)
                .AccessibleName($"{accessibleName} item {i + 1} of {items.Length}")
                .OnControlKeyDown(e =>
                {
                    if (e.Kind != KeyEventKind.Down || e.Handled ||
                        e.Key.Named is not (NamedKey.ArrowLeft or NamedKey.ArrowRight))
                    {
                        return;
                    }
                    int direction = e.Key.Named == NamedKey.ArrowRight ? 1 : -1;
                    if (cells[index].IsRightToLeft)
                    {
                        direction = -direction;
                    }
                    int target = Math.Clamp(index + direction, 0, cells.Length - 1);
                    cells[target].Focus();
                    sites.Viewport?.ScrollToItem(target);
                    e.Handled = true;
                })
                .Focusable(true);
        }
        return cells;
    }

    private sealed class CarouselViewport : Layout, IAnimator
    {
        private readonly Node[] _items;
        private readonly ScrollViewNode _scroll;
        private readonly CarouselStrip _strip;
        private AnimationClock? _clock;
        private long _quietUntil;
        private bool _pending;
        private bool _snapping;
        private bool _horizontalGesture;
        private Effect? _offsetEffect;
        private bool _snapEnabled = true;

        internal CarouselViewport(CarouselStrip strip)
        {
            _items = strip.Items;
            _strip = strip;
            _scroll = ScrollView(strip, ScrollAxes.Horizontal).ScrollBars(false).Clip();
            // Runs after the scroll view's own handler, which has by then moved the content or ended the snap's glide.
            _scroll.OnScroll(OnScroll);
            AddChild(_scroll);
        }

        internal void ScrollToItem(int index)
        {
            if (_snapEnabled)
            {
                ScrollToAnchor(_strip.AnchorAt(index));
            }
            else
            {
                Rect item = _items[index].Bounds;
                Rect viewport = _scroll.Bounds;
                if (item.X < viewport.X || item.Right > viewport.Right)
                    Scroller.BringIntoView(_items[index]);
            }
        }
        internal void SetSnapping(bool enabled) => _snapEnabled = enabled;

        private void ScrollToAnchor(float anchor) => _scroll.ScrollTo(anchor, 0,
            animate: _clock is { ReducesMotion: false });

        protected override void OnMount()
        {
            _clock = WindowHost?.Clock;
            _offsetEffect = Effect.Start(() => _strip.SetDisplayOffset(_scroll.ScrollOffset.X));
        }

        protected override void OnUnmount()
        {
            _clock?.Remove(this);
            _offsetEffect?.Dispose();
            _offsetEffect = null;
            _clock = null;
            _pending = _snapping = false;
            _horizontalGesture = false;
        }

        private void OnScroll(ScrollEventArgs e)
        {
            if (!_snapEnabled)
            {
                return;
            }
            bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
            bool horizontal = MathF.Abs(e.DeltaX) >= .001f || shift && MathF.Abs(e.DeltaY) >= .001f;
            bool phaseEnd = e.Phase is ScrollPhase.Ended or ScrollPhase.Cancelled;
            if (!horizontal && !(phaseEnd && _horizontalGesture))
            {
                return;
            }
            // The scroll view replaced the snap's glide with this movement, so stopping it here would lose the movement.
            _snapping = false;
            if (e.Phase is ScrollPhase.Began or ScrollPhase.Changed)
            {
                _horizontalGesture = true;
            }
            if (phaseEnd)
            {
                _horizontalGesture = false;
                Schedule();
            }
            else if (e.Phase == ScrollPhase.None) Schedule();
        }

        private void Schedule()
        {
            if (_clock is null || _snapping)
            {
                return;
            }
            // Ours: debounce native wheel glide completion; Fuju exposes phase-less wheel events.
            _quietUntil = _clock.Now.Ticks + TimeSpan.FromMilliseconds(120).Ticks;
            _pending = true;
            _clock.Add(this);
        }

        bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
        {
            if (!_snapEnabled)
            {
                return false;
            }
            if (!_pending && !_snapping)
            {
                return false;
            }
            if (_pending)
            {
                if (now.Ticks < _quietUntil || _scroll.IsScrollAnimating)
                {
                    return true;
                }
                _pending = false;
                float current = _scroll.ScrollOffset.X;
                float max = _scroll.MaxScrollOffset.X;
                float best = 0;
                float distance = float.MaxValue;
                for (int i = 0; i < _items.Length; i++)
                {
                    float anchor = Math.Clamp(_strip.AnchorAt(i), 0, max);
                    if (MathF.Abs(current - anchor) < distance) { distance = MathF.Abs(current - anchor); best = anchor; }
                }
                if (MathF.Abs(current - best) < .5f)
                {
                    return false;
                }
                _snapping = true;
                _scroll.ScrollTo(best, 0, animate: !reduceMotion && !_clock!.ReducesMotion);
                if (!_scroll.IsScrollAnimating) { _snapping = false; return false; }
                return true;
            }
            if (_scroll.IsScrollAnimating)
            {
                return true;
            }
            _snapping = false;
            return false;
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            LayoutChild child = children[0];
            bool resized = _strip.SetViewportWidth(constraints.MaxWidth);
            child.Measure(constraints);
            if (resized && (_strip.IsHero || _strip.IsFullScreen))
            {
                int focused = Array.FindIndex(_items, static item => item.IsFocused);
                if (focused >= 0)
                {
                    _scroll.ScrollTo(_strip.AnchorAt(focused), 0);
                }
            }
            if (resized)
            {
                child.Measure(constraints);
            }
            child.Place(0, 0);
            return constraints.Constrain(child.Size);
        }
    }

    private const float PeekWidth = 32;
    private const float MinimumCardWidth = 64;

    /// <summary>Horizontal carousel with free scrolling and no settling between scroll positions.</summary>
    /// <remarks>Free scrolling is the mixed-aspect row: its items get the reference's parallax scroll effect as they
    /// enter and leave the viewport.</remarks>
    internal static Node HorizontalUncontained(Node[] items, float itemWidth = 180,
        string accessibleName = "Carousel", float itemSpacing = 8)
    {
        Node snapped = Horizontal(items, itemWidth, accessibleName, itemSpacing, parallax: true);
        CarouselViewport viewport = (CarouselViewport)snapped;
        viewport.SetSnapping(false);
        return viewport;
    }

    /// <summary>Free-scrolling carousel whose items keep their own widths, for a mixed-aspect row.</summary>
    /// <remarks>Official Material 3 uncontained carousel with items of different aspects; the pinned source's
    /// dedicated carousel gives every item one width and leaves mixed aspects to the parallax effect on a list.</remarks>
    internal static Node HorizontalMixed(Node[] items, float[] itemWidths, string accessibleName = "Carousel",
        float itemSpacing = 8)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(itemWidths);
        ArgumentException.ThrowIfNullOrWhiteSpace(accessibleName);
        if (items.Length == 0)
        {
            throw new ArgumentException("At least one item is required.", nameof(items));
        }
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
        if (!float.IsFinite(itemSpacing) || itemSpacing < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(itemSpacing), "Spacing must be finite and non-negative.");
        }

        CarouselSites sites = new();
        MaterialCarouselParallaxPane[] panes = new MaterialCarouselParallaxPane[items.Length];
        Node[] cells = CreateCells(items, accessibleName, sites, panes);
        CarouselStrip strip = new(cells, 0, itemSpacing, panes: panes, itemWidths: itemWidths);
        CarouselViewport viewport = new(strip);
        sites.Viewport = viewport;
        viewport.SetSnapping(false);
        return viewport.Role(SemanticRole.Group).AccessibleName(accessibleName).TestId("material-carousel");
    }

    /// <summary>Edge-to-edge carousel whose items fill its width and snap one at a time.</summary>
    /// <remarks>Official Material 3 full-screen carousel layout: no side inset, a 16 dp gap and a page per item;
    /// absent from the pinned source, which has no full-screen form.</remarks>
    internal static Node HorizontalFullScreen(Node[] items, string accessibleName = "Carousel", float itemSpacing = 16)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentException.ThrowIfNullOrWhiteSpace(accessibleName);
        if (items.Length == 0)
        {
            throw new ArgumentException("At least one item is required.", nameof(items));
        }
        if (!float.IsFinite(itemSpacing) || itemSpacing < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(itemSpacing), "Spacing must be finite and non-negative.");
        }

        CarouselSites sites = new();
        Node[] cells = CreateCells(items, accessibleName, sites, panes: null);
        CarouselStrip strip = new(cells, 0, itemSpacing, fullScreen: true);
        CarouselViewport viewport = new(strip);
        sites.Viewport = viewport;
        return viewport.Role(SemanticRole.Group).AccessibleName(accessibleName).TestId("material-carousel");
    }

    /// <summary>Horizontal carousel with interpolated focal and compact card widths.</summary>
    internal static Node HorizontalMultiBrowse(Node[] items, float itemWidth = 180, float compactWidth = 96,
        string accessibleName = "Carousel", float itemSpacing = 8)
        => CreateMultiBrowse(items, itemWidth, compactWidth, accessibleName, itemSpacing, hero: false);

    /// <summary>Horizontal carousel whose focal card is centered at each stable snap anchor.</summary>
    internal static Node HorizontalHero(Node[] items, float itemWidth = 260, float compactWidth = 120,
        string accessibleName = "Carousel", float itemSpacing = 8)
        => CreateMultiBrowse(items, itemWidth, compactWidth, accessibleName, itemSpacing, hero: true);

    private static Node CreateMultiBrowse(Node[] items, float itemWidth, float compactWidth,
        string accessibleName, float itemSpacing, bool hero)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentException.ThrowIfNullOrWhiteSpace(accessibleName);
        if (items.Length == 0)
        {
            throw new ArgumentException("At least one item is required.", nameof(items));
        }
        if (!float.IsFinite(itemWidth) || itemWidth <= 0 || !float.IsFinite(compactWidth) || compactWidth <= 0 ||
            compactWidth > itemWidth || !float.IsFinite(itemSpacing) || itemSpacing < 0)
            throw new ArgumentOutOfRangeException(nameof(itemWidth));
        CarouselSites sites = new();
        Node[] cells = CreateCells(items, accessibleName, sites, panes: null);
        CarouselStrip strip = new(cells, itemWidth, itemSpacing, compactWidth, hero);
        CarouselViewport viewport = new(strip);
        sites.Viewport = viewport;
        return viewport.Role(SemanticRole.Group).AccessibleName(accessibleName).TestId("material-carousel");
    }

    /// <summary>Measures focal and compact keylines. Hero pins a centered focal card with symmetric edge space;
    /// its keyline interpolation is a focused approximation and does not model every Compose keyline strategy.</summary>
    private sealed class CarouselStrip : Layout
    {
        private readonly float _requestedWidth;
        private readonly float _spacing;
        private float _viewportWidth = float.NaN;
        private float _cardWidth;
        private readonly float _requestedCompactWidth;
        private readonly MaterialCarouselParallaxPane[]? _panes;
        private readonly float[]? _itemWidths;
        private readonly bool _fullScreen;
        private float _compactWidth;
        private float _displayOffset;
        private float _itemHeight;
        private readonly bool _hero;

        internal CarouselStrip(Node[] items, float requestedWidth, float spacing, float compactWidth = 0, bool hero = false,
            MaterialCarouselParallaxPane[]? panes = null, float[]? itemWidths = null, bool fullScreen = false)
        {
            Items = items;
            _requestedWidth = requestedWidth;
            _spacing = spacing;
            _requestedCompactWidth = compactWidth;
            _compactWidth = compactWidth;
            _panes = panes;
            _itemWidths = itemWidths;
            _fullScreen = fullScreen;
            _hero = hero;
            foreach (Node item in items)
            {
                AddChild(item);
            }
        }

        internal Node[] Items { get; }
        internal bool IsHero => _hero;
        internal bool IsFullScreen => _fullScreen;
        internal void SetDisplayOffset(float offset)
        {
            if (MathF.Abs(offset - _displayOffset) < .01f)
            {
                return;
            }
            _displayOffset = offset;
            if (HasDynamicKeylines)
            {
                InvalidateLayout();
            }
            else if (_panes is not null)
            {
                UpdateParallax();
            }
        }
        private void UpdateParallax()
        {
            if (_panes is null || !(_itemHeight > 0) || !(_cardWidth > 0 || _itemWidths is not null))
            {
                return;
            }
            float viewport = float.IsFinite(_viewportWidth) ? MathF.Max(0, _viewportWidth) : _cardWidth;
            float x = 0;
            for (int i = 0; i < _panes.Length; i++)
            {
                float width = _itemWidths is { } widths ? MathF.Max(1, widths[i]) : _cardWidth;
                MaterialCarouselParallaxInfo info = MaterialCarouselParallax.Calculate(
                    x - _displayOffset, width, _itemHeight, 0, viewport);
                _panes[i].SetParallax(info);
                x += width + _spacing;
            }
        }
        internal bool SetViewportWidth(float width)
        {
            if (!float.IsFinite(width) || float.IsFinite(_viewportWidth) && MathF.Abs(_viewportWidth - width) < .1f)
            {
                return false;
            }
            _viewportWidth = width;
            if (_fullScreen)
            {
                _cardWidth = MathF.Max(0, width);
                InvalidateLayout();
                return true;
            }
            if (_itemWidths is not null)
            {
                UpdateParallax();
                return false;
            }
            if (_requestedCompactWidth > 0)
            {
                float withPeek = width - PeekWidth - _spacing;
                if (_hero)
                {
                    float preview = MathF.Min(_requestedCompactWidth, MathF.Max(0, (width - 2 * _spacing) / 4));
                    _compactWidth = preview;
                    float withPreviews = width - 2 * (preview + _spacing);
                    _cardWidth = withPreviews >= MinimumCardWidth
                        ? MathF.Min(_requestedWidth, withPreviews)
                        : MathF.Min(_requestedWidth, MathF.Max(1, width));
                }
                else
                {
                    _cardWidth = withPeek >= MinimumCardWidth
                        ? MathF.Min(_requestedWidth, withPeek)
                        : MathF.Min(_requestedWidth, MathF.Max(1, width));
                    _compactWidth = MathF.Min(_requestedCompactWidth, _cardWidth);
                }
            }
            InvalidateLayout();
            return true;
        }
        internal float AnchorAt(int index) => index * (_hero ? _compactWidth + _spacing : _cardWidth + _spacing);
        private bool HasDynamicKeylines => _requestedCompactWidth > 0;

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            if (HasDynamicKeylines)
            {
                if (_cardWidth <= 0)
                {
                    _cardWidth = _requestedWidth;
                }
                float step = _cardWidth + _spacing;
                float previewWidth = _hero && _compactWidth <= 0 ? _cardWidth : _compactWidth;
                float anchorStep = _hero ? previewWidth + _spacing : step;
                float offset = Math.Clamp(_displayOffset, 0, MathF.Max(0, (children.Count - 1) * anchorStep));
                int left = Math.Min((int)(offset / anchorStep), children.Count - 1);
                int right = Math.Min(left + 1, children.Count - 1);
                float t = right == left ? 0 : (offset - left * anchorStep) / anchorStep;
                float compactStep = previewWidth + _spacing;
                float viewport = float.IsFinite(_viewportWidth) ? MathF.Max(0, _viewportWidth) : _requestedWidth;
                float edge = _hero ? MathF.Max(0, (viewport - _cardWidth) / 2) : 0;
                float origin = _hero
                    ? edge + (left + (right - left) * t) * (anchorStep - compactStep)
                    : left * (step - compactStep) + (right - left) * (step - compactStep) * t;
                float position = origin;
                for (int i = 0; i < children.Count; i++)
                {
                    LayoutChild child = children[i];
                    float a = i == left ? _cardWidth : previewWidth;
                    float b = i == right ? _cardWidth : previewWidth;
                    float cardWidth = a + (b - a) * t;
                    child.Measure(new Constraints(cardWidth, cardWidth, constraints.MinHeight, constraints.MaxHeight));
                    child.Place(position, 0);
                    position += cardWidth + _spacing;
                }
                float extent = (children.Count - 1) * anchorStep + viewport;
                return constraints.Constrain(new Size(extent, children.Count == 0 ? 0 : children[0].Size.Height));
            }
            // The first pass can be unbounded; keep a useful preferred card until a finite viewport arrives.
            float available = float.IsFinite(_viewportWidth) ? MathF.Max(0, _viewportWidth) : _requestedWidth + PeekWidth + _spacing;
            float x = 0;
            if (_fullScreen)
            {
                _cardWidth = available > 0 ? available : MathF.Max(1, constraints.MaxWidth);
                for (int i = 0; i < children.Count; i++)
                {
                    LayoutChild child = children[i];
                    child.Measure(new Constraints(_cardWidth, _cardWidth, constraints.MinHeight, constraints.MaxHeight));
                    child.Place(x, 0);
                    x += _cardWidth + _spacing;
                }
            }
            else if (_itemWidths is { } widths)
            {
                _cardWidth = MathF.Max(1, widths.Length > 0 ? widths[0] : _requestedWidth);
                for (int i = 0; i < children.Count; i++)
                {
                    LayoutChild child = children[i];
                    float width = MathF.Max(1, widths[i]);
                    child.Measure(new Constraints(width, width, constraints.MinHeight, constraints.MaxHeight));
                    child.Place(x, 0);
                    x += width + _spacing;
                }
            }
            else
            {
                float withPeek = available - PeekWidth - _spacing;
                _cardWidth = withPeek >= MinimumCardWidth
                    ? MathF.Min(_requestedWidth, withPeek)
                    : MathF.Min(_requestedWidth, available); // At very narrow widths keep a complete card; omit peek.
                for (int i = 0; i < children.Count; i++)
                {
                    LayoutChild child = children[i];
                    child.Measure(new Constraints(_cardWidth, _cardWidth, constraints.MinHeight, constraints.MaxHeight));
                    child.Place(x, 0);
                    x += _cardWidth + _spacing;
                }
            }
            if (children.Count > 0)
            {
                x -= _spacing;
            }
            _itemHeight = children.Count == 0 ? 0 : children[0].Size.Height;
            UpdateParallax();
            float reserve = _fullScreen || _itemWidths is not null ? 0 : MathF.Max(0, available - _cardWidth);
            return constraints.Constrain(new Size(x + reserve, _itemHeight));
        }
    }
}
