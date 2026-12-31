using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// A wheel of options that snaps to the one under its centre, from ScrollField.kt: the field a Material time scroll picker is made
/// of.
/// </summary>
/// <remarks>
/// <para>
/// The options repeat, so a wheel turns past its last option into its first without a seam. The field is a
/// <c>surfaceContainerLowest</c> container with large corners; the option on the centre line is selected, drawn in
/// <c>onSurface</c> and growing from display medium to emphasized display large, while the others are drawn in <c>outline</c>,
/// as <c>ScrollFieldDefaults.Item</c> draws them, both changes on the fast spatial spring. A selected option taller than its slot
/// overlaps its neighbours rather than being cut.
/// </para>
/// <para>
/// Ours: ScrollField.kt is a pager of 100 000 pages, one option a page, with a snap spec per drag; this keeps an unrolled
/// fractional position over a repeating list and lands on it. The two turn alike under a drag, a fling, a key and the wheel;
/// they differ where the field is asked for an option: this one turns the shorter way round to it and jumps to one further
/// than half the list away, where the pager's animateScrollToOption goes by the option's index.
/// </para>
/// <para>
/// A drag or a trackpad moves the wheel with the fingers and, when they lift, lands it as the pager's fling does: on the nearest
/// option after a slow release, on the next one in the direction of a quick one, never further. A wheel that turns in notches
/// moves one option per notch.
/// </para>
/// </remarks>
public sealed class MaterialScrollFieldNode : Layout
{
    /// <summary>
    /// How tall one option's slot is, which is also the distance between the centres of two options: 52 dp, which leaves a 16 dp
    /// gap between the default items.
    /// </summary>
    public const float ItemHeight = 52; // Source: ScrollFieldDefaults.ItemHeight in ScrollField.kt.

    /// <summary>
    /// How tall the field is unless the caller sizes it: 120 dp, which shows the selected option with the ones above and below it
    /// partly visible.
    /// </summary>
    public const float FieldHeight = 120; // Source: ScrollFieldDefaults.ScrollFieldHeight in ScrollField.kt.

    // Source: ScrollFieldDefaults.Item: the text style is lerp(displayMedium, displayLargeEmphasized, selectionFraction).
    private static readonly TextStyle Unselected = new(FontFamily.System, 45, 52);
    private static readonly TextStyle Selected = new(FontFamily.System, 57, 64, 500);

    // Source: ScrollFieldDefaults.colors: outline for the options that are not selected, onSurface for the selected one, both
    // animated with MotionScheme.fastSpatialSpec; disabled, both are onSurface at DisabledAlpha.
    private static readonly Style UnselectedLabel = MaterialStyle.Freeze(new Style().Foreground(MaterialColors.Outline)
        .Transition(StyleProperties.Foreground, MaterialMotionTokens.SpatialFast)
        .Disabled(static s => s.Foreground(MaterialColors.OnSurface).Opacity(MaterialStateLayer.Disabled)));
    private static readonly Style SelectedLabel = MaterialStyle.Freeze(new Style().Foreground(MaterialColors.OnSurface)
        .Transition(StyleProperties.Foreground, MaterialMotionTokens.SpatialFast)
        .Disabled(static s => s.Foreground(MaterialColors.OnSurface).Opacity(MaterialStateLayer.Disabled)));

    // Source: ScrollFieldDefaults.colors and shape: a surfaceContainerLowest container with ShapeDefaults.Large corners. The
    // disabled container, surfaceContainerLowest at DisabledAlpha, is the focus ripple's disabled fill.
    private static readonly Style Container = MaterialStyle.Freeze(new Style().Background(MaterialColors.SurfaceContainerLowest)
        .CornerRadius(MaterialCorners.Large)
        .Disabled(static s => s.Background(Color.Transparent)));

    // Source: MouseWheelScrollingLogic.kt, ScrollProgressTimeout: 50 ms without a scroll event ends a scroll that has no phases.
    private static readonly TimeSpan ScrollProgressTimeout = TimeSpan.FromMilliseconds(50);

    // Ours: how soon after the fingers lift the system's momentum has to begin to be theirs. macOS starts it on the next event.
    private static readonly TimeSpan MomentumClaim = TimeSpan.FromMilliseconds(100);

    // Ours: the change over the last 100 ms, as Fuju's own touch fling estimates it.
    private const long VelocityHorizonTicks = 100 * TimeSpan.TicksPerMillisecond;
    private const int SampleCapacity = 8;

    private readonly Func<int, string> _label;
    private TextNode[] _labels;
    private int[] _labelOptions;
    private bool[] _labelSelected;
    private Animated<float>?[] _selection;
    private float[] _laidFractions;
    private readonly MaterialRipple _itemRipple;
    private readonly MaterialRipple _focusRipple;
    private float _pointerY = float.NaN;
    private readonly Signal<bool> _pressed = new(false);
    private Point _pressOrigin;
    private int? _pressedOption;
    private float _itemTop;
    private readonly Spring _flingSnap;
    private readonly Spring _pageSnap;
    private readonly long[] _sampleTicks = new long[SampleCapacity];
    private readonly float[] _samplePositions = new float[SampleCapacity];
    private readonly ScrollQuiet _quiet;
    private AnimationClock? _clock;

    private Animated<float>? _position;
    private Effect? _effect;
    private float _dragBase;
    private float _dragOrigin;
    private bool _pastSlop;
    private bool _dragging;
    private bool _scrolling;
    private bool _ownsGesture;
    private bool _ownsMomentum;
    private TimeSpan _momentumClaimUntil;
    private bool _flung;
    private int _sampleHead;
    private int _sampleCount;
    private float _shown;
    private float _releaseVelocity;
    private float _landsOn = float.NaN;
    private bool _landsForward;

    internal MaterialScrollFieldNode(MaterialScrollFieldState state, Func<int, string> label, float itemHeight, float height,
        string accessibleName)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(label);
        ArgumentException.ThrowIfNullOrWhiteSpace(accessibleName);
        State = state;
        _label = label;
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(itemHeight);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ItemSize = itemHeight;
        Height = height;
        // Source: PagerDefaults.flingBehavior, the VerticalPager default ScrollField.kt keeps: snapAnimationSpec
        // spring(stiffness = StiffnessMediumLow (400), visibilityThreshold = 1 px), DampingRatioNoBouncy (1).
        _flingSnap = new Spring(400, 1, 1 / itemHeight);
        // Source: PagerState.animateScrollToPage, which ScrollField.kt's keys and animateScrollToOption call: spring(), that is
        // StiffnessMedium (1500), DampingRatioNoBouncy (1) and a 0.01 px threshold.
        _pageSnap = new Spring(1500, 1, 0.01f / itemHeight);
        _quiet = new ScrollQuiet(this);
        _shown = MathF.Round(state.TargetPosition);
        // One label per option that can show at once, the selected one's taller text included, each kept by its option for as
        // long as the option shows, so that its selection animates with it as the wheel turns.
        _labels = [];
        _labelOptions = [];
        _labelSelected = [];
        _selection = [];
        _laidFractions = [];
        EnsureReach(ReachFor(height));

        // Source: ScrollFieldImpl. Each page is clickable, so the option under the pointer takes the hover and press state
        // layer and ripple, drawn over its text in the content colour; the pager itself is only focusable, and its
        // ripple(focusRingShape = ScrollFieldDefaults.shape) shows that focus as the theme does: the 0.10 focus layer, or
        // the inset ring in that shape where an application opted into it.
        _itemRipple = new MaterialRipple(MaterialColors.OnSurface, new CornerRadii(0)) { FollowsFocus = false };
        _focusRipple = new MaterialRipple(MaterialColors.OnSurface, MaterialCorners.Large)
        {
            FollowsHover = false,
            DisabledFill = MaterialColors.SurfaceContainerLowest,
            DisabledFillOpacity = MaterialStateLayer.Disabled,
        };
        AddChild(_itemRipple.Wrap(Spacer(), this));
        AddChild(_focusRipple.Wrap(Spacer(), this));
        this.OnPointerMoved(e =>
        {
            _pointerY = e.Position.Y;
            InvalidateLayout();
        });

        this.Style(Container);

        this.AccessibleName(accessibleName).Role(SemanticRole.SpinButton).Focusable();
        // Source: ScrollField.kt, ScrollFieldImpl uses a VerticalPager. A sideways stroke can
        // scroll the parent. A press still catches a moving wheel before the axis is decided.
        this.OnPointerPressed(e => _pressOrigin = e.Position);
        AddInteractionFollower(new PressObserver(this));
        this.Draggable(OnDrag, axis: Orientation.Vertical);
        // The wheel of a mouse turns this field where the pointer is over it, before the page it sits in scrolls: a reader
        // turning the wheel over a time picker means the time, not the page.
        this.OnScroll(OnWheel);
        this.OnControlKeyDown(OnKeyDown);
        ClipsContent = true;
    }

    /// <summary>The field's position.</summary>
    public MaterialScrollFieldState State { get; }

    // Ours: a twelve-hour clock starts at one. Other wheels report zero-based option indices.
    internal int FirstOptionValue { get; set; }

    /// <inheritdoc/>
    protected override void DescribeSemantics(SemanticsBuilder semantics)
    {
        // Source: ScrollField.kt, ScrollFieldImpl.clearAndSetSemantics describes only the target
        // option. Ours: expose one cycle of meaningful values instead of the pager's page numbers.
        int index = State.TargetIndex;
        semantics.Orientation(Orientation.Vertical).Value(_label(index))
            .Range(FirstOptionValue + index, FirstOptionValue, FirstOptionValue + State.ItemCount - 1, 1);
        if (IsEffectivelyEnabled && State.ItemCount > 1)
            semantics.Actions(SemanticActions.SetValue | SemanticActions.Increment | SemanticActions.Decrement);
        else
            semantics.ReadOnly();
    }

    /// <inheritdoc/>
    protected override bool PerformSemanticAction(in SemanticActionRequest request)
    {
        if (!IsEffectivelyEnabled || State.ItemCount == 1)
            return false;
        int index = State.TargetIndex;
        switch (request.Action)
        {
            case SemanticAction.Increment:
                State.Select(index + 1);
                return true;
            case SemanticAction.Decrement:
                State.Select(index - 1);
                return true;
            case SemanticAction.SetValue when double.IsFinite(request.Number):
                // Source: ScrollFieldImpl.setProgress rounds to a page and skips an unchanged target.
                double option = Math.Clamp(request.Number - FirstOptionValue, 0, State.ItemCount - 1);
                int target = (int)Math.Round(option, MidpointRounding.AwayFromZero);
                if (index == target)
                    return false;
                State.Select(target);
                return true;
            default:
                return false;
        }
    }

    /// <summary>How tall one option is.</summary>
    public float ItemSize { get; }

    /// <summary>How tall the field is.</summary>
    public float Height { get; }

    /// <summary>
    /// How many options either side of the centre a field this tall can show, the selected one's taller text spilling into
    /// them.
    /// </summary>
    private int ReachFor(float height) => (int)MathF.Ceiling(((height / 2) + (Selected.LineHeight / 2)) / ItemSize);

    /// <summary>How many options either side of the centre the labels there are can show.</summary>
    private int LabelReach => (_labels.Length - 1) / 2;

    /// <summary>
    /// Adds labels until there are enough for a field that shows options this far either side of the centre: a field sized
    /// taller than it was made shows more of them, rather than empty bands above and below the ones it has labels for.
    /// </summary>
    private void EnsureReach(int reach)
    {
        int count = (2 * reach) + 1;
        int had = _labels.Length;
        if (count <= had)
            return;
        Array.Resize(ref _labels, count);
        Array.Resize(ref _labelOptions, count);
        Array.Resize(ref _labelSelected, count);
        Array.Resize(ref _selection, count);
        Array.Resize(ref _laidFractions, count);
        for (int i = 0; i < count; i++)
        {
            // Every option takes a new slot now that there are more of them.
            _labelOptions[i] = int.MinValue;
            if (i < had)
                continue;
            _labels[i] = Text(string.Empty).TextStyle(MaterialTypography.DisplayMedium).MaxLines(1)
                .Style(UnselectedLabel).AccessibilityHidden();
            InsertChild(i, _labels[i]);
            if (_clock is not null)
                _selection[i] = Animated.Create(0f, _clock);
        }
    }

    /// <summary>Adds the labels a field laid out taller than it was made needs, once the layout that found it out is over.</summary>
    private sealed class GrowLabels(MaterialScrollFieldNode owner, int reach) : IAnimator
    {
        bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
        {
            if (owner.IsMounted && reach > owner.LabelReach)
            {
                owner.EnsureReach(reach);
                owner.InvalidateLayout();
            }

            return false;
        }
    }
    /// <summary>Lays the wheel out again, so the numbers it shows are the ones it holds.</summary>
    internal void Relayout() => InvalidateLayout();

    internal void ChangeOptions(int count, int index)
    {
        State.ResetOptions(count, index);
        _position?.SnapTo(index);
        _shown = index;
        if (Held)
            _dragBase = index;
        RefreshLabels();
    }

    internal void RefreshLabels()
    {
        Array.Fill(_labelOptions, int.MinValue);
        InvalidateLayout();
        InvalidateSemantics();
    }

    /// <inheritdoc/>
    protected override void OnMount()
    {
        // One subscription, made while the wheel is in the tree: a form switch takes the wheel out and puts the same instance
        // back, so a subscription made once in the constructor would be gone after the first round trip.
        State.TargetChanged += OnTargetChanged;
        _clock = WindowHost?.Clock;
        // A field given a height of its own shows as many options as that height holds from its first frame.
        if (float.IsFinite(FixedHeight))
            EnsureReach(ReachFor(FixedHeight));
        _position = Animated.Create(MathF.Round(State.TargetPosition), _clock);
        _shown = MathF.Round(State.TargetPosition);
        for (int i = 0; i < _labels.Length; i++)
        {
            _selection[i] = Animated.Create(_labelSelected[i] ? 1f : 0f, _clock);
            _labelOptions[i] = int.MinValue;
        }

        // A wheel put back into the tree keeps the labels of the layout it left; laying it out here is what puts the
        // option it was asked for on the centre line.
        InvalidateLayout();
        _effect = Effect.Start(OnFrame);
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        State.TargetChanged -= OnTargetChanged;
        // A wheel taken out of the tree is at rest, and it is at the option it was asked for: a state left saying it is still
        // scrolling keeps the picker from moving it to the time it holds when the wheel comes back.
        State.Arrive(State.TargetPosition, false);
        _effect?.Dispose();
        _effect = null;
        _position?.Stop();
        _position = null;
        for (int i = 0; i < _selection.Length; i++)
        {
            _selection[i]?.Stop();
            _selection[i] = null;
        }

        _clock?.Remove(_quiet);
        _clock = null;
        _dragging = _scrolling = _ownsGesture = _ownsMomentum = _pastSlop = false;
        _pressed.Value = false;
        _pressedOption = null;
        _momentumClaimUntil = TimeSpan.Zero;
    }

    /// <summary>Whether a finger or a scroll gesture holds the wheel, which then goes where it is moved and nowhere else.</summary>
    private bool Held => _pressedOption is not null || _dragging || _scrolling;

    /// <summary>Follows the animated position into the drawn one, and keeps the wheel from resting between two options.</summary>
    private void OnFrame()
    {
        if (_position is null || !IsMounted)
            return;
        // Ours: Fuju releases the pressed state before delivering the tap or final drag.
        // A press still pending after input dispatch was cancelled or taken by the parent.
        if (!_pressed.Value && !_dragging && _pressedOption is not null)
        {
            EndPress(cancel: true);
            if (MathF.Abs(_position.Value - State.TargetPosition) > .001f)
            {
                Release(0);
                if (_position is null)
                    return;
            }
        }

        // A selection on its way in or out changes its label's size, which the layout sets.
        bool selecting = false;
        for (int i = 0; i < _selection.Length; i++)
        {
            if (_selection[i] is { } selection && selection.Value != _laidFractions[i])
                selecting = true;
        }

        if (selecting)
            InvalidateLayout();
        float value = Landing(_position.Value);
        // A wheel whose value is not a number has nothing to show and nothing to settle: it neither lays out nor spins.
        if (!float.IsFinite(value))
            return;
        bool moved = MathF.Abs(value - _shown) > 0.0001f;
        _shown = value;
        State.Arrive(value, _position.IsRunning || Held);
        if (moved)
        {
            // The labels are children placed by the layout, so moving the wheel lays it out again rather than only repainting:
            // a repaint alone leaves the numbers where they were and the wheel looking stuck.
            InvalidateLayout();
            return;
        }

        // At rest between two options — after an interrupted drag or animation — the wheel puts itself on the nearest one.
        float nearest = MathF.Round(value);
        if (!Held && !_position.IsRunning && MathF.Abs(nearest - value) > 0.001f)
        {
            _position.SnapTo(nearest);
            InvalidateLayout();
        }
    }

    /// <summary>Animates to the option the state was asked for, whether that came from a drag, the wheel, a key or the caller.</summary>
    private void OnTargetChanged(float target)
    {
        if (!Held)
            SettleTo(target);
        InvalidateSemantics();
    }

    private void SettleTo(float target)
    {
        if (_position is null || !float.IsFinite(target))
            return;
        float distance = MathF.Abs(target - _position.Value);
        // Further than half the list, the same option lies nearer the other way round: rolling through the whole list to reach it
        // reads as a fault rather than as a wheel turning, so the wheel lands on the option instead.
        if (distance > State.ItemCount / 2f)
        {
            _position.SnapTo(target);
            _shown = _position.Value;
            InvalidateLayout();
            return;
        }

        // The clock ends a spring itself when motion is reduced, so the settle always asks for its own motion.
        // Source: SnapFlingBehavior.kt, performFling and animateWithTarget: a release's landing starts at its velocity
        // and coerceToTarget stops it on the option.
        _landsOn = _flung ? target : float.NaN;
        _landsForward = target >= _position.Value;
        if (_flung)
            _ = _position.AnimateTo(target, _flingSnap, new System.Numerics.Vector4(_releaseVelocity, 0, 0, 0));
        else
            _ = _position.AnimateTo(target, _pageSnap);
    }

    /// <summary>Where the wheel is shown: a release's landing is held at its option rather than carried past it.</summary>
    private float Landing(float value)
    {
        if (float.IsNaN(_landsOn) || _position is not { IsRunning: true })
            return value;
        return _landsForward ? MathF.Min(value, _landsOn) : MathF.Max(value, _landsOn);
    }

    /// <summary>Lands the wheel as the pager's fling does when a gesture lets go of it.</summary>
    /// <param name="velocity">How fast the wheel was turning, in options per second; positive towards later options.</param>
    private void Release(float velocity)
    {
        if (_position is null)
            return;
        float position = _position.Value;
        // Source: calculateFinalSnappingBound in PagerSnapLayoutInfoProvider.kt. A slow release lands on the closest page; a
        // quick one on the next page in its direction, and PagerSnapDistance.atMost(1) keeps it from going further.
        float target = MathF.Abs(velocity) * ItemSize < MaterialFling.PagerVelocity ? MathF.Round(position)
            : velocity > 0 ? MathF.Ceiling(position) : MathF.Floor(position);
        _releaseVelocity = velocity;
        Select(target, fling: true);
        _releaseVelocity = 0;
    }

    /// <summary>Selects the option at a position on the unrolled wheel, settling with the fling's spring or the page's.</summary>
    private void Select(float position, bool fling)
    {
        _flung = fling;
        State.Select(State.Nearest(position));
        _flung = false;
    }

    /// <summary>Where the next step starts: the option the wheel is going to, as the pager's targetPage is, or where it rests.</summary>
    private float StepBase => _position is { IsRunning: true } ? State.TargetPosition : _position?.Value ?? State.TargetPosition;

    private void ClearSamples()
    {
        _sampleHead = 0;
        _sampleCount = 0;
        Sample();
    }

    // Ours: sample the system's scroll events on the live platform clock. A still window
    // can have an old frame time, and several deltas can arrive between two frames.
    private TimeSpan InputTime => WindowHost?.Window.FrameClockNow ?? _clock?.Now ?? default;

    private void Sample()
    {
        if (_position is null || _clock is null)
            return;
        _sampleTicks[_sampleHead] = InputTime.Ticks;
        _samplePositions[_sampleHead] = _position.Value;
        _sampleHead = (_sampleHead + 1) % SampleCapacity;
        _sampleCount = Math.Min(_sampleCount + 1, SampleCapacity);
    }

    /// <summary>How fast the wheel has been turning, in options per second, from where it was over the last 100 ms.</summary>
    /// <param name="atEvent">Whether now is a sample: a finger that stopped before it lifted has slowed the wheel to a rest.</param>
    private float Velocity(bool atEvent)
    {
        if (_clock is null || _sampleCount == 0)
            return 0;
        if (atEvent)
            Sample();
        int newest = (_sampleHead + SampleCapacity - 1) % SampleCapacity;
        long now = _sampleTicks[newest];
        for (int i = _sampleCount - 1; i > 0; i--)
        {
            int index = (_sampleHead + SampleCapacity - 1 - i) % SampleCapacity;
            long elapsed = now - _sampleTicks[index];
            if (elapsed > VelocityHorizonTicks)
                continue;
            return elapsed <= 0 ? 0 : (_samplePositions[newest] - _samplePositions[index]) * TimeSpan.TicksPerSecond / elapsed;
        }

        return 0;
    }

    private sealed class PressObserver(MaterialScrollFieldNode owner) : Node
    {
        protected override void OnStateSourceChanged()
        {
            bool pressed = owner.IsEffectivelyEnabled && owner.GetInteraction().IsPressed;
            if (owner._pressed.Value == pressed)
                return;
            owner._pressed.Value = pressed;
            if (pressed && !owner._dragging)
                owner.BeginPress(owner._pressOrigin);
        }
    }

    private void BeginPress(Point point)
    {
        if (_position is null)
            return;
        // Source: ScrollField.kt's VerticalPager interrupts an ongoing scroll at contact.
        _position.Stop();
        _clock?.Remove(_quiet);
        _scrolling = _ownsGesture = false;
        float centre = Bounds.Height / 2;
        _pressedOption = (int)MathF.Round(_shown + ((point.Y - centre) / ItemSize));
        float slotTop = centre + ((_pressedOption.Value - _shown) * ItemSize) - (ItemSize / 2);
        _itemRipple.Press(new Point(point.X, point.Y - slotTop));
        InvalidateLayout();
    }

    private void OnDrag(DragEventArgs e)
    {
        if (_position is null)
            return;
        if (e.Phase == DragPhase.Started)
        {
            if (!IsEffectivelyEnabled)
                return;
            if (_pressedOption is null)
                BeginPress(e.StartPosition);
            _dragging = true;
            _pastSlop = false;
            _dragBase = _position.Value;
        }

        if (!_dragging)
            return;

        // Source: AbstractScrollableNode.kt, CanDragCalculation: a mouse does not drag a scrollable, so its press stays a
        // click however far it moves over the option, and is none once it has left it (Clickable.kt).
        if (e.PointerType == PointerType.Mouse && e.Phase is (DragPhase.Started or DragPhase.Moved))
        {
            if (!IsOverPressedOption(e.Position))
                EndPress(cancel: true);
            return;
        }

        // Ours: the first touch or pen event already carries the motion that won the axis.
        if (e.Phase is DragPhase.Started or DragPhase.Moved)
        {
            // Source: DragGestureDetector.kt, TouchSlopDetector measures along the pager's axis alone
            // (finalChange.mainAxis().absoluteValue), so a press that drifts sideways is still a click.
            if (!_pastSlop)
            {
                if (!MaterialPointerSlop.Passed(e.Total.Y, e.PointerType, out _dragOrigin))
                    return;
                _pastSlop = true;
                // A press that turns into a drag is no longer a click on the option: its ripple is cancelled.
                EndPress(cancel: true);
            }

            // One option per item height, so the wheel follows the pointer exactly.
            _position.SnapTo(_dragBase - ((e.Total.Y - _dragOrigin) / ItemSize));
            return;
        }

        _dragging = false;
        if (_pastSlop)
        {
            _pastSlop = false;
            // Ours: use the window's timestamped pointer velocity, as the date pager does. A cancelled
            // gesture has no release velocity. The sample buffer is for trackpad deltas only.
            Release(e.Phase == DragPhase.Ended ? -e.Velocity.Y / ItemSize : 0);
            return;
        }

        bool pressed = _pressedOption is not null;
        EndPress(cancel: e.Phase != DragPhase.Ended);

        // A press that did not move is a click, and it selects the option it lands on if it is released over the field, as a
        // clickable item's is. Ours: the option clicked is the one under the pointer, where ScrollFieldImpl's
        // animateScrollToOption counts from the selected option within the list and so may turn the wheel the long way round
        // to an option shown next to it.
        if (!pressed || e.Phase != DragPhase.Ended || e.Position.Y < 0 || e.Position.Y > Bounds.Height || e.Position.X < 0 ||
            e.Position.X > Bounds.Width)
        {
            // A press may have stopped an animation between two options. A cancelled tap cannot select its item.
            if (State.IsScrollInProgress)
                Release(0);
            return;
        }
        float offset = (e.StartPosition.Y - (Bounds.Height / 2)) / ItemSize;
        Select(MathF.Round(_shown + offset), fling: false);
    }

    private bool IsOverPressedOption(Point point) =>
        point.X >= 0 && point.X <= Bounds.Width && point.Y >= 0 && point.Y <= Bounds.Height &&
        (int)MathF.Round(_shown + ((point.Y - (Bounds.Height / 2)) / ItemSize)) == _pressedOption;

    /// <summary>Lets the pressed option go, fading its ripple out.</summary>
    private void EndPress(bool cancel)
    {
        if (_pressedOption is null)
            return;
        _pressedOption = null;
        if (cancel)
            _itemRipple.Cancel();
        else
            _itemRipple.Release();
        InvalidateLayout();
    }

    private void OnWheel(ScrollEventArgs e)
    {
        if (_position is null || !IsEffectivelyEnabled)
            return;
        // Source: Scrollable.kt, ScrollingLogic.toSingleAxisDeltaFromAngle and VerticalAxisThresholdAngle: a vertical scrollable takes a delta only when it is at least
        // as much down as across; a sideways one is for whoever scrolls sideways.
        float deltaY = MathF.Abs(e.DeltaY) >= MathF.Abs(e.DeltaX) ? e.DeltaY : 0;

        if (e.IsMomentum)
        {
            OnMomentum(e);
            return;
        }

        // A gesture ends whatever else is going on, so that a wheel held by it is always let go.
        if (e.Phase is ScrollPhase.Ended or ScrollPhase.Cancelled)
        {
            if (!_ownsGesture)
                return;
            _ownsGesture = false;
            if (!_scrolling)
                return;
            e.Handled = true;
            LetGo(atEvent: true);
            // The system's momentum follows straight after the fingers lift, and it is this gesture's.
            if (_clock is not null)
                _momentumClaimUntil = InputTime + MomentumClaim;
            return;
        }

        // A wheel turned with Control or Meta asks for a zoom, which is for whoever is above this field.
        bool zoom = (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0 && (e.Modifiers & KeyModifiers.Alt) == 0;
        if (zoom || _dragging || _pressedOption is not null)
            return;

        switch (e.Phase)
        {
            case ScrollPhase.MayBegin:
            case ScrollPhase.Began:
                // A gesture is the field's only when it begins here: one that began over the page and slid under the pointer is
                // the page's to finish. A new gesture also ends any claim on the last one's momentum.
                _ownsGesture = true;
                _momentumClaimUntil = TimeSpan.Zero;
                _ownsMomentum = false;
                // The fingers hold the wheel from the moment they touch, as a pointer down stops a pager, and the gesture's
                // speed is measured from there rather than from its first movement.
                Hold();
                if (deltaY != 0)
                {
                    Move(deltaY);
                    e.Handled = true;
                }

                return;
            case ScrollPhase.Changed:
                if (!_ownsGesture || deltaY == 0)
                    return;
                if (!_scrolling)
                    Hold();
                Move(deltaY);
                e.Handled = true;
                return;
        }

        if (deltaY == 0)
            return;
        e.Handled = true;
        if (!e.IsPrecise)
        {
            // Ours: a notch moves one option. The pager scrolls a notch's pixels and flings, which lands on a platform's line
            // height rather than on an option: a short notch springs back to where it was, a long one skips options.
            Select(StepBase + MathF.Sign(deltaY), fling: true);
            return;
        }

        // A precise scroll without phases, as a free-spinning wheel or some touchpads send: it moves the wheel as it comes and lands
        // it once the events stop.
        if (!_scrolling)
            Hold();
        Move(deltaY);
        if (_clock is not null)
        {
            _quiet.Due = null;
            _clock.Add(_quiet);
        }
    }

    /// <summary>
    /// Takes the system's momentum after a gesture this field landed: the pager's own fling stands in for it, so it moves nothing,
    /// and the page behind must not scroll on with it. Momentum after anyone else's gesture is theirs.
    /// </summary>
    private void OnMomentum(ScrollEventArgs e)
    {
        if (e.Phase is ScrollPhase.Began or ScrollPhase.MayBegin)
        {
            _ownsMomentum = _momentumClaimUntil != TimeSpan.Zero && InputTime <= _momentumClaimUntil;
            _momentumClaimUntil = TimeSpan.Zero;
        }

        if (!_ownsMomentum)
            return;
        e.Handled = true;
        if (e.Phase is ScrollPhase.Ended or ScrollPhase.Cancelled)
            _ownsMomentum = false;
    }

    private void Hold()
    {
        _clock?.Remove(_quiet);
        _position?.Stop();
        _scrolling = true;
        ClearSamples();
    }

    private void Move(float deltaY)
    {
        if (_position is null || deltaY == 0)
            return;
        // A scroll down moves the content up, as dragging it up does: on to later options, one per item height.
        _position.SnapTo(_position.Value + (deltaY / ItemSize));
        Sample();
    }

    /// <summary>Lands a wheel a scroll held.</summary>
    /// <param name="atEvent">
    /// Whether an event let go of it, so that now is a sample; a scroll that stopped coming was last sampled at its last event.
    /// </param>
    private void LetGo(bool atEvent)
    {
        _clock?.Remove(_quiet);
        _scrolling = false;
        Release(Velocity(atEvent));
    }

    /// <summary>Lands a phase-less precise scroll once its events have stopped coming.</summary>
    private sealed class ScrollQuiet(MaterialScrollFieldNode owner) : IAnimator
    {
        internal TimeSpan? Due;

        bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
        {
            if (!owner._scrolling)
                return false;
            Due ??= now + ScrollProgressTimeout;
            if (now < Due.Value)
                return true;
            owner.LetGo(atEvent: false);
            return false;
        }
    }

    private void OnKeyDown(KeyEventArgs e)
    {
        if (e.Kind != KeyEventKind.Down || e.Handled || _position is null || !IsEffectivelyEnabled)
            return;
        switch (e.Key.Named)
        {
            // Ours beyond the arrows down and up, which are ScrollFieldImpl's keys: right and left as a spin button's, and the first
            // and last options on Home and End.
            case NamedKey.ArrowDown:
            case NamedKey.ArrowRight:
                Select(StepBase + 1, fling: false);
                break;
            case NamedKey.ArrowUp:
            case NamedKey.ArrowLeft:
                Select(StepBase - 1, fling: false);
                break;
            case NamedKey.Home:
                State.Select(0);
                break;
            case NamedKey.End:
                State.Select(State.ItemCount - 1);
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float width = constraints.HasBoundedWidth ? constraints.MaxWidth : ItemSize * 2;
        Size size = constraints.Constrain(new Size(width, Height));
        float centre = size.Height / 2;
        // Laying out is what makes the wheel show what it holds: a wheel asked for another option while it was away from the tree
        // cannot have animated to it, so it takes the option here, and one that is still moving lays out where it has reached.
        if (_position is { } animation && float.IsFinite(State.TargetPosition))
        {
            // A wheel that is away from the screen cannot animate — a form switch keeps it mounted but hidden, and its frames stop
            // with it — so it takes the option it was asked for here instead of waiting for a frame that will not come.
            // A finger on the wheel is the authority while it is there, so nothing is taken from it.
            if (!Held && (!IsEffectivelyVisible || !animation.IsRunning) &&
                MathF.Abs(animation.Value - State.TargetPosition) > 0.001f)
            {
                animation.Stop();
                animation.SnapTo(State.TargetPosition);
            }

            if (float.IsFinite(animation.Value))
                _shown = Landing(animation.Value);
        }

        // Source: ScrollFieldImpl: the selected page is the pager's currentPage, the one nearest the centre line.
        int selected = (int)MathF.Round(_shown);
        int reach = ReachFor(size.Height);
        if (reach > LabelReach)
        {
            // A layout cannot add children; the labels this height needs come before the next frame.
            _clock?.Add(new GrowLabels(this, reach));
            reach = LabelReach;
        }
        for (int option = selected - reach; option <= selected + reach; option++)
        {
            int slot = ((option % _labels.Length) + _labels.Length) % _labels.Length;
            LayoutChild child = children[slot];
            TextNode text = _labels[slot];
            bool isSelected = option == selected;
            Animated<float>? selection = _selection[slot];
            if (_labelOptions[slot] != option)
            {
                // A label taken by an option coming into view starts as that option is, rather than animating from the last one.
                _labelOptions[slot] = option;
                string label = _label(((option % State.ItemCount) + State.ItemCount) % State.ItemCount);
                if (!string.Equals(text.Content, label, StringComparison.Ordinal))
                    text.Content = label;
                selection?.SnapTo(isSelected ? 1 : 0);
                _labelSelected[slot] = isSelected;
                text.Style(isSelected ? SelectedLabel : UnselectedLabel);
            }
            else if (_labelSelected[slot] != isSelected)
            {
                _labelSelected[slot] = isSelected;
                text.Style(isSelected ? SelectedLabel : UnselectedLabel);
                _ = selection?.AnimateTo(isSelected ? 1 : 0, MaterialMotionTokens.SpatialFast.At(this));
            }

            // Source: ScrollFieldDefaults.Item: the fraction is coerced to 0..1 before the styles are lerped, so the spring's
            // overshoot shows only in the colour.
            float raw = selection?.Value ?? (isSelected ? 1 : 0);
            _laidFractions[slot] = raw;
            float fraction = Math.Clamp(raw, 0, 1);
            text.FontSize(Lerp(Unselected.Size, Selected.Size, fraction))
                .LineHeight(Lerp(Unselected.LineHeight, Selected.LineHeight, fraction))
                .FontWeight((int)MathF.Round(Lerp(Unselected.Weight, Selected.Weight, fraction)));

            // Source: ScrollFieldImpl, wrapContentHeight(unbounded = true): a selected option taller than its slot stays centred
            // in it and overlaps its neighbours.
            Size measured = child.Measure(Constraints.Loose(new Size(size.Width, float.PositiveInfinity)));
            float y = centre + ((option - _shown) * ItemSize) - (measured.Height / 2);
            child.Place((size.Width - measured.Width) / 2, y);
        }

        // Labels a wider reach left behind show nothing.
        for (int slot = 0; slot < _labels.Length; slot++)
        {
            int option = _labelOptions[slot];
            if (option >= selected - reach && option <= selected + reach)
                continue;
            _labelOptions[slot] = int.MinValue;
            children[slot].Measure(Constraints.Tight(default));
            children[slot].Place(0, 0);
        }

        // The page under the pointer, or the one pressed, carries the item's state layer; it moves with the wheel.
        float? pointed = _pressedOption is { } pressed ? pressed
            : float.IsFinite(_pointerY) ? MathF.Round(_shown + ((_pointerY - centre) / ItemSize)) : null;
        if (pointed is { } item)
            _itemTop = centre + ((item - _shown) * ItemSize) - (ItemSize / 2);
        LayoutChild itemSurface = children[_labels.Length];
        itemSurface.Measure(Constraints.Tight(new Size(size.Width, ItemSize)));
        itemSurface.Place(0, _itemTop);
        LayoutChild focusSurface = children[_labels.Length + 1];
        focusSurface.Measure(Constraints.Tight(size));
        focusSurface.Place(0, 0);
        return size;
    }

    private static float Lerp(float from, float to, float fraction) => from + ((to - from) * fraction);

    /// <summary>A field of options, snapping to the one under its centre.</summary>
    /// <param name="state">The field's position, which the caller keeps to read the selected option.</param>
    /// <param name="label">The text of an option.</param>
    /// <param name="accessibleName">The field's accessible name.</param>
    /// <param name="itemHeight">How tall one option is; <see cref="ItemHeight"/> when omitted.</param>
    /// <param name="height">How tall the field is; <see cref="FieldHeight"/> when omitted.</param>
    internal static MaterialScrollFieldNode Create(MaterialScrollFieldState state, Func<int, string> label,
        string accessibleName, float itemHeight = ItemHeight, float height = FieldHeight) =>
        new(state, label, itemHeight, height, accessibleName);
}
