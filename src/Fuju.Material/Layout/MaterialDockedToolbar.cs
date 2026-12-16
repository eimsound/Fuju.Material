using Fuju.Accessibility;
using Fuju.Input;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>How a docked toolbar spreads its actions.</summary>
public enum MaterialDockedToolbarArrangement
{
    /// <summary>The first action at the start, the last at the end and equal space between the others.</summary>
    SpaceBetween,

    /// <summary>The actions 32 apart, centred in the toolbar.</summary>
    Fixed,

    /// <summary>The actions one after another from the start: <c>Arrangement.Start</c>.</summary>
    Start,

    /// <summary>The actions one after another, centred: <c>Arrangement.Center</c>.</summary>
    Center,

    /// <summary>The actions one after another up to the end: <c>Arrangement.End</c>.</summary>
    End,

    /// <summary>Equal space before, between and after the actions: <c>Arrangement.SpaceEvenly</c>.</summary>
    SpaceEvenly,

    /// <summary>Equal space between the actions and half of it before the first and after the last: <c>Arrangement.SpaceAround</c>.</summary>
    SpaceAround,
}

/// <summary>Factories for the docked toolbar: the full-width bar of actions at the bottom of a window.</summary>
/// <remarks>
/// The docked toolbar is androidx.compose.material3 1.5.0's <c>FlexibleBottomAppBar</c> (AppBar.kt), which reads
/// DockedToolbarTokens: 64 high, 16 before the first action and after the last, a surface container, and the actions
/// spaced between by default. A <see cref="MaterialBottomAppBarScrollBehavior"/> slides the bar away as the content
/// scrolls. The 80-high <c>BottomAppBar</c> with a FAB at its end is <see cref="MaterialBottomAppBar"/>. Not offered:
/// <c>FlexibleBottomAppBar</c>'s own container colour, content padding and height, and an <c>Arrangement.spacedBy</c> of
/// a distance other than the 32 of <see cref="MaterialDockedToolbarArrangement.Fixed"/>.
/// </remarks>
public static class MaterialDockedToolbar
{
    /// <summary>The toolbar's height.</summary>
    public const float Height = 64; // Source: AppBar.kt, BottomAppBarDefaults.FlexibleBottomAppBarHeight (DockedToolbarTokens.ContainerHeight).

    /// <summary>The space before the first action and after the last.</summary>
    public const float HorizontalPadding = 16; // Source: AppBar.kt, BottomAppBarDefaults.FlexibleContentPadding (DockedToolbarTokens.ContainerLeadingSpace and ContainerTrailingSpace).

    /// <summary>The space between two actions of a <see cref="MaterialDockedToolbarArrangement.Fixed"/> toolbar.</summary>
    public const float FixedSpacing = 32; // Source: AppBar.kt, BottomAppBarDefaults.FlexibleFixedHorizontalArrangement (DockedToolbarTokens.ContainerMaxSpacing).

    /// <summary>Creates a docked toolbar in the surface-container colours.</summary>
    internal static Node Standard(MaterialDockedToolbarArrangement arrangement, params Node[] actions) => Build(actions, false, arrangement);

    /// <summary>Creates a docked toolbar that a scroll behaviour slides away.</summary>
    internal static Node Create(Node[] actions, MaterialDockedToolbarArrangement arrangement, bool vibrant,
        MaterialBottomAppBarScrollBehavior? scrollBehavior)
    {
        Node bar = Build(actions, vibrant, arrangement);
        return scrollBehavior is null ? bar : scrollBehavior.Host(bar);
    }

    /// <summary>Creates a docked toolbar in the vibrant colours.</summary>
    internal static Node Vibrant(MaterialDockedToolbarArrangement arrangement, params Node[] actions) => Build(actions, true, arrangement);

    private static Node Build(Node[] actions, bool vibrant, MaterialDockedToolbarArrangement arrangement)
    {
        ArgumentNullException.ThrowIfNull(actions);
        if (!Enum.IsDefined(arrangement))
            throw new ArgumentOutOfRangeException(nameof(arrangement));
        Node[] slots = actions;
        var strip = new Strip(slots, arrangement);
        strip.OnControlKeyDown(e =>
        {
            // Ours: Compose's bar leaves its actions to Tab alone. The arrow keys move between them here as they do in
            // a desktop toolbar, skipping disabled actions and mirrored in a right-to-left layout.
            if (e.Handled ||
                e.Key.Named is not (NamedKey.ArrowLeft or NamedKey.ArrowRight)) return;
            Node? focused = e.Target;
            int current = Array.FindIndex(slots, slot => focused is not null && slot.IsAncestorOrSelf(focused));
            if (current < 0)
            {
                return;
            }
            int step = e.Key.Named == NamedKey.ArrowRight ? 1 : -1;
            if (focused!.IsRightToLeft)
            {
                step = -step;
            }
            int next = current;
            for (int i = 0; i < slots.Length; i++)
            {
                next += step;
                if (next < 0 || next >= slots.Length)
                {
                    return;
                }
                if (!slots[next].IsEffectivelyEnabled)
                {
                    continue;
                }
                if (!slots[next].Focus())
                {
                    return;
                }
                Scroller.BringIntoView(slots[next]);
                e.Handled = true;
                return;
            }
        });
        // Ours: Compose's Row gives actions that do not fit no room, and offers AppBarRow's overflow menu for that case.
        // The actions here scroll sideways instead, so that every one of them stays reachable in a narrow window.
        ScrollViewNode scroller = ScrollView(strip, ScrollAxes.Horizontal).ScrollBars(false).Clip().Focusable(false);
        // Source: AppBar.kt, FlexibleBottomAppBar: `containerColor = BottomAppBarDefaults.containerColor`
        // (BottomAppBarTokens.ContainerColor, SurfaceContainer), `contentColor = contentColorFor(containerColor)`, the
        // CornerNone shape and no tonal elevation.
        // Ours: the vibrant colours are the ones the vibrant floating toolbar has (FloatingToolbarDefaults
        // .vibrantFloatingToolbarColors); Compose's docked bar takes a container colour and has no vibrant default.
        // Ours: Compose gives the bar no role and no name. A desktop screen reader is told it is a toolbar, named
        // "Toolbar" until the caller names it with AccessibleName.
        return new Bar(scroller, strip)
            .Background(vibrant ? MaterialColors.PrimaryContainer : MaterialColors.SurfaceContainer)
            .Foreground(vibrant ? MaterialColors.OnPrimaryContainer : MaterialColors.OnSurface)
            .Role(SemanticRole.Toolbar).DefaultName(static () => MaterialText.Toolbar);
    }

    /// <summary>The bar: as wide as it is allowed to be and 64 high, around the scrolling strip of actions.</summary>
    private sealed class Bar : Layout
    {
        private readonly Strip _strip;

        public Bar(Node scroller, Strip strip)
        {
            _strip = strip;
            AddChild(scroller);
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            // Source: AppBar.kt, BottomAppBarLayout: `Modifier.fillMaxWidth()…height(containerHeight)`.
            float height = Math.Clamp(Height, constraints.MinHeight, constraints.MaxHeight);
            bool bounded = float.IsFinite(constraints.MaxWidth);
            // The strip is told how wide the bar is before the scrolling container measures it, because that container
            // offers its content unlimited width and the strip has to spread its actions over the bar's.
            _strip.SetViewport(bounded ? constraints.MaxWidth : 0);
            Size content = default;
            if (children.Count > 0)
            {
                content = children[0].Measure(new Constraints(
                    bounded ? constraints.MaxWidth : constraints.MinWidth, constraints.MaxWidth, height, height));
                children[0].Place(0, 0);
            }

            return new Size(bounded ? constraints.MaxWidth : MathF.Max(content.Width, constraints.MinWidth), height);
        }
    }

    /// <summary>The actions in a row with the bar's padding at its ends, at least as wide as the bar.</summary>
    private sealed class Strip : Layout
    {
        private readonly int _count;
        private readonly MaterialDockedToolbarArrangement _arrangement;
        private float _viewport;

        public Strip(Node[] actions, MaterialDockedToolbarArrangement arrangement)
        {
            _count = actions.Length;
            _arrangement = arrangement;
            foreach (Node action in actions)
            {
                ArgumentNullException.ThrowIfNull(action);
                AddChild(action);
            }
        }

        public void SetViewport(float width)
        {
            if (_viewport == width)
                return;
            _viewport = width;
            InvalidateLayout();
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            int count = children.Count;
            Span<float> widths = count <= 32 ? stackalloc float[count] : new float[count];
            Span<float> heights = count <= 32 ? stackalloc float[count] : new float[count];
            float total = 0, tallest = 0;
            for (int i = 0; i < count; i++)
            {
                Size size = children[i].Measure(new Constraints(0, float.PositiveInfinity, 0, constraints.MaxHeight));
                widths[i] = size.Width;
                heights[i] = size.Height;
                total += size.Width;
                tallest = MathF.Max(tallest, size.Height);
            }

            float height = float.IsFinite(constraints.MaxHeight) ? constraints.MaxHeight : MathF.Max(tallest, constraints.MinHeight);
            float fixedGaps = _arrangement == MaterialDockedToolbarArrangement.Fixed ? FixedSpacing * MathF.Max(0, count - 1) : 0;
            float width = MathF.Max(total + fixedGaps + (2 * HorizontalPadding), _viewport);
            float room = width - (2 * HorizontalPadding) - total;
            float x, gap = 0;
            switch (_arrangement)
            {
                case MaterialDockedToolbarArrangement.Fixed:
                    // Source: AppBar.kt, BottomAppBarDefaults.FlexibleFixedHorizontalArrangement:
                    // `Arrangement.spacedBy(ContainerMaxSpacing, Alignment.CenterHorizontally)`.
                    gap = FixedSpacing;
                    x = HorizontalPadding + ((room - fixedGaps) / 2);
                    break;
                // Source: foundation-layout Arrangement.kt, Start, Center, End, SpaceEvenly and SpaceAround
                // (placeLeftOrTop, placeCenter, placeRightOrBottom, placeSpaceEvenly, placeSpaceAround).
                case MaterialDockedToolbarArrangement.Start:
                    x = HorizontalPadding;
                    break;
                case MaterialDockedToolbarArrangement.Center:
                    x = HorizontalPadding + (room / 2);
                    break;
                case MaterialDockedToolbarArrangement.End:
                    x = HorizontalPadding + room;
                    break;
                case MaterialDockedToolbarArrangement.SpaceEvenly:
                    gap = room / (count + 1);
                    x = HorizontalPadding + gap;
                    break;
                case MaterialDockedToolbarArrangement.SpaceAround:
                    gap = count > 0 ? room / count : 0;
                    x = HorizontalPadding + (gap / 2);
                    break;
                default:
                    // Source: AppBar.kt, BottomAppBarDefaults.FlexibleHorizontalArrangement: Arrangement.SpaceBetween,
                    // which puts a single child at the start.
                    gap = count > 1 ? room / (count - 1) : 0;
                    x = HorizontalPadding;
                    break;
            }

            for (int i = 0; i < count; i++)
            {
                // Source: AppBar.kt, BottomAppBarLayout: `verticalAlignment = Alignment.CenterVertically`.
                children[i].Place(x, (height - heights[i]) / 2);
                x += widths[i] + gap;
            }

            return new Size(width, height);
        }
    }
}
