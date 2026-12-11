using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// A wheel of options that snaps to the one under its centre, from ScrollField.kt: the field a Material time scroll picker is made
/// of.
/// </summary>
/// <remarks>
/// <para>
/// The options repeat, so a wheel turns past its last option into its first without a seam; the selected one sits on the centre
/// line and its neighbours fade with distance from it.
/// </para>
/// <para>
/// Ours: ScrollField.kt is a pager with a snap spec per drag; this keeps an unrolled fractional position over a repeating list and
/// lands on it, which is what lets the wheel turn without a seam, move one option per key rather than one page, and jump to a far
/// option instead of rolling through the whole list to reach it.
/// </para>
/// </remarks>
public sealed class MaterialScrollFieldNode : Layout
{
    /// <summary>
    /// How tall one option is. Ours: 40 dp fits three rows in the reference's 120 dp <c>ScrollFieldHeight</c>;
    /// <c>ScrollFieldDefaults.ItemHeight</c> is 52 dp, which shows about two and a quarter rows.
    /// </summary>
    public const float ItemHeight = 40; // Source: ScrollFieldHeight 120 dp from ScrollField.kt; the slot height is ours.

    /// <summary>How many options are visible: the three 40 dp rows that fill the reference's 120 dp field.</summary>
    public const int VisibleOptions = 3;

    // Source: ScrollField.kt's snap, AnchoredDraggableDefaults.SnapAnimationSpec: a 300 ms tween on the legacy curve.
    private static readonly Motion Snap = Motion.Milliseconds(300, MaterialMotion.Legacy);

    private readonly Func<int, string> _label;
    private readonly TextNode[] _labels;
    private Animated<float>? _position;
    private Effect? _effect;
    private float _dragBase;
    private bool _dragging;
    private float _shown;

    internal MaterialScrollFieldNode(MaterialScrollFieldState state, Func<int, string> label, float itemHeight,
        string accessibleName)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(label);
        ArgumentException.ThrowIfNullOrWhiteSpace(accessibleName);
        State = state;
        _label = label;
        ItemSize = itemHeight;
        _shown = MathF.Round(state.TargetPosition);
        _labels = new TextNode[(VisibleOptions * 2) + 1];
        for (int i = 0; i < _labels.Length; i++)
        {
            _labels[i] = Text(string.Empty).TextStyle(MaterialTypography.DisplaySmall).MaxLines(1);
            AddChild(_labels[i]);
        }

        this.AccessibleName(accessibleName).Role(SemanticRole.SpinButton).Focusable();
        this.Draggable(OnDrag);
        // The wheel of a mouse turns this field where the pointer is over it, before the page it sits in scrolls: a reader
        // turning the wheel over a time picker means the time, not the page.
        this.OnScroll(OnWheel);
        this.OnControlKeyDown(OnKeyDown);
        ClipsContent = true;
    }

    /// <summary>The field's position.</summary>
    public MaterialScrollFieldState State { get; }

    /// <summary>How tall one option is.</summary>
    public float ItemSize { get; }

    /// <summary>Lays the wheel out again, so the numbers it shows are the ones it holds.</summary>
    internal void Relayout() => InvalidateLayout();

    /// <inheritdoc/>
    protected override void OnMount()
    {
        // One subscription, made while the wheel is in the tree: a form switch takes the wheel out and puts the same instance
        // back, so a subscription made once in the constructor would be gone after the first round trip.
        State.TargetChanged += OnTargetChanged;
        _position = Animated.Create(MathF.Round(State.TargetPosition), WindowHost?.Clock);
        _shown = MathF.Round(State.TargetPosition);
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
    }

    /// <summary>Follows the animated position into the drawn one, and keeps the wheel from resting between two options.</summary>
    private void OnFrame()
    {
        if (_position is null || !IsMounted)
            return;
        float value = _position.Value;
        // A wheel whose value is not a number has nothing to show and nothing to settle: it neither lays out nor spins.
        if (!float.IsFinite(value))
            return;
        bool moved = MathF.Abs(value - _shown) > 0.0001f;
        _shown = value;
        State.Arrive(value, _position.IsRunning || _dragging);
        if (moved)
        {
            // The labels are children placed by the layout, so moving the wheel lays it out again rather than only repainting:
            // a repaint alone leaves the numbers where they were and the wheel looking stuck.
            InvalidateLayout();
            return;
        }

        // At rest between two options — after an interrupted drag or animation — the wheel puts itself on the nearest one.
        float nearest = MathF.Round(value);
        if (!_dragging && !_position.IsRunning && MathF.Abs(nearest - value) > 0.001f)
        {
            _position.SnapTo(nearest);
            InvalidateLayout();
        }
    }

    /// <summary>Animates to the option the state was asked for, whether that came from a drag, the wheel, a key or the caller.</summary>
    private void OnTargetChanged(float target) => SettleTo(target);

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

        // The clock snaps a tween itself when motion is reduced, so the settle always asks for its own motion.
        _ = _position.AnimateTo(target, Snap);
    }

    private void OnDrag(DragEventArgs e)
    {
        if (_position is null)
            return;
        if (e.Phase == DragPhase.Started)
        {
            _dragging = true;
            _dragBase = _position.Value;
            return;
        }

        if (e.Phase == DragPhase.Moved)
        {
            // One option per item height, so the wheel follows the pointer exactly.
            _position.SnapTo(_dragBase - (e.Total.Y / ItemSize));
            return;
        }

        _dragging = false;
        State.Select(State.Nearest(_position.Value));
    }

    private void OnWheel(ScrollEventArgs e)
    {
        // A wheel turned with Control or Meta asks for a zoom, which is for whoever is above this field.
        bool zoom = (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0 && (e.Modifiers & KeyModifiers.Alt) == 0;
        if (_position is null || zoom)
            return;
        float step = MathF.Sign(e.DeltaY);
        if (step == 0)
            return;
        State.Select(State.Nearest(_position.Value + step));
        e.Handled = true;
    }

    private void OnKeyDown(KeyEventArgs e)
    {
        if (e.Kind != KeyEventKind.Down || e.Handled || _position is null)
            return;
        switch (e.Key.Named)
        {
            case NamedKey.ArrowDown:
            case NamedKey.ArrowRight:
                State.Select(State.Nearest(_position.Value + 1));
                break;
            case NamedKey.ArrowUp:
            case NamedKey.ArrowLeft:
                State.Select(State.Nearest(_position.Value - 1));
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
        float height = ItemSize * VisibleOptions;
        float width = constraints.HasBoundedWidth ? constraints.MaxWidth : ItemSize * 2;
        Size size = constraints.Constrain(new Size(width, height));
        float centre = size.Height / 2;
        // Laying out is what makes the wheel show what it holds: a wheel asked for another option while it was away from the tree
        // cannot have animated to it, so it takes the option here, and one that is still moving lays out where it has reached.
        if (_position is { } animation && float.IsFinite(State.TargetPosition))
        {
            // A wheel that is away from the screen cannot animate — a form switch keeps it mounted but hidden, and its frames stop
            // with it — so it takes the option it was asked for here instead of waiting for a frame that will not come.
            // A finger on the wheel is the authority while it is there, so nothing is taken from it.
            if (!_dragging && (!IsEffectivelyVisible || !animation.IsRunning) &&
                MathF.Abs(animation.Value - State.TargetPosition) > 0.001f)
            {
                animation.Stop();
                animation.SnapTo(State.TargetPosition);
            }

            if (float.IsFinite(animation.Value))
                _shown = animation.Value;
        }
        int first = (int)MathF.Floor(_shown);
        for (int i = 0; i < children.Count; i++)
        {
            LayoutChild child = children[i];
            // Each label is the option that sits where that label's slot is, so the wheel is a window onto the list.
            int option = first + (i - (VisibleOptions - 1));
            if (child.Node is TextNode text)
            {
                string label = _label(((option % State.ItemCount) + State.ItemCount) % State.ItemCount);
                if (!string.Equals(text.Content, label, StringComparison.Ordinal))
                    text.Content = label;
            }

            Size measured = child.Measure(Constraints.Loose(new Size(size.Width, ItemSize)));
            float y = centre + ((option - _shown) * ItemSize) - (measured.Height / 2);
            child.Place((size.Width - measured.Width) / 2, y);
            // Options fade with their distance from the centre line, as ScrollField's rows do.
            float distance = MathF.Abs(option - _shown);
            child.Node.Opacity(Math.Clamp(1 - (distance * 0.45f), 0, 1));
        }

        return size;
    }

    /// <summary>A field of options, snapping to the one under its centre.</summary>
    /// <param name="state">The field's position, which the caller keeps to read the selected option.</param>
    /// <param name="label">The text of an option.</param>
    /// <param name="accessibleName">The field's accessible name.</param>
    /// <param name="itemHeight">How tall one option is; <see cref="ItemHeight"/> when omitted.</param>
    internal static MaterialScrollFieldNode Create(MaterialScrollFieldState state, Func<int, string> label,
        string accessibleName, float itemHeight = ItemHeight) =>
        new(state, label, itemHeight, accessibleName);
}
