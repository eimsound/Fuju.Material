using System.Numerics;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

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
        float uncheckedCorner, float checkedCorner, float pressedCorner)
    {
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
    public static Node Create(Func<bool> isChecked, Action<bool> onCheckedChange, string label,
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
    public static Node Create(Node content, Func<bool> isChecked, Action<bool> onCheckedChange,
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
        // The indication is clipped to the checked shape the pill settles into: a bare Full clip would round the state
        // layer into a stadium and hide the shape morph underneath it.
        var ripple = new MaterialRipple(look.UncheckedContent, new CornerRadii(look.CheckedCorner))
        {
            ContentColorSource = () => isChecked() ? look.CheckedContent : look.UncheckedContent,
            DisabledFill = MaterialColors.OnSurface,
            DisabledFillOpacity = MaterialStateLayer.DisabledContainer,
        };

        var target = new Target(visualAlignment, look, isChecked);
        Node visual = ripple.Wrap(content, target);
        visual.Style(() => MaterialToggleButtonStyles.For(look, isChecked()));
        target.SetVisual(visual);
        ripple.InteractionChanged = target.Retarget;
        target.Checkable(isChecked, onCheckedChange).Role(role);
        Binding<bool>.Start(target, isChecked, static (n, _) => ((Target)n).Retarget());
        if (name is not null)
            target.AccessibleName(name);
        return target;
    }

    /// <summary>The clickable, focusable target: the container centred in a square at least 48 pixels on each side.</summary>
    private sealed class Target(Align alignment, MaterialToggleButtonLook look, Func<bool> isChecked) : Layout, IAnimator
    {
        private Node? _visual;
        private Track _corner;
        private float _cornerTarget;
        private AnimationClock? _clock;

        internal void SetVisual(Node visual)
        {
            _visual = visual;
            AddChild(visual);
            _cornerTarget = Corner(isChecked());
            _corner.SnapTo(new Vector4(_cornerTarget, 0, 0, 0));
            ApplyCorner();
        }

        /// <summary>Springs to the corner the state asks for, as rememberAnimatedShape does for ToggleButton.kt.</summary>
        internal void Retarget()
        {
            bool pressed = GetInteraction() is { IsPressed: true } or { IsKeyPressed: true };
            float target = pressed ? look.PressedCorner : Corner(isChecked());
            AnimationClock? clock = WindowHost is { IsShowing: true } host ? host.Clock : null;
            if (target == _cornerTarget)
                return;
            _cornerTarget = target;
            var to = new Vector4(target, 0, 0, 0);
            if (clock is null || clock.ReducesMotion)
            {
                _clock?.Remove(this);
                _clock = null;
                _corner.SnapTo(to);
            }
            else
            {
                _corner.StartSpring(_corner.Value, to, MaterialMotion.SpatialFast);
                _clock = clock;
                clock.Add(this);
            }
            ApplyCorner();
        }

        bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
        {
            bool running = _corner.Advance(now, reduceMotion);
            ApplyCorner();
            if (!running)
                _clock = null;
            return running;
        }

        protected override void OnUnmount()
        {
            _clock?.Remove(this);
            _clock = null;
            base.OnUnmount();
        }

        protected override void OnStateSourceChanged() => Retarget();

        private float Corner(bool on) => on ? look.CheckedCorner : look.UncheckedCorner;

        private void ApplyCorner()
        {
            _visual?.CornerRadius(new CornerRadii(_corner.Value.X));
            InvalidatePaint();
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

/// <summary>The toggle button's container in each state, from ToggleButtonDefaults: the roles and corners a look names.</summary>
public static class MaterialToggleButtonStyles
{
    private static readonly Dictionary<(MaterialToggleButtonLook Look, bool Checked), Style> s_cache = [];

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
    /// The container style of a state. The corner radii morph on <see cref="MaterialMotion.SpatialFast"/>, as
    /// ToggleButton's animated shape does; the colours swap at once, as the reference's do.
    /// </summary>
    public static Style For(MaterialToggleButtonLook look, bool isChecked)
    {
        if (s_cache.TryGetValue((look, isChecked), out Style? cached))
            return cached;
        // Colours only: ToggleButton.kt hands the container colour straight to its Surface and animates the shape with
        // rememberAnimatedShape, which the target carries because a variant swap cannot animate a property.
        Style built = new Style()
            .Background(isChecked ? look.CheckedContainer : look.UncheckedContainer)
            .Foreground(isChecked ? look.CheckedContent : look.UncheckedContent)
            .Disabled(static s => s.Opacity(MaterialStateLayer.Disabled))
            .FocusVisible(static s => s.FocusVisual());
        built.Freeze();
        s_cache[(look, isChecked)] = built;
        return built;
    }

    /// <summary>The content role of a state, which the shared ripple draws its state layer and ripple in.</summary>
    public static ColorToken Content(MaterialToggleButtonLook look, bool isChecked) =>
        isChecked ? look.CheckedContent : look.UncheckedContent;
}
