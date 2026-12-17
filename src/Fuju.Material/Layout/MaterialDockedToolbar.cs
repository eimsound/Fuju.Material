using Fuju.Accessibility;
using Fuju.Input;
using Fuju.Theming;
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
/// scrolls. The 80-high <c>BottomAppBar</c> with a FAB at its end is <see cref="MaterialBottomAppBar"/>.
/// <see cref="MaterialUI.FlexibleBottomAppBar"/> customises the container, padding, height and spacing.
/// </remarks>
public static class MaterialDockedToolbar
{
    /// <summary>The toolbar's height.</summary>
    public const float Height = 64; // Source: AppBar.kt, BottomAppBarDefaults.FlexibleBottomAppBarHeight (DockedToolbarTokens.ContainerHeight).

    /// <summary>The space before the first action and after the last.</summary>
    public const float HorizontalPadding = 16; // Source: AppBar.kt, BottomAppBarDefaults.FlexibleContentPadding (DockedToolbarTokens.ContainerLeadingSpace and ContainerTrailingSpace).

    /// <summary>The space between two actions of a <see cref="MaterialDockedToolbarArrangement.Fixed"/> toolbar.</summary>
    public const float FixedSpacing = 32; // Source: AppBar.kt, BottomAppBarDefaults.FlexibleFixedHorizontalArrangement (DockedToolbarTokens.ContainerMaxSpacing).

    internal static Node Create(Node[] actions, MaterialDockedToolbarArrangement arrangement,
        MaterialBottomAppBarScrollBehavior? scrollBehavior, float expandedHeight, Insets? contentPadding,
        float fixedSpacing, ColorToken? containerColor, ColorToken? contentColor)
    {
        ArgumentNullException.ThrowIfNull(actions);
        if (!Enum.IsDefined(arrangement))
            throw new ArgumentOutOfRangeException(nameof(arrangement));
        if (!IsDistance(fixedSpacing))
            throw new ArgumentOutOfRangeException(nameof(fixedSpacing));

        // Source: AppBar.kt, FlexibleBottomAppBar and BottomAppBarDefaults.FlexibleContentPadding.
        float height = float.IsFinite(expandedHeight) && expandedHeight > 0 ? expandedHeight : Height;
        Insets padding = contentPadding ?? new Insets(HorizontalPadding, 0);
        if (!IsDistance(padding.Start) || !IsDistance(padding.Top) || !IsDistance(padding.End) || !IsDistance(padding.Bottom))
            throw new ArgumentOutOfRangeException(nameof(contentPadding));
        var strip = new Strip(actions, arrangement, padding, fixedSpacing);
        strip.OnControlKeyDown(e =>
        {
            // Ours: Compose's bar leaves its actions to Tab alone. The arrow keys move between them here as they do in
            // a desktop toolbar, skipping hidden or disabled actions and mirrored in a right-to-left layout.
            if (e.Handled || e.Key.Named is not (NamedKey.ArrowLeft or NamedKey.ArrowRight) ||
                e.Target is not { } focused)
                return;
            int current = 0;
            while (current < actions.Length && !actions[current].IsAncestorOrSelf(focused))
                current++;
            if (current == actions.Length)
                return;
            int step = e.Key.Named == NamedKey.ArrowRight ? 1 : -1;
            if (focused.IsRightToLeft)
                step = -step;
            for (int next = current + step; (uint)next < (uint)actions.Length; next += step)
            {
                if (!actions[next].IsEffectivelyVisible || !actions[next].IsEffectivelyEnabled || !actions[next].Focus())
                    continue;
                Scroller.BringIntoView(actions[next]);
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
        ColorToken fill = containerColor ?? MaterialColors.SurfaceContainer;
        ColorToken ink = contentColor ?? MaterialSurface.ContentColorFor(fill);
        Node bar = new Bar(scroller, strip, height).Background(fill)
            .Role(SemanticRole.Toolbar).DefaultName(static () => MaterialText.Toolbar);
        if (ink.IsDefined)
            bar.Foreground(ink);
        return scrollBehavior is null ? bar : scrollBehavior.Host(bar);

        static bool IsDistance(float value) => float.IsFinite(value) && value >= 0;
    }

    /// <summary>The full-width bar around the scrolling strip of actions.</summary>
    private sealed class Bar : Layout
    {
        private readonly Strip _strip;
        private readonly float _height;

        internal Bar(Node scroller, Strip strip, float height)
        {
            _strip = strip;
            _height = height;
            AddChild(scroller);
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            // Source: AppBar.kt, BottomAppBarLayout: `Modifier.fillMaxWidth()…height(containerHeight)`.
            float height = Math.Clamp(_height, constraints.MinHeight, constraints.MaxHeight);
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
        private readonly Insets _padding;
        private readonly float _fixedSpacing;
        private readonly MaterialDockedToolbarArrangement _arrangement;
        private float _viewport;

        internal Strip(Node[] actions, MaterialDockedToolbarArrangement arrangement, Insets padding, float fixedSpacing)
        {
            _padding = padding;
            _fixedSpacing = fixedSpacing;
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
            float total = 0, tallest = 0;
            var slot = new Constraints(0, float.PositiveInfinity, 0, MathF.Max(0, constraints.MaxHeight - _padding.Vertical));
            for (int i = 0; i < count; i++)
            {
                Size size = children[i].Measure(slot);
                total += size.Width;
                tallest = MathF.Max(tallest, size.Height);
            }

            float height = constraints.HasBoundedHeight
                ? constraints.MaxHeight
                : MathF.Max(tallest + _padding.Vertical, constraints.MinHeight);
            float innerHeight = MathF.Max(0, height - _padding.Vertical);
            float fixedGaps = _arrangement == MaterialDockedToolbarArrangement.Fixed ? _fixedSpacing * MathF.Max(0, count - 1) : 0;
            float width = MathF.Max(total + fixedGaps + _padding.Horizontal, _viewport);
            float room = width - _padding.Horizontal - total;
            float x, gap = 0;
            switch (_arrangement)
            {
                case MaterialDockedToolbarArrangement.Fixed:
                    // Source: AppBar.kt, BottomAppBarDefaults.FlexibleFixedHorizontalArrangement:
                    // `Arrangement.spacedBy(ContainerMaxSpacing, Alignment.CenterHorizontally)`.
                    gap = _fixedSpacing;
                    x = _padding.Start + ((room - fixedGaps) / 2);
                    break;
                // Source: foundation-layout Arrangement.kt, Start, Center, End, SpaceEvenly and SpaceAround
                // (placeLeftOrTop, placeCenter, placeRightOrBottom, placeSpaceEvenly, placeSpaceAround).
                case MaterialDockedToolbarArrangement.Start:
                    x = _padding.Start;
                    break;
                case MaterialDockedToolbarArrangement.Center:
                    x = _padding.Start + (room / 2);
                    break;
                case MaterialDockedToolbarArrangement.End:
                    x = _padding.Start + room;
                    break;
                case MaterialDockedToolbarArrangement.SpaceEvenly:
                    gap = room / (count + 1);
                    x = _padding.Start + gap;
                    break;
                case MaterialDockedToolbarArrangement.SpaceAround:
                    gap = count > 0 ? room / count : 0;
                    x = _padding.Start + (gap / 2);
                    break;
                default:
                    // Source: AppBar.kt, BottomAppBarDefaults.FlexibleHorizontalArrangement: Arrangement.SpaceBetween,
                    // which puts a single child at the start.
                    gap = count > 1 ? room / (count - 1) : 0;
                    x = _padding.Start;
                    break;
            }

            for (int i = 0; i < count; i++)
            {
                // Source: AppBar.kt, BottomAppBarLayout: `verticalAlignment = Alignment.CenterVertically`.
                Size size = children[i].Size;
                children[i].Place(x, _padding.Top + ((innerHeight - size.Height) / 2));
                x += size.Width + gap;
            }

            return new Size(width, height);
        }
    }
}
