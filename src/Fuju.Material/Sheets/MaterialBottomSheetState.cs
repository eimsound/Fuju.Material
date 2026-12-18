using Fuju.Animation;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>
/// A sheet's state, from SheetDefaults.kt's <c>SheetState</c>: the value it has settled on, the value it is heading for,
/// and the moves between them.
/// </summary>
/// <remarks>
/// <para>
/// A sheet rests on anchors, one per enabled <see cref="MaterialSheetValue"/>, which its layout places each time it is
/// measured. Between them it is either dragged or animating: a move to a value runs on the spring the reference gives
/// that move, and a released drag settles on the anchor <c>AnchoredDraggable.kt</c>'s <c>computeTarget</c> picks.
/// </para>
/// <para>
/// Ours: the reference's moves are suspending, where these start the sheet's own animation and return.
/// </para>
/// </remarks>
public sealed class MaterialBottomSheetState
{
    // Source: SheetDefaults.kt, BottomSheetDefaults.PositionalThreshold: 56.dp.
    internal const float PositionalThreshold = 56;

    private readonly bool _skipPartiallyExpanded;
    private readonly bool _skipHiddenState;
    private readonly Func<bool>? _confirmHide;
    private Animated<float>? _travel;
    private bool _flung;
    private AnimationClock? _clock;
    private Node? _node;
    private Action? _invalidate;
    private float _from;
    private bool _dragging;
    private float _dragAt;
    private int _dragDirection;
    private TimeSpan _dragStart;
    private float _partialAt = float.NaN;
    private float _expandedAt = float.NaN;
    private bool _anchored;
    private MaterialSheetValue _current;
    private MaterialSheetValue _target;
    private int _generation;

    /// <summary>Creates the state of a standard bottom sheet.</summary>
    /// <param name="initialValue">
    /// The value the sheet starts on. Source: BottomSheetScaffold.kt, rememberBottomSheetScaffoldState:
    /// <c>initialValue = PartiallyExpanded</c>.
    /// </param>
    /// <param name="skipPartiallyExpanded">
    /// Whether <see cref="MaterialSheetValue.PartiallyExpanded"/> is left out of the sheet's values, so it is either
    /// fully open or hidden.
    /// </param>
    /// <param name="skipHiddenState">
    /// Whether <see cref="MaterialSheetValue.Hidden"/> is left out of the sheet's values. Source: BottomSheetScaffold.kt,
    /// rememberBottomSheetScaffoldState: <c>enabledValues = setOf(PartiallyExpanded, Expanded)</c>, so a standard sheet
    /// cannot be hidden unless the caller asks for it.
    /// </param>
    /// <param name="confirmHide">
    /// Asked before the sheet hides, by <see cref="Hide"/> and by a drag released towards hiding; returning
    /// <see langword="false"/> keeps it where it is, and a drag settles back. Source: SheetDefaults.kt, SheetState's
    /// <c>confirmValueChange</c>, asked for <c>Hidden</c>. Ours: only hiding can be refused, as a condition; a callback
    /// over the value would keep Enum's formatting in every Native AOT binary.
    /// </param>
    /// <exception cref="ArgumentException">The initial value is one the sheet skips.</exception>
    public MaterialBottomSheetState(
        MaterialSheetValue initialValue = MaterialSheetValue.PartiallyExpanded,
        bool skipPartiallyExpanded = false,
        bool skipHiddenState = true,
        Func<bool>? confirmHide = null)
    {
        // Source: SheetDefaults.kt, SheetState.init: "The initial value must be one of the enabled values."
        if ((initialValue == MaterialSheetValue.PartiallyExpanded && skipPartiallyExpanded)
            || (initialValue == MaterialSheetValue.Hidden && skipHiddenState))
        {
            throw new ArgumentException("The initial value must be one of the sheet's values.", nameof(initialValue));
        }

        if (initialValue is not (MaterialSheetValue.Hidden or MaterialSheetValue.PartiallyExpanded or MaterialSheetValue.Expanded))
            throw new ArgumentOutOfRangeException(nameof(initialValue), "Unknown sheet value.");

        _skipPartiallyExpanded = skipPartiallyExpanded;
        _skipHiddenState = skipHiddenState;
        _confirmHide = confirmHide;
        _current = _target = initialValue;
    }

    /// <summary>Whether the caller accepts a move to <paramref name="value"/>.</summary>
    internal bool Confirms(MaterialSheetValue value) => value != MaterialSheetValue.Hidden || (_confirmHide?.Invoke() ?? true);

    /// <summary>Whether <see cref="MaterialSheetValue.PartiallyExpanded"/> is left out of this sheet's values.</summary>
    public bool SkipPartiallyExpanded => _skipPartiallyExpanded;

    /// <summary>Whether <see cref="MaterialSheetValue.Hidden"/> is left out of this sheet's values.</summary>
    public bool SkipHiddenState => _skipHiddenState;

    /// <summary>The value the sheet has settled on; it does not change while the sheet is dragged or animating.</summary>
    public MaterialSheetValue CurrentValue => _current;

    /// <summary>
    /// The value the sheet is heading for: the one a move asked for, or, while it is dragged, the one nearest to where
    /// it is.
    /// </summary>
    public MaterialSheetValue TargetValue => _dragging ? Nearest(_dragAt) : _target;

    /// <summary>Whether any of the sheet shows, which is so from the moment it starts to open until it has hidden.</summary>
    public bool IsVisible => _current != MaterialSheetValue.Hidden || _target != MaterialSheetValue.Hidden || _dragging;

    /// <summary>Whether the sheet has an expanded anchor, which it has once it has been measured with any height.</summary>
    public bool HasExpandedState => _anchored && !float.IsNaN(_expandedAt);

    /// <summary>Whether the sheet has a partially expanded anchor.</summary>
    public bool HasPartiallyExpandedState => _anchored ? !float.IsNaN(_partialAt) : !_skipPartiallyExpanded;

    /// <summary>Whether the sheet is moving to <see cref="TargetValue"/> on its own.</summary>
    public bool IsAnimationRunning => !_dragging && _target != _current;

    /// <summary>Opens the sheet fully.</summary>
    // Source: SheetDefaults.kt, SheetState.expand: animateTo(Expanded, showMotionSpec); BottomSheet.kt: showMotion is
    // defaultSpatialSpec.
    public void Expand() => AnimateTo(MaterialSheetValue.Expanded, MaterialMotionTokens.SpatialDefault);

    /// <summary>Moves the sheet to its partially expanded anchor.</summary>
    /// <exception cref="InvalidOperationException">The sheet skips <see cref="MaterialSheetValue.PartiallyExpanded"/>.</exception>
    // Source: SheetDefaults.kt, SheetState.partialExpand: animateTo(PartiallyExpanded, hideMotionSpec); BottomSheet.kt:
    // hideMotion is fastEffectsSpec.
    public void PartialExpand()
    {
        if (_skipPartiallyExpanded)
            throw new InvalidOperationException("The sheet skips its partially expanded value.");
        AnimateTo(MaterialSheetValue.PartiallyExpanded, MaterialMotionTokens.EffectsFast);
    }

    /// <summary>Shows the sheet: at its partially expanded anchor when it has one, fully open otherwise.</summary>
    // Source: SheetDefaults.kt, SheetState.show.
    public void Show() => AnimateTo(
        HasPartiallyExpandedState ? MaterialSheetValue.PartiallyExpanded : MaterialSheetValue.Expanded,
        MaterialMotionTokens.SpatialDefault);

    /// <summary>Hides the sheet.</summary>
    /// <exception cref="InvalidOperationException">The sheet skips <see cref="MaterialSheetValue.Hidden"/>.</exception>
    // Source: SheetDefaults.kt, SheetState.hide: animateTo(Hidden, hideMotionSpec).
    public void Hide()
    {
        if (_skipHiddenState)
            throw new InvalidOperationException("The sheet skips its hidden value.");
        if (Confirms(MaterialSheetValue.Hidden))
            AnimateTo(MaterialSheetValue.Hidden, MaterialMotionTokens.EffectsFast);
    }

    /// <summary>Raised when <see cref="CurrentValue"/> or <see cref="TargetValue"/> may have changed.</summary>
    internal event Action? ValueChanged;

    /// <summary>Whether a drag may take the sheet to its hidden anchor.</summary>
    internal bool HiddenIsAnchor { get; set; }

    /// <summary>
    /// How much of the sheet shows, in logical pixels along the axis it moves on: zero when hidden, its whole extent when
    /// expanded. Reading it tracks the animation.
    /// </summary>
    internal float Visible
    {
        get
        {
            if (_dragging)
                return _dragAt;
            float to = AnchorOf(_target);
            // Source: SnapFlingBehavior.kt, animateWithTarget: coerceToTarget cuts off a release's spring at its stop.
            // AnchoredDraggableState.animateTo, which expand, show and hide use, does not.
            float travel = _travel is null ? 1 : _flung ? MathF.Min(_travel.Value, 1) : _travel.Value;
            // Ours: a spring that overshoots the expanded anchor would lift the sheet off its edge; the reference
            // stretches the surface over the gap (SheetDefaults.kt, verticalScaleUp), where this stops at the anchor.
            return Math.Clamp(_from + ((to - _from) * travel), 0, MaxAnchor);
        }
    }

    /// <summary>
    /// Gives the state the node whose theme its springs come from, the clock its animations run on and the layout to
    /// invalidate when a drag moves it.
    /// </summary>
    internal void Attach(Node node, AnimationClock? clock, Action invalidate)
    {
        _node = node;
        _clock = clock;
        _invalidate = invalidate;
        _travel?.Stop();
        _travel = Animated.Create(1, clock);
        _from = AnchorOf(_target);
        _current = _target;
    }

    /// <summary>Releases the layout the state was attached to.</summary>
    internal void Detach()
    {
        _generation++;
        _travel?.Stop();
        _travel = null;
        _invalidate = null;
        _dragging = false;
        _current = _target;
    }

    /// <summary>
    /// Places the anchors, as the reference's <c>draggableAnchors</c> block does on every measurement.
    /// </summary>
    /// <param name="partialAt">How much shows at the partially expanded anchor, or NaN when the sheet has none.</param>
    /// <param name="expandedAt">How much shows when expanded, or NaN when the sheet has no extent.</param>
    internal void SetAnchors(float partialAt, float expandedAt)
    {
        if (_skipPartiallyExpanded)
            partialAt = float.NaN;
        if (_anchored && Same(partialAt, _partialAt) && Same(expandedAt, _expandedAt))
            return;

        // Source: BottomSheet.kt, shouldPromoteToExpanded: a sheet whose partial and expanded anchors coincided follows
        // the expanded one when they part.
        bool converged = _anchored && !float.IsNaN(_partialAt) && !float.IsNaN(_expandedAt) && _partialAt == _expandedAt;
        MaterialSheetValue previous = TargetValue;
        _partialAt = partialAt;
        _expandedAt = expandedAt;
        _anchored = true;
        // Ours: the window or the content can shrink under a held pointer. Constrain the
        // live position now so the next move sees the new boundary and reaches the list.
        if (_dragging)
            _dragAt = Math.Clamp(_dragAt, MinAnchor, MaxAnchor);

        MaterialSheetValue target = _target;
        if (target == MaterialSheetValue.PartiallyExpanded)
        {
            if (converged && !float.IsNaN(expandedAt))
                target = MaterialSheetValue.Expanded;
            else if (float.IsNaN(partialAt))
                target = float.IsNaN(expandedAt) ? MaterialSheetValue.Hidden : MaterialSheetValue.Expanded;
        }
        else if (target == MaterialSheetValue.Expanded && float.IsNaN(expandedAt))
        {
            target = MaterialSheetValue.Hidden;
        }

        if (target == _target)
        {
            if (previous != TargetValue)
                ValueChanged?.Invoke();
            return;
        }
        bool settled = _current == _target;
        _target = target;
        if (settled)
            _current = target;
        ValueChanged?.Invoke();
    }

    internal bool FullyOpen => Visible >= MaxAnchor;

    internal bool CanDragBy(float opening) => opening > 0 ? !FullyOpen : opening < 0 && Visible > MinAnchor;

    /// <summary>Takes hold of the sheet where it is.</summary>
    internal void BeginDrag(TimeSpan? timestamp = null)
    {
        float at = Visible;
        _generation++;
        _travel?.Stop();
        _dragging = true;
        _dragAt = at;
        _dragDirection = 0;
        _dragStart = timestamp ?? _clock?.Now ?? default;
        ValueChanged?.Invoke();
    }

    /// <summary>Moves a held sheet.</summary>
    /// <param name="opening">How far the pointer moved, in logical pixels, positive towards the open side.</param>
    /// <returns>The movement used by the sheet, leaving the rest for its content.</returns>
    internal float DragBy(float opening)
    {
        if (!_dragging || opening == 0)
            return 0;
        // Source: SheetDefaults.kt, SheetState.newOffsetForDelta: a drag stays between the outermost anchors.
        float before = _dragAt;
        _dragAt = Math.Clamp(before + opening, MinAnchor, MaxAnchor);
        float moved = _dragAt - before;
        if (moved == 0)
            return 0;
        _dragDirection = MathF.Sign(moved);
        _invalidate?.Invoke();
        if (Nearest(_dragAt) != Nearest(before))
            ValueChanged?.Invoke();
        return moved;
    }

    /// <summary>Lets go of the sheet at a velocity positive towards the open side.</summary>
    // Source: BottomSheet.kt, BottomSheetImpl: AnchoredDraggableDefaults.flingBehavior(animationSpec = spatialFlingSpec),
    // which is defaultSpatialSpec.
    internal void EndDrag(float velocity, TimeSpan? timestamp = null)
    {
        if (!_dragging)
            return;
        // Ours: as for swipe-to-dismiss, a drag contained in one timestamp has no speed
        // estimate. Its last movement can still clear the positional threshold.
        TimeSpan now = timestamp ?? _clock?.Now ?? default;
        int direction = velocity == 0 && now == _dragStart ? _dragDirection : MathF.Sign(velocity);
        AnimateTo(Settled(ComputeTarget(_dragAt, velocity, direction)), MaterialMotionTokens.SpatialDefault, velocity, fling: true);
    }

    /// <summary>Ends a drag that was cancelled: the sheet settles on the nearest anchor.</summary>
    internal void CancelDrag()
    {
        if (!_dragging)
            return;
        AnimateTo(Settled(Nearest(_dragAt)), MaterialMotionTokens.SpatialDefault, fling: true);
    }

    // Source: AnchoredDraggable.kt, AnchoredDraggableState.settle: a target confirmValueChange refuses gives way to the
    // current value.
    private MaterialSheetValue Settled(MaterialSheetValue target) => target == _current || Confirms(target) ? target : _current;

    /// <summary>Puts the sheet on a value without animating.</summary>
    internal void SnapTo(MaterialSheetValue value)
    {
        _generation++;
        _dragging = false;
        _travel?.SnapTo(1);
        _target = _current = value;
        _from = AnchorOf(value);
        _invalidate?.Invoke();
        ValueChanged?.Invoke();
    }

    /// <param name="value">The value to settle on.</param>
    /// <param name="spring">The spring that moves the sheet, in the theme of the node the state is attached to.</param>
    /// <param name="velocity">The release speed the spring starts at, positive towards the open side.</param>
    /// <param name="fling">Whether a released drag settles, which stops at its stop instead of overshooting it.</param>
    internal void AnimateTo(MaterialSheetValue value, ThemeToken<Spring> spring, float velocity = 0, bool fling = false)
    {
        if (!_dragging && value == _target)
            return;

        float now = Visible;
        int generation = ++_generation;
        _dragging = false;
        _flung = fling;
        _from = now;
        _target = value;
        if (_travel is null || _clock is null || _clock.ReducesMotion)
        {
            _travel?.SnapTo(1);
            _current = value;
            _invalidate?.Invoke();
            ValueChanged?.Invoke();
            return;
        }

        float distance = MathF.Abs(AnchorOf(value) - now);
        if (_anchored && distance < 0.5f)
        {
            _travel.SnapTo(1);
            _current = value;
            _invalidate?.Invoke();
            ValueChanged?.Invoke();
            return;
        }

        _travel.SnapTo(0);
        _invalidate?.Invoke();
        ValueChanged?.Invoke();
        Spring motion = spring.At(_node);
        // The spring runs over the unit interval, so its rest threshold is half a pixel of the distance it stands for.
        if (_anchored)
            motion = motion with { Threshold = Math.Clamp(0.5f / distance, 0.0001f, 0.01f) };
        // Source: AnchoredDraggable.kt, anchoredDraggableFlingBehavior: the snap spring starts at the release velocity.
        // The travel runs from 0 to 1 over the signed distance, so the velocity is scaled by it.
        float toward = AnchorOf(value) - now;
        float start = velocity == 0 || MathF.Abs(toward) < 0.5f ? 0 : velocity / toward;
        _ = Finish(_travel.AnimateTo(1, motion, new System.Numerics.Vector4(start, 0, 0, 0)), generation, value);
    }

    private async Task Finish(Task<bool> settle, int generation, MaterialSheetValue value)
    {
        if (!await settle || generation != _generation)
            return;
        _current = value;
        _from = AnchorOf(value);
        // Ours: the last animation sample can already be at the anchor. Dependants of
        // CurrentValue, such as the scaffold snackbar, still need the settled layout.
        _invalidate?.Invoke();
        ValueChanged?.Invoke();
    }

    private static bool Same(float a, float b) => a == b || (float.IsNaN(a) && float.IsNaN(b));

    private float MaxAnchor => !float.IsNaN(_expandedAt) ? _expandedAt : !float.IsNaN(_partialAt) ? _partialAt : 0;

    private float MinAnchor => HiddenIsAnchor ? 0 : !float.IsNaN(_partialAt) ? _partialAt : MaxAnchor;

    private float AnchorOf(MaterialSheetValue value) => value switch
    {
        MaterialSheetValue.Hidden => 0,
        MaterialSheetValue.PartiallyExpanded when !float.IsNaN(_partialAt) => _partialAt,
        _ => MaxAnchor,
    };

    /// <summary>
    /// The anchor nearest a position. Source: AnchoredDraggable.kt, DefaultDraggableAnchors.closestAnchor: of anchors
    /// equally near, the one added last, and the sheets add Hidden, PartiallyExpanded, Expanded in that order.
    /// </summary>
    private MaterialSheetValue Nearest(float at)
    {
        MaterialSheetValue nearest = _current;
        float distance = float.PositiveInfinity;
        Consider(HiddenIsAnchor, MaterialSheetValue.Hidden, 0);
        Consider(!float.IsNaN(_partialAt), MaterialSheetValue.PartiallyExpanded, _partialAt);
        Consider(!float.IsNaN(_expandedAt), MaterialSheetValue.Expanded, _expandedAt);
        return nearest;

        void Consider(bool available, MaterialSheetValue value, float anchor)
        {
            if (!available || MathF.Abs(at - anchor) > distance)
                return;
            nearest = value;
            distance = MathF.Abs(at - anchor);
        }
    }

    /// <summary>The nearest anchor on one side of a position, itself included.</summary>
    private MaterialSheetValue NearestToward(float at, bool opening)
    {
        MaterialSheetValue nearest = _current;
        float distance = float.PositiveInfinity;
        Consider(HiddenIsAnchor, MaterialSheetValue.Hidden, 0);
        Consider(!float.IsNaN(_partialAt), MaterialSheetValue.PartiallyExpanded, _partialAt);
        Consider(!float.IsNaN(_expandedAt), MaterialSheetValue.Expanded, _expandedAt);
        return nearest;

        void Consider(bool available, MaterialSheetValue value, float anchor)
        {
            float delta = opening ? anchor - at : at - anchor;
            if (!available || delta < 0 || delta > distance)
                return;
            nearest = value;
            distance = delta;
        }
    }

    // Source: AnchoredDraggable.kt, computeTarget. A fling goes to the next anchor in its direction.
    // Slower movement must clear the positional threshold measured from the anchor behind it.
    private MaterialSheetValue ComputeTarget(float at, float velocity, int direction)
    {
        if (direction == 0)
            return Nearest(at);
        bool opening = direction > 0;
        if (MathF.Abs(velocity) >= MaterialFling.AnchorVelocity)
            return NearestToward(at, opening);
        MaterialSheetValue behind = NearestToward(at, !opening);
        return MathF.Abs(at - AnchorOf(behind)) >= PositionalThreshold ? NearestToward(at, opening) : behind;
    }
}
