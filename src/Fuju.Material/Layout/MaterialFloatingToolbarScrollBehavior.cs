using Fuju.Input;

namespace Fuju.Material;

/// <summary>The edge of its parent a floating toolbar leaves by: FloatingToolbar.kt's <c>FloatingToolbarExitDirection</c>.</summary>
public enum MaterialFloatingToolbarExitDirection : byte
{
    /// <summary>The toolbar leaves downward, as one at the bottom of the window does.</summary>
    Bottom,

    /// <summary>The toolbar leaves upward.</summary>
    Top,

    /// <summary>The toolbar leaves toward the logical start.</summary>
    Start,

    /// <summary>The toolbar leaves toward the logical end.</summary>
    End,
}

/// <summary>
/// The state a floating toolbar shares with scrolling content, and the behaviour FloatingToolbar.kt's
/// <c>FloatingToolbarDefaults.exitAlwaysScrollBehavior</c> gives it: the toolbar slides off its parent's edge as the
/// content scrolls toward its end and back as the content scrolls back. Give it to the toolbar and bind it to the
/// content's scroller with <see cref="Bind{T}(T)"/>.
/// </summary>
/// <remarks>
/// <para>
/// The toolbar keeps its place in the layout and is moved inside it. How far it goes is its distance to the edge of its
/// parent, so the parent is what it slides out of: a parent that clips hides it, and one that is the window does too.
/// Whatever the direction, it is the content's vertical scrolling that moves it.
/// </para>
/// <para>
/// Compose's behaviour is a <c>NestedScrollConnection</c> whose <c>onPostScroll</c> moves the toolbar by what the
/// content consumed and consumes nothing itself. Fuju has no such connection, so the behaviour follows the bound
/// scroller's offset, which is what the content consumed: a wheel, a trackpad, a touch drag, a key and the scroll bar
/// all move the toolbar, and so does a scroll the application makes.
/// </para>
/// <para>
/// Ours: Fuju reports neither the end of a scroll nor its velocity, so a toolbar left partly out settles 100 ms after
/// the content last moved, and a fling's left-over velocity is not carried into it. Fuju has no signal that a screen
/// reader is running, so the behaviour is not switched off for one as Compose switches it off under touch exploration.
/// </para>
/// </remarks>
public sealed class MaterialFloatingToolbarScrollBehavior
{
    // Source: FloatingToolbar.kt, FloatingToolbarDefaults.exitAlwaysScrollBehavior: `snapAnimationSpec =
    // MotionSchemeKeyTokens.DefaultEffects.value()`.
    private readonly ExitAlwaysScrollState _state = new(MaterialMotion.EffectsDefault);
    private Node? _owner;

    private MaterialFloatingToolbarScrollBehavior(MaterialFloatingToolbarExitDirection exitDirection)
    {
        if (!Enum.IsDefined(exitDirection))
            throw new ArgumentOutOfRangeException(nameof(exitDirection));
        ExitDirection = exitDirection;
    }

    /// <summary>The toolbar slides off the edge <paramref name="exitDirection"/> names and returns as soon as the content scrolls back.</summary>
    public static MaterialFloatingToolbarScrollBehavior ExitAlways(MaterialFloatingToolbarExitDirection exitDirection) =>
        new(exitDirection);

    /// <summary>The edge the toolbar leaves by: <c>FloatingToolbarScrollBehavior.exitDirection</c>.</summary>
    public MaterialFloatingToolbarExitDirection ExitDirection { get; }

    /// <summary>
    /// How far the toolbar may go, as a negative number of logical pixels: <c>FloatingToolbarState.offsetLimit</c>. It
    /// is the toolbar's distance to its parent's edge, read whenever the toolbar is about to move.
    /// </summary>
    public float OffsetLimit => _state.Limit;

    /// <summary>How far the toolbar has gone, from 0 to <see cref="OffsetLimit"/>: <c>FloatingToolbarState.offset</c>. Tracked.</summary>
    public float Offset => _state.Offset;

    /// <summary>
    /// How far the content has scrolled, as a negative number of logical pixels:
    /// <c>FloatingToolbarState.contentOffset</c>. Tracked.
    /// </summary>
    public float ContentOffset => _state.ContentOffset;

    /// <summary>Binds the behaviour to the scroller whose content the toolbar floats over, and returns the scroller. Bind once.</summary>
    /// <param name="scroller">A vertically scrolling container: a <c>ScrollView</c> or a list.</param>
    public T Bind<T>(T scroller) where T : Scroller => _state.Bind(scroller);

    internal ExitAlwaysScrollState State => _state;

    private bool IsHorizontal => ExitDirection is MaterialFloatingToolbarExitDirection.Start or MaterialFloatingToolbarExitDirection.End;

    /// <summary>
    /// Where the toolbar is placed inside its own box, from the box's start and top: FloatingToolbar.kt's
    /// floatingScrollBehaviorModifier, whose layout places the toolbar by the offset. The start is the logical one, so
    /// the placement is mirrored with the layout, as Compose negates the offset in a right-to-left layout.
    /// </summary>
    internal Point Placement
    {
        get
        {
            float offset = _state.Offset;
            return ExitDirection switch
            {
                MaterialFloatingToolbarExitDirection.Start => new Point(offset, 0),
                MaterialFloatingToolbarExitDirection.End => new Point(-offset, 0),
                MaterialFloatingToolbarExitDirection.Top => new Point(0, offset),
                _ => new Point(0, -offset),
            };
        }
    }

    /// <summary>Makes <paramref name="owner"/> the box the toolbar rests in: it is laid out again as the offset moves, and a drag on it moves the toolbar.</summary>
    internal void Attach(Node owner, Action invalidate)
    {
        if (_owner is not null && !ReferenceEquals(_owner, owner))
            throw new InvalidOperationException("This scroll behaviour already belongs to a toolbar.");
        _owner = owner;
        _state.LimitSource = () => LimitOf(owner);
        Binding<float>.Start(invalidate, () => _state.Offset, static (action, _) => ((Action)action)());
        // Source: FloatingToolbar.kt, ExitAlwaysFloatingToolbarScrollBehavior.floatingScrollBehaviorModifier: a drag
        // along the exit direction's axis moves the toolbar, toward its edge for Start and Top and away from the
        // pointer's direction for End and Bottom, mirrored in a right-to-left layout, and it settles when the drag
        // stops.
        owner.Draggable(e =>
        {
            if (e.Phase == DragPhase.Moved)
            {
                float delta = IsHorizontal ? e.Delta.X : e.Delta.Y;
                if (IsHorizontal && owner.IsRightToLeft)
                    delta = -delta;
                bool toward = ExitDirection is MaterialFloatingToolbarExitDirection.Start or MaterialFloatingToolbarExitDirection.Top;
                _state.DragBy(toward ? delta : -delta, owner.WindowHost?.Clock);
            }
            else if (e.Phase is DragPhase.Ended or DragPhase.Cancelled)
            {
                _state.DragEnded(owner.WindowHost?.Clock);
            }
        }, ExitAlwaysScrollState.DragThreshold, systemMultiple: 1);
    }

    // Source: FloatingToolbar.kt, floatingScrollBehaviorModifier, onGloballyPositioned: the limit is the toolbar's
    // distance to its parent's edge in the exit direction, `width + x` or `parentWidth - x` (which of the two swaps in a
    // right-to-left layout), `height + y` or `parentHeight - y`.
    private float LimitOf(Node owner)
    {
        if (owner.Parent is not { } parent)
            return _state.Limit;
        Point at = owner.Bounds.Origin;
        Size size = owner.Bounds.Size, room = parent.Bounds.Size;
        bool rtl = owner.IsRightToLeft;
        float distance = ExitDirection switch
        {
            MaterialFloatingToolbarExitDirection.Start => rtl ? room.Width - at.X : size.Width + at.X,
            MaterialFloatingToolbarExitDirection.End => rtl ? size.Width + at.X : room.Width - at.X,
            MaterialFloatingToolbarExitDirection.Top => size.Height + at.Y,
            _ => room.Height - at.Y,
        };
        return -MathF.Max(0, distance);
    }

    /// <summary>Puts a toolbar without a FAB under the behaviour.</summary>
    internal Node Host(Node toolbar) => new ExitHost(toolbar, this);

    private sealed class ExitHost : Layout
    {
        private readonly MaterialFloatingToolbarScrollBehavior _behavior;

        internal ExitHost(Node toolbar, MaterialFloatingToolbarScrollBehavior behavior)
        {
            _behavior = behavior;
            AddChild(toolbar);
            behavior.Attach(this, InvalidateLayout);
            // Source: FloatingToolbar.kt, HorizontalFloatingToolbar: `shouldFocus = (scrollBehavior?.state?.offset ?: 0f)
            // == 0f`, "Make sure that an offscreen toolbar is not keyboard focusable".
            // Ours: Compose takes the toolbar out of focus as soon as it starts to move. A Fuju subtree leaves focus
            // only by being disabled, which draws it dimmed, so it is disabled once it has gone.
            toolbar.Enabled(() => behavior.State.CollapsedFraction < 1);
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            if (children.Count == 0)
                return default;
            Size size = children[0].Measure(constraints);
            Point at = _behavior.Placement;
            children[0].Place(at.X, at.Y);
            return size;
        }
    }
}
