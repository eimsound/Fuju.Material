using System.Numerics;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <remarks>
/// The shape springs between the corners the look names on <see cref="MaterialMotion.SpatialFast"/>, as
/// <c>ToggleButton.kt</c>'s <c>rememberAnimatedShape</c> does. The container colour crosses over on
/// <see cref="MaterialMotion.EffectsDefault"/> instead of swapping: the reference hands the colour straight to its
/// Surface, which reads as a flash, and a deliberate deviation smooths it into a change of state.
/// </remarks>
/// <summary>
/// A Material 3 Expressive toggle button: presses like a button, keeps a checked state, and morphs its container between
/// the unselected circle and the checked square corner.
/// </summary>
/// <remarks>
/// Built on the same foundation as every other Material control — the shared <see cref="MaterialButtonMetrics"/> sizes,
/// the shared <see cref="MaterialRipple"/> press indication and focus ring, the state-layer opacities and the motion
/// tokens — so a toggle anywhere in the package behaves and reads like the rest.
/// Source: androidx.compose.material3 1.5.0 ToggleButton.kt and ToggleButtonDefaults; its unselected container is
/// <c>FilledButtonTokens.UnselectedContainerColor</c> (surface container) and its checked container and labels are the
/// primary pair; its shapes are <c>ContainerShapeRound</c> (full), <c>PressedContainerShape</c> (corner small) and
/// <c>SelectedContainerShapeSquare</c> (corner medium), which are the button sizes' own corner values.
/// </remarks>
/// <summary>
/// The colour roles and corner rule of one toggle button: the reference lets a caller replace
/// <c>ToggleButtonDefaults.colors</c> and <c>ToggleButtonShapes</c>, and so do the package's own complex controls — the
/// time picker's period pills keep the picker's roles while using the shared toggle shell for its press indication,
/// focus ring and shape transition.
/// </summary>
/// <remarks>The roles and corners a caller may replace, as <c>ToggleButtonDefaults</c> allows.</remarks>
public readonly struct MaterialToggleButtonLook : IEquatable<MaterialToggleButtonLook>
{
    /// <summary>Creates a look from its roles and corners.</summary>
    /// <inheritdoc cref="MaterialToggleButtonLook"/>
    public MaterialToggleButtonLook(ColorToken uncheckedContainer, ColorToken uncheckedContent,
        ColorToken checkedContainer, ColorToken checkedContent,
        float uncheckedCorner, float checkedCorner, float pressedCorner, MaterialPolygon? shape = null)
    {
        Shape = shape;
        UncheckedContainer = uncheckedContainer;
        UncheckedContent = uncheckedContent;
        CheckedContainer = checkedContainer;
        CheckedContent = checkedContent;
        UncheckedCorner = uncheckedCorner;
        CheckedCorner = checkedCorner;
        PressedCorner = pressedCorner;
    }

    /// <summary>The container role when unchecked.</summary>
    public ColorToken UncheckedContainer { get; }
    /// <summary>The content role when unchecked.</summary>
    public ColorToken UncheckedContent { get; }
    /// <summary>The container role when checked.</summary>
    public ColorToken CheckedContainer { get; }
    /// <summary>The content role when checked.</summary>
    public ColorToken CheckedContent { get; }
    /// <summary>The container's corner radius when unchecked, in logical pixels.</summary>
    public float UncheckedCorner { get; }
    /// <summary>The container's corner radius when checked, in logical pixels.</summary>
    public float CheckedCorner { get; }
    /// <summary>The container's corner radius while pressed, in logical pixels.</summary>
    public float PressedCorner { get; }

    /// <summary>
    /// The polygon the container is drawn as, or <see langword="null"/> for the corner morph.
    /// </summary>
    /// <remarks>
    /// Ours: ToggleButton.kt morphs between <c>Shape</c>s, which this package's look writes as corners. A polygon replaces the
    /// morph — its corners cannot spring — and its indication follows the outline; nothing is drawn outside the shape, since
    /// clipping to a path waits on eimsound/Fuju#2.
    /// </remarks>
    public MaterialPolygon? Shape { get; }

    /// <inheritdoc/>
    public bool Equals(MaterialToggleButtonLook other) =>
        UncheckedContainer.Equals(other.UncheckedContainer) &&
        UncheckedContent.Equals(other.UncheckedContent) &&
        CheckedContainer.Equals(other.CheckedContainer) &&
        CheckedContent.Equals(other.CheckedContent) &&
        UncheckedCorner.Equals(other.UncheckedCorner) &&
        CheckedCorner.Equals(other.CheckedCorner) &&
        PressedCorner.Equals(other.PressedCorner);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is MaterialToggleButtonLook other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() =>
        HashCode.Combine(UncheckedContainer, UncheckedContent, CheckedContainer, CheckedContent, UncheckedCorner, CheckedCorner, PressedCorner);

    /// <summary>Whether two looks are equal.</summary>
    public static bool operator ==(MaterialToggleButtonLook left, MaterialToggleButtonLook right) => left.Equals(right);

    /// <summary>Whether two looks differ.</summary>
    public static bool operator !=(MaterialToggleButtonLook left, MaterialToggleButtonLook right) => !left.Equals(right);
}

/// <remarks>
/// The shape springs between the corners the look names on <see cref="MaterialMotion.SpatialFast"/>, as
/// <c>ToggleButton.kt</c>'s <c>rememberAnimatedShape</c> does. The container colour crosses over on
/// <see cref="MaterialMotion.EffectsDefault"/> instead of swapping: the reference hands the colour straight to its
/// Surface, which reads as a flash, and a deliberate deviation smooths it into a change of state.
/// </remarks>
/// <summary>
/// A Material 3 Expressive toggle button: presses like a button, keeps a checked state, and morphs its container between
/// the unselected circle and the checked square corner. The reference's base for the toggle-shaped parts of its own
/// complex controls, and this package's.
/// </summary>
public static class MaterialToggleButton
{
    /// <summary>Creates a toggle button with a label and an optional leading icon.</summary>
    /// <param name="isChecked">Reads the checked state; tracked.</param>
    /// <param name="onCheckedChange">Called with the new state when the button is activated.</param>
    /// <param name="label">The label.</param>
    /// <param name="size">The button size, from the shared button sizes.</param>
    /// <param name="icon">An optional leading icon.</param>
    /// <param name="name">The accessible name; defaults to <paramref name="label"/>.</param>
    /// <param name="height">A height other than the size's own, for a control that gives its toggles a bespoke height.</param>
    /// <param name="labelStyle">A label style other than the size's own; tracked when it reads state.</param>
    /// <param name="look">The container roles and corners, when they are not <see cref="MaterialToggleButtonStyles.Look"/>'s.</param>
    /// <param name="role">The accessibility role, a check box as ToggleButton.kt sets.</param>
    /// <param name="visualAlignment">Where the container sits in its at-least-48-pixel target.</param>
    internal static Node Create(Func<bool> isChecked, Action<bool> onCheckedChange, string label,
        MaterialButtonSize size = MaterialButtonSize.Small, VectorPath? icon = null, string? name = null,
        float? height = null, Func<TextStyleToken>? labelStyle = null, MaterialToggleButtonLook? look = null,
        SemanticRole role = SemanticRole.CheckBox, Align visualAlignment = Align.Center)
    {
        ArgumentNullException.ThrowIfNull(isChecked);
        ArgumentNullException.ThrowIfNull(onCheckedChange);
        ArgumentNullException.ThrowIfNull(label);
        MaterialButtonMetrics metrics = MaterialButtonMetrics.For(size);
        TextNode text = UI.Text(label).TextStyle(labelStyle ?? (() => metrics.TextStyle)).MaxLines(1);
        RowLayout content = icon is null
            ? UI.Row(text)
            : UI.Row(UI.Icon(icon).Width(metrics.IconSize).Height(metrics.IconSize), text).Gap(metrics.IconGap);
        content.AlignItems(Align.Center).Justify(Justify.Center)
            .Padding(new Insets(metrics.HorizontalInset, metrics.VerticalInset))
            .MinHeight(height ?? metrics.Height);
        return Build(content, isChecked, onCheckedChange, size, name ?? label, height ?? metrics.Height, look, role, visualAlignment);
    }

    /// <summary>Creates a toggle button around content of the caller's own, such as a clock's hour and minute readout.</summary>
    /// <param name="content">The content, laid out inside the container.</param>
    /// <param name="isChecked">Reads the checked state; tracked.</param>
    /// <param name="onCheckedChange">Called with the new state when the button is activated.</param>
    /// <param name="size">The button size, from the shared button sizes.</param>
    /// <param name="name">The accessible name.</param>
    /// <param name="height">The container height; the size's own when omitted.</param>
    /// <param name="look">The container roles and corners, when they are not <see cref="MaterialToggleButtonStyles.Look"/>'s.</param>
    /// <param name="role">The accessibility role, a check box as ToggleButton.kt sets.</param>
    /// <param name="visualAlignment">Where the container sits in its at-least-48-pixel target.</param>
    internal static Node Create(Node content, Func<bool> isChecked, Action<bool> onCheckedChange,
        MaterialButtonSize size = MaterialButtonSize.Small, string? name = null, float? height = null,
        MaterialToggleButtonLook? look = null, SemanticRole role = SemanticRole.CheckBox, Align visualAlignment = Align.Center)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(isChecked);
        ArgumentNullException.ThrowIfNull(onCheckedChange);
        MaterialButtonMetrics metrics = MaterialButtonMetrics.For(size);
        return Build(content, isChecked, onCheckedChange, size, name, height ?? metrics.Height, look, role, visualAlignment);
    }

    private static Node Build(Node content, Func<bool> isChecked, Action<bool> onCheckedChange,
        MaterialButtonSize size, string? name, float height, MaterialToggleButtonLook? lookOverride, SemanticRole role,
        Align visualAlignment)
    {
        MaterialToggleButtonLook look = lookOverride ?? MaterialToggleButtonStyles.Look(size, height);
        var target = new Target(visualAlignment);
        var pill = new MaterialTogglePill(content, isChecked, look, target);
        // The indication is clipped to the checked shape the pill settles into: a bare Full clip would round the state
        // layer into a stadium and hide the shape morph underneath it.
        var ripple = new MaterialRipple(look.UncheckedContent, new CornerRadii(look.CheckedCorner))
        {
            ContentColorSource = () => isChecked() ? look.CheckedContent : look.UncheckedContent,
            Polygon = look.Shape is null ? null : () => look.Shape,
            DisabledFill = MaterialColors.OnSurface,
            DisabledFillOpacity = MaterialStateLayer.DisabledContainer,
            // ToggleButton.kt hands its Surface the animated shape, so the press indication morphs with the container
            // instead of keeping a corner the pill has already left behind.
            Shape = () => new CornerRadii(pill.CurrentCorner),
        };
        Node visual = ripple.Wrap(pill, target).Style(MaterialToggleButtonStyles.Frame);
        target.SetVisual(visual);
        target.Checkable(isChecked, onCheckedChange).Role(role);
        ripple.InteractionChanged = pill.RetargetFromInteraction;
        pill.ShapeChanged = ripple.InvalidateOverlays;
        pill.Bind(isChecked);
        if (name is not null)
            target.AccessibleName(name);
        return target;
    }

    /// <summary>The clickable, focusable target: the container centred in a square at least 48 pixels on each side.</summary>
    private sealed class Target(Align alignment) : Layout
    {
        private Node? _visual;

        internal void SetVisual(Node visual)
        {
            _visual = visual;
            AddChild(visual);
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            Size visual = default;
            for (int i = 0; i < children.Count; i++)
            {
                if (!ReferenceEquals(children[i].Node, _visual))
                    continue;
                visual = children[i].Measure(constraints);
                children[i].Place(0, 0);
            }

            Size own = constraints.Constrain(new Size(
                MathF.Max(visual.Width, MaterialButton.TouchTargetSize),
                MathF.Max(visual.Height, MaterialButton.TouchTargetSize)));
            if (_visual is { } node && children.Count > 0)
            {
                float y = alignment switch
                {
                    Align.Start => 0,
                    Align.End => own.Height - visual.Height,
                    _ => (own.Height - visual.Height) / 2,
                };
                for (int i = 0; i < children.Count; i++)
                    if (ReferenceEquals(children[i].Node, node))
                        children[i].Place((own.Width - visual.Width) / 2, y);
            }

            return own;
        }
    }
}

/// <summary>
/// The toggle button's container: the pill ToggleButton.kt hands to a Surface, painted here so its corners can spring
/// between the ones its look names — <c>rememberAnimatedShape</c>'s motion, which a style swap cannot carry.
/// </summary>
internal sealed class MaterialTogglePill : Layout, IAnimator
{
    private readonly Node _content;
    private readonly Func<bool> _isChecked;
    private readonly MaterialToggleButtonLook _look;
    private readonly Node _interactionSource;
    private readonly CanvasNode _container;
    private Track _corner;
    private float _cornerTarget;
    private Track _fill;
    private float _fillTarget;
    private AnimationClock? _clock;

    /// <summary>The corner the container is drawn at, which the indication follows.</summary>
    internal float CurrentCorner => _corner.Value.X;

    /// <summary>Runs after the corner moves, so the overlays over the container paint again at the new one.</summary>
    internal Action? ShapeChanged;

    internal MaterialTogglePill(Node content, Func<bool> isChecked, MaterialToggleButtonLook look, Node interactionSource)
    {
        _content = content;
        _isChecked = isChecked;
        _look = look;
        _interactionSource = interactionSource;
        _cornerTarget = Corner(isChecked());
        _corner.SnapTo(new Vector4(_cornerTarget, 0, 0, 0));
        _fillTarget = isChecked() ? 1 : 0;
        _fill.SnapTo(new Vector4(_fillTarget, 0, 0, 0));
        _container = UI.Canvas(PaintContainer);
        AddChild(_container);
        AddChild(content);
        this.Foreground(Content());
    }

    /// <summary>Follows the checked state: each change repaints the colours and springs the corners.</summary>
    internal void Bind(Func<bool> isChecked) =>
        Binding<bool>.Start(this, isChecked, static (node, _) => ((MaterialTogglePill)node).Retarget());

    /// <summary>Follows a press: ToggleButton.kt's pressed shape squares the corners while the press is held.</summary>
    internal void RetargetFromInteraction() => Retarget();

    private void Retarget()
    {
        this.Foreground(Content());
        bool pressed = _interactionSource.GetInteraction() is { IsPressed: true } or { IsKeyPressed: true };
        float cornerTarget = _look.Shape is not null ? 0 : pressed ? _look.PressedCorner : Corner(_isChecked());
        // The fill crosses over on the effects motion rather than swapping, so the switch of states reads as a change
        // rather than a flash; the shape keeps ToggleButton.kt's own spring.
        float fillTarget = _isChecked() ? 1 : 0;
        bool cornerMoves = cornerTarget != _cornerTarget;
        bool fillMoves = fillTarget != _fillTarget;
        if (!cornerMoves && !fillMoves)
        {
            _container.InvalidatePaint();
            return;
        }

        AnimationClock? clock = WindowHost is { IsShowing: true } host ? host.Clock : null;
        if (clock is null || clock.ReducesMotion)
        {
            _clock?.Remove(this);
            _clock = null;
            if (cornerMoves)
                _corner.SnapTo(new Vector4(cornerTarget, 0, 0, 0));
            if (fillMoves)
                _fill.SnapTo(new Vector4(fillTarget, 0, 0, 0));
        }
        else
        {
            if (cornerMoves)
                _corner.StartSpring(_corner.Value, new Vector4(cornerTarget, 0, 0, 0), MaterialMotion.SpatialFast);
            if (fillMoves)
                _fill.StartSpring(_fill.Value, new Vector4(fillTarget, 0, 0, 0), MaterialMotion.EffectsDefault);
            _clock = clock;
            if (!clock.IsAnimating(this))
                clock.Add(this);
        }

        _cornerTarget = cornerTarget;
        _fillTarget = fillTarget;
        _container.InvalidatePaint();
        ShapeChanged?.Invoke();
    }

    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        bool shape = _corner.Advance(now, reduceMotion);
        bool fill = _fill.Advance(now, reduceMotion);
        _container.InvalidatePaint();
        if (shape)
            ShapeChanged?.Invoke();
        if (!shape && !fill)
            _clock = null;
        return shape || fill;
    }

    protected override void OnUnmount()
    {
        _clock?.Remove(this);
        _clock = null;
        base.OnUnmount();
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = constraints.Constrain(children[1].Measure(constraints));
        children[0].Measure(Constraints.Tight(size));
        children[0].Place(0, 0);
        children[1].Measure(Constraints.Tight(size));
        children[1].Place(0, 0);
        return size;
    }

    private ColorToken Content() => _isChecked() ? _look.CheckedContent : _look.UncheckedContent;

    private float Corner(bool on) => on ? _look.CheckedCorner : _look.UncheckedCorner;

    private void PaintContainer(CanvasContext context)
    {
        Size size = context.Size;
        if (!(size.Width > 0) || !(size.Height > 0))
            return;
        // The shared ripple paints the disabled fill over this container, as it does for the button's own shell.
        Color fill = Blend(context.Resolve(_look.UncheckedContainer), context.Resolve(_look.CheckedContainer), _fill.Value.X);
        if (fill.A == 0)
            return;
        if (_look.Shape is { } shape)
        {
            PathBuilder path = context.NewPath();
            shape.AddTo(path, new Rect(0, 0, size.Width, size.Height));
            context.FillPath(path, fill);
            return;
        }

        context.FillRoundedRect(new Rect(0, 0, size.Width, size.Height), new CornerRadii(_corner.Value.X), fill);
    }

    private static Color Blend(Color from, Color to, float amount)
    {
        amount = Math.Clamp(amount, 0, 1);
        return new Color(
            from.R + ((to.R - from.R) * amount),
            from.G + ((to.G - from.G) * amount),
            from.B + ((to.B - from.B) * amount),
            from.A + ((to.A - from.A) * amount));
    }
}

/// <summary>The toggle button's container in each state, from ToggleButtonDefaults: the roles and corners a look names.</summary>
public static class MaterialToggleButtonStyles
{
    /// <summary>
    /// The reference's look: the surface container role with on-surface content unchecked, the primary pair checked, the
    /// unselected circle and the size's own square corner, with the size's pressed corner between them.
    /// </summary>
    public static MaterialToggleButtonLook Look(MaterialButtonSize size, float height)
    {
        MaterialButtonMetrics metrics = MaterialButtonMetrics.For(size);
        return new MaterialToggleButtonLook(
            MaterialColors.SurfaceContainer, MaterialColors.OnSurface,
            MaterialColors.Primary, MaterialColors.OnPrimary,
            MathF.Min(height, height) / 2, metrics.SquareCorner, metrics.PressedCorner);
    }

    /// <summary>
    /// The shell every state shares. The colours are painted by the pill itself, which reads them live, so nothing here
    /// depends on a tracked read; what is left is the inset focus ring and the disabled opacity.
    /// </summary>
    public static Style Frame { get; } = CreateFrame();

    private static Style CreateFrame()
    {
        Style frame = new Style()
            .Disabled(static s => s.Opacity(MaterialStateLayer.Disabled))
            .FocusVisible(static s => s.FocusVisual());
        frame.Freeze();
        return frame;
    }

    /// <summary>The content role of a state, which the shared ripple draws its state layer and ripple in.</summary>
    public static ColorToken Content(MaterialToggleButtonLook look, bool isChecked) =>
        isChecked ? look.CheckedContent : look.UncheckedContent;
}
