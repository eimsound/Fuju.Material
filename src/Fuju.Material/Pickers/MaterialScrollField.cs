using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// A wheel of options that snaps to the one under its centre, from ScrollField.kt: the field a Material time scroll picker is
/// made of.
/// </summary>
/// <remarks>
/// The options repeat, so a wheel turns past its last option into its first without a seam; the selected one sits on the centre
/// line and its neighbours fade with distance from it. Ours: ScrollField.kt is a pager with a snap spec per drag; this turns the
/// same way with Fuju's drag, wheel and keyboard, and settles on the nearest option with the reference's fast snap.
/// </remarks>
public sealed class MaterialScrollFieldNode : Layout
{
    /// <summary>How tall one option is, from ScrollFieldDefaults.ItemHeight.</summary>
    public const float ItemHeight = 40; // Source: ScrollField.kt, ScrollFieldDefaults.ItemHeight.

    /// <summary>How many options are visible, from ScrollFieldDefaults' three-row field.</summary>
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
        _labels = new TextNode[(VisibleOptions * 2) + 1];
        for (int i = 0; i < _labels.Length; i++)
        {
            _labels[i] = Text(string.Empty).TextStyle(MaterialTypography.DisplaySmall).MaxLines(1);
            AddChild(_labels[i]);
        }

        ItemSize = itemHeight;
        _shown = state.Position;
        this.AccessibleName(accessibleName).Role(SemanticRole.SpinButton).Focusable();
        this.Draggable(OnDrag);
        // The wheel of a mouse turns this field where the pointer is over it, before the page it sits in scrolls: a reader
        // turning the wheel over a time picker means the time, not the page.
        this.OnPreviewScroll(OnWheel);
        this.OnControlKeyDown(OnKeyDown);
        // The wheel is a window onto a longer list: the options past its first and last rows are the field's fade, not its
        // overflow, so they are clipped to the three rows it shows.
        ClipsContent = true;
        State.TargetChanged += OnTargetChanged;
    }

    /// <summary>The field's position.</summary>
    public MaterialScrollFieldState State { get; }

    /// <summary>How tall one option is.</summary>
    public float ItemSize { get; }

    /// <inheritdoc/>
    protected override void OnMount()
    {
        // A wheel shown again after a form was switched starts on an option, never part way between two: an interrupted drag
        // or settle leaves the state between options, and a wheel that starts there looks stuck on nothing.
        // A wheel is pointed at by its state while it is in the tree: a wheel that is shown again after a form switch has to hear
        // the state again, which a subscription made once in its constructor would not.
        State.TargetChanged += OnTargetChanged;
        _position = Animated.Create(MathF.Round(State.TargetPosition), WindowHost?.Clock);
        _shown = MathF.Round(State.TargetPosition);
        _effect = Effect.Start(() =>
        {
            if (_position is null)
                return;
            if (_position.Value == _shown && !_dragging)
            {
                State.Advance(_shown, State.Nearest(_shown), _position.IsRunning);
                // At rest between two options — after an animation was interrupted, say — the wheel puts itself on the
                // nearest one rather than staying half way for good.
                float nearest = MathF.Round(_position.Value);
                if (!_position.IsRunning && MathF.Abs(nearest - _position.Value) > 0.001f)
                    _position.SnapTo(nearest);
                return;
            }

            _shown = _position.Value;
            State.Advance(_shown, State.Nearest(_shown), _position.IsRunning || _dragging);
            // The labels are children placed by the layout, so moving the wheel lays it out again rather than only repainting:
            // a repaint alone leaves the numbers where they were and the wheel looking stuck.
            InvalidateLayout();
        });
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        // A wheel taken out of the tree is at rest: a state left saying it is still scrolling keeps a picker from moving it to the
        // time it holds when the wheel comes back.
        State.Advance(State.Position, State.Nearest(State.Position), false);
        State.TargetChanged -= OnTargetChanged;
        _effect?.Dispose();
        _effect = null;
        _position?.Stop();
        _position = null;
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
        if (_position is null)
            return;
        float step = MathF.Sign(e.DeltaY);
        if (step == 0)
            return;
        Select(State.Nearest(_position.Value + step));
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
                Select(State.Nearest(_position.Value + 1));
                break;
            case NamedKey.ArrowUp:
            case NamedKey.ArrowLeft:
                Select(State.Nearest(_position.Value - 1));
                break;
            case NamedKey.Home:
                Select(0);
                break;
            case NamedKey.End:
                Select(State.ItemCount - 1);
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    private void SettleTo(float target)
    {
        if (_position is null)
            return;
        _ = _position.AnimateTo(target,
            WindowHost?.Clock is { ReducesMotion: true } ? new Motion(TimeSpan.Zero) : Snap);
    }

    private void Select(int index) => State.Select(index);

    /// <summary>Animates to the option the state was asked for, whether that came from a drag, the wheel, a key or the caller.</summary>
    private void OnTargetChanged(float target) => SettleTo(target);

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float height = ItemSize * VisibleOptions;
        float width = constraints.HasBoundedWidth ? constraints.MaxWidth : ItemSize * 2;
        Size size = constraints.Constrain(new Size(width, height));
        float centre = size.Height / 2;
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
    public static MaterialScrollFieldNode Create(MaterialScrollFieldState state, Func<int, string> label,
        string accessibleName, float itemHeight = ItemHeight) =>
        new(state, label, itemHeight, accessibleName);
}
