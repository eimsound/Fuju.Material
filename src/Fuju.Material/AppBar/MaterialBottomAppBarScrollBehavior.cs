using Fuju.Input;

namespace Fuju.Material;

/// <summary>
/// The state a bottom app bar or a docked toolbar shares with the scrolling content above it, and the behaviour AppBar.kt's
/// <c>BottomAppBarDefaults.exitAlwaysScrollBehavior</c> gives it: the bar leaves as the content scrolls toward its end
/// and returns as it scrolls back. Give it to the bar and bind it to the content's scroller with
/// <see cref="Bind{T}(T)"/>.
/// </summary>
/// <remarks>
/// <para>
/// Compose's behaviour is a <c>NestedScrollConnection</c> whose <c>onPostScroll</c> moves the bar by what the content
/// consumed and consumes nothing itself. Fuju has no such connection, so the behaviour follows the bound scroller's
/// offset, which is what the content consumed: a wheel, a trackpad, a touch drag, a key and the scroll bar all move the
/// bar, and so does a scroll the application makes.
/// </para>
/// <para>
/// Ours: Fuju reports neither the end of a scroll nor its velocity, so a bar left partly out settles 100 ms after the
/// content last moved, and a fling's left-over velocity is not carried into the bar. Fuju has no signal that a screen
/// reader is running, so the behaviour is not switched off for one as Compose switches it off under touch exploration.
/// </para>
/// </remarks>
public sealed class MaterialBottomAppBarScrollBehavior
{
    // Source: AppBar.kt, BottomAppBarDefaults.snapAnimationSpec: MotionSchemeKeyTokens.FastSpatial.
    private readonly ExitAlwaysScrollState _state = new(MaterialMotion.SpatialFast);

    private MaterialBottomAppBarScrollBehavior(Func<bool>? canScroll) => _state.CanScroll = canScroll;

    /// <summary>The bar leaves as the content scrolls toward its end and returns as soon as it scrolls back.</summary>
    /// <param name="canScroll">Whether the content's scrolling moves the bar; <see langword="null"/> for always.</param>
    public static MaterialBottomAppBarScrollBehavior ExitAlways(Func<bool>? canScroll = null) => new(canScroll);

    /// <summary>Whether the bar keeps its height: <c>BottomAppBarScrollBehavior.isPinned</c>, which exit-always is not.</summary>
    public bool IsPinned => false;

    /// <summary>
    /// How far the bar may leave, as a negative number of logical pixels: <c>BottomAppBarState.heightOffsetLimit</c>.
    /// The bar sets it to its height when it is laid out.
    /// </summary>
    public float HeightOffsetLimit => _state.Limit;

    /// <summary>How far the bar has left, from 0 to <see cref="HeightOffsetLimit"/>: <c>BottomAppBarState.heightOffset</c>. Tracked.</summary>
    public float HeightOffset => _state.Offset;

    /// <summary>From 0, in place, to 1, gone: <c>BottomAppBarState.collapsedFraction</c>. Tracked.</summary>
    public float CollapsedFraction => _state.CollapsedFraction;

    /// <summary>
    /// How far the content has scrolled, as a negative number of logical pixels: <c>BottomAppBarState.contentOffset</c>.
    /// Tracked.
    /// </summary>
    public float ContentOffset => _state.ContentOffset;

    /// <summary>Binds the behaviour to the scroller whose content the bar sits under, and returns the scroller. Bind once.</summary>
    /// <param name="scroller">A vertically scrolling container: a <c>ScrollView</c> or a list.</param>
    public T Bind<T>(T scroller) where T : Scroller => _state.Bind(scroller);

    internal ExitAlwaysScrollState State => _state;

    /// <summary>Puts a bar under the behaviour: AppBar.kt's BottomAppBarLayout, the part around its Surface.</summary>
    internal Node Host(Node bar) => new BarHost(bar, _state);

    private sealed class BarHost : Layout
    {

        private readonly ExitAlwaysScrollState _state;

        internal BarHost(Node bar, ExitAlwaysScrollState state)
        {
            _state = state;
            AddChild(bar);
            ClipsContent = true;
            Binding<float>.Start(this, () => state.Offset, static (node, _) => ((BarHost)node).InvalidateLayout());
            // Source: AppBar.kt, BottomAppBarLayout, appBarDragModifier: a vertical drag on the bar moves it,
            // `heightOffset -= delta`, and it settles when the drag stops.
            this.Draggable(e =>
            {
                if (e.Phase == DragPhase.Moved)
                    _state.DragBy(-e.Delta.Y, WindowHost?.Clock);
                else if (e.Phase is DragPhase.Ended or DragPhase.Cancelled)
                    _state.DragEnded(WindowHost?.Clock);
            }, ExitAlwaysScrollState.DragThreshold, systemMultiple: 1);
        }

        // Source: AppBar.kt, BottomAppBarLayout: `heightOffsetLimit = -placeable.height`, the layout's height is
        // `(placeable.height + heightOffset).coerceAtLeast(0f)` and the bar is placed at its top, so the part that has
        // left is the bar's lower part, past the layout's end. The Surface's shape clips it.
        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            if (children.Count == 0)
                return default;
            Size bar = children[0].Measure(new Constraints(constraints.MinWidth, constraints.MaxWidth, 0, constraints.MaxHeight));
            children[0].Place(0, 0);
            _state.Limit = -bar.Height;
            return new Size(bar.Width, MathF.Max(0, bar.Height + _state.Offset));
        }
    }
}
