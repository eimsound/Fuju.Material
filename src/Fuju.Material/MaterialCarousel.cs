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
/// <remarks>This initial horizontal snap variant uses stable card anchors. It does not implement dynamic keylines,
/// full Compose multi-browse behavior, or native mouse dragging.</remarks>
public static class MaterialCarousel
{
    /// <summary>Creates an equal-card horizontal carousel with keyboard and scroll snapping.</summary>
    /// <param name="items">Carousel item nodes, in reading order.</param>
    /// <param name="itemWidth">Stable width shared by every card in logical pixels.</param>
    /// <param name="accessibleName">Accessible name for the carousel region.</param>
    /// <param name="itemSpacing">Gap between items.</param>
    public static Node Horizontal(Node[] items, float itemWidth = 140,
        string accessibleName = "Carousel", float itemSpacing = 8)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentException.ThrowIfNullOrWhiteSpace(accessibleName);
        if (items.Length == 0) throw new ArgumentException("At least one item is required.", nameof(items));
        if (!float.IsFinite(itemWidth) || itemWidth <= 0 || !float.IsFinite(itemSpacing) || itemSpacing < 0)
            throw new ArgumentOutOfRangeException(nameof(itemWidth), "Card width and spacing must be finite and non-negative.");

        CarouselViewport? viewport = null;
        Node[] cells = new Node[items.Length];
        for (int i = 0; i < items.Length; i++)
        {
            int index = i;
            cells[i] = Stack(items[i])
                .AlignItems(Align.Stretch).Role(SemanticRole.Group)
                .AccessibleName($"{accessibleName} item {i + 1} of {items.Length}")
                .OnControlKeyDown(e =>
                {
                    if (e.Kind != KeyEventKind.Down || e.Handled ||
                        e.Key.Named is not (NamedKey.ArrowLeft or NamedKey.ArrowRight)) return;
                    int direction = e.Key.Named == NamedKey.ArrowRight ? 1 : -1;
                    if (cells[index].IsRightToLeft) direction = -direction;
                    int target = Math.Clamp(index + direction, 0, cells.Length - 1);
                    cells[target].Focus();
                    viewport?.ScrollToItem(target);
                    e.Handled = true;
                })
                .Focusable(true);
        }

        CarouselStrip strip = new(cells, itemWidth, itemSpacing);
        viewport = new(strip);
        return viewport
            .Role(SemanticRole.Group).AccessibleName(accessibleName).TestId("material-carousel");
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

        internal CarouselViewport(CarouselStrip strip)
        {
            _items = strip.Items;
            _strip = strip;
            _scroll = ScrollView(strip, ScrollAxes.Horizontal).ScrollBars(false).Clip();
            _scroll.OnPreviewScroll(OnScroll);
            AddChild(_scroll);
        }

        internal void ScrollToItem(int index) => ScrollToAnchor(_strip.AnchorAt(index));

        private void ScrollToAnchor(float anchor) => _scroll.ScrollTo(anchor, 0,
            animate: _clock is { ReducesMotion: false });

        protected override void OnMount() => _clock = WindowHost?.Clock;

        protected override void OnUnmount()
        {
            _clock?.Remove(this);
            _clock = null;
            _pending = _snapping = false;
            _horizontalGesture = false;
        }

        private void OnScroll(ScrollEventArgs e)
        {
            bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
            bool horizontal = MathF.Abs(e.DeltaX) >= .001f || shift && MathF.Abs(e.DeltaY) >= .001f;
            bool phaseEnd = e.Phase is ScrollPhase.Ended or ScrollPhase.Cancelled;
            if (!horizontal && !(phaseEnd && _horizontalGesture)) return;
            if (_snapping)
            {
                _scroll.ScrollTo(_scroll.ScrollOffset.X, 0);
                _snapping = false;
            }
            if (e.Phase is ScrollPhase.Began or ScrollPhase.Changed) _horizontalGesture = true;
            if (phaseEnd)
            {
                _horizontalGesture = false;
                Schedule();
            }
            else if (e.Phase == ScrollPhase.None) Schedule();
        }

        private void Schedule()
        {
            if (_clock is null || _snapping) return;
            // Ours: debounce native wheel glide completion; Fuju exposes phase-less wheel events.
            _quietUntil = _clock.Now.Ticks + TimeSpan.FromMilliseconds(120).Ticks;
            _pending = true;
            _clock.Add(this);
        }

        bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
        {
            if (!_pending && !_snapping) return false;
            if (_pending)
            {
                if (now.Ticks < _quietUntil || _scroll.IsScrollAnimating) return true;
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
                if (MathF.Abs(current - best) < .5f) return false;
                _snapping = true;
                _scroll.ScrollTo(best, 0, animate: !reduceMotion && !_clock!.ReducesMotion);
                if (!_scroll.IsScrollAnimating) { _snapping = false; return false; }
                return true;
            }
            if (_scroll.IsScrollAnimating) return true;
            _snapping = false;
            return false;
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            LayoutChild child = children[0];
            _strip.SetViewportWidth(constraints.MaxWidth);
            child.Measure(constraints);
            child.Place(0, 0);
            return constraints.Constrain(child.Size);
        }
    }

    private const float PeekWidth = 32;
    private const float MinimumCardWidth = 64;

    /// <summary>Measures equal cards and stable logical anchors once per viewport constraint.</summary>
    private sealed class CarouselStrip : Layout
    {
        private readonly float _requestedWidth;
        private readonly float _spacing;
        private float _viewportWidth = float.NaN;
        private float _cardWidth;

        internal CarouselStrip(Node[] items, float requestedWidth, float spacing)
        {
            Items = items;
            _requestedWidth = requestedWidth;
            _spacing = spacing;
            foreach (Node item in items) AddChild(item);
        }

        internal Node[] Items { get; }
        internal void SetViewportWidth(float width)
        {
            if (!float.IsFinite(width) || float.IsFinite(_viewportWidth) && MathF.Abs(_viewportWidth - width) < .1f) return;
            _viewportWidth = width;
            InvalidateLayout();
        }
        internal float AnchorAt(int index) => index * (_cardWidth + _spacing);

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            // The first pass can be unbounded; keep a useful preferred card until a finite viewport arrives.
            float available = float.IsFinite(_viewportWidth) ? MathF.Max(0, _viewportWidth) : _requestedWidth + PeekWidth + _spacing;
            float withPeek = available - PeekWidth - _spacing;
            _cardWidth = withPeek >= MinimumCardWidth
                ? MathF.Min(_requestedWidth, withPeek)
                : MathF.Min(_requestedWidth, available); // At very narrow widths keep a complete card; omit peek.
            float x = 0;
            for (int i = 0; i < children.Count; i++)
            {
                LayoutChild child = children[i];
                child.Measure(new Constraints(_cardWidth, _cardWidth, constraints.MinHeight, constraints.MaxHeight));
                child.Place(x, 0);
                x += _cardWidth + _spacing;
            }
            if (children.Count > 0) x -= _spacing;
            float reserve = MathF.Max(0, available - _cardWidth);
            return constraints.Constrain(new Size(x + reserve, children.Count == 0 ? 0 : children[0].Size.Height));
        }
    }
}
