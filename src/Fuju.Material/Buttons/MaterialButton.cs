using Fuju.Accessibility;
using Fuju.Theming;
using Fuju.Animation;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;

namespace Fuju.Material;

/// <summary>
/// The Material 3 Expressive common buttons: elevated, filled, filled tonal, outlined and text, in the extra small,
/// small, medium, large and extra large sizes androidx.compose.material3 1.5.0 defines, and the toggle forms of the
/// four non-text treatments.
/// </summary>
/// <remarks>
/// <para>
/// A momentary button is a clickable, focusable target at least <see cref="TouchTargetSize"/> logical pixels square,
/// holding a drawn surface of its size's height and at least its size's width, centred in it. The target space is
/// layout, so neighbouring buttons' targets never overlap and switching between a pointer and a touch changes no
/// layout. A toggle button takes the same layout but has no reference minimum width: only its content and padding size
/// it, as Compose's <c>ToggleButton</c> does. Both take no pointer tracker, so an ancestor that drags or scrolls keeps
/// the pointer.
/// </para>
/// <para>
/// Each size's height, start and end inset, vertical inset, icon size, icon gap, square corner, pressed corner, outline
/// width and type role are <see cref="MaterialButtonMetrics"/>'s table from the pinned <c>ButtonXSmallTokens.kt</c> to
/// <c>ButtonXLargeTokens.kt</c> and <c>Button.kt</c>'s content padding and type helpers. A round button is a pill at
/// rest; a square one has its size's corner. Both morph to the size's pressed corner while pressed, on Compose's
/// Default Effects spring; a toggle uses the Expressive fast spatial spring, as <c>ToggleButton.kt</c> does, and rests
/// in the opposite shape from its configured one when checked (round when square, square when round).
/// </para>
/// <para>
/// The momentary buttons follow the ambient <see cref="MaterialTheme"/>: their roles, disabled colours and label type
/// style come from the theme in effect at the node. The four toggle treatments use the checked/unchecked colour sets
/// from <c>ToggleButtonDefaults</c> and its <c>Elevated</c>, <c>FilledTonal</c> and <c>Outlined</c> counterparts (the
/// tonal toggle's disabled colours are <c>TonalButtonTokens</c>', not the momentary tonal button's), and a
/// toggle is a check box to assistive technologies with its checked state and Click action. Material has no text toggle,
/// so <see cref="Toggle"/> rejects <see cref="MaterialButtonVariant.Text"/>.
/// </para>
/// </remarks>
public static class MaterialButton
{
    internal static void SetGroupShape(Node node, Func<CornerRadii> shape)
    {
        if (node is IMaterialShapeHost host)
            host.SetMaterialShape(shape);
        else
            node.CornerRadius(shape);
    }

    internal static Node CreateSplitLeading(MaterialButtonVariant variant, string label, Action onClick,
        VectorPath? leadingIcon, MaterialButtonSize size, MaterialSplitButtonMetrics splitMetrics)
    {
        ArgumentNullException.ThrowIfNull(onClick);
        MaterialButtonMetrics metrics = MaterialButtonMetrics.For(size);
        return Build(variant, label, onClick, null, null, leadingIcon, MaterialButtonShape.Round, size, false,
            new Insets(splitMetrics.LeadingStart, metrics.VerticalInset, splitMetrics.LeadingEnd, metrics.VerticalInset),
            minimumWidthOverride: 48);
    }
    /// <summary>The drawn Small button's height at normal text scale, in logical pixels: 40.</summary>
    /// <remarks>Source: androidx.compose.material3 1.5.0, tokens/ButtonSmallTokens.kt, <c>ContainerHeight</c>.</remarks>
    public const float SmallHeight = 40;

    /// <summary>The drawn Small button's smallest width, in logical pixels: 58.</summary>
    /// <remarks>Source: androidx.compose.material3 1.5.0, ButtonDefaults.MinWidth.</remarks>
    public const float SmallMinimumWidth = 58;

    /// <summary>The Small button's start and end label inset, in logical pixels: 16.</summary>
    /// <remarks>Source: androidx.compose.material3 1.5.0, tokens/ButtonSmallTokens.kt, <c>LeadingSpace</c> and <c>TrailingSpace</c>.</remarks>
    public const float LabelInset = 16;

    /// <summary>The Small button's vertical inset above and below the label, in logical pixels: 10.</summary>
    /// <remarks>Source: androidx.compose.material3 1.5.0, ButtonDefaults.smallVerticalPadding, the non-precision-pointer value.</remarks>
    public const float LabelVerticalInset = 10;

    /// <summary>The Small button's leading icon side, in logical pixels: 20.</summary>
    /// <remarks>Source: androidx.compose.material3 1.5.0, tokens/ButtonSmallTokens.kt, <c>IconSize</c>.</remarks>
    public const float SmallIconSize = 20;

    /// <summary>The Small button's gap between a leading icon and the label, in logical pixels: 8.</summary>
    /// <remarks>Source: androidx.compose.material3 1.5.0, tokens/ButtonSmallTokens.kt, <c>IconLabelSpace</c>.</remarks>
    public const float IconLabelGap = 8;

    /// <summary>The corner radius of the Small button's round/square shapes while pressed, in logical pixels: 8.</summary>
    /// <remarks>Source: androidx.compose.material3 1.5.0, tokens/ButtonSmallTokens.kt, <c>PressedContainerShape</c>.</remarks>
    public const float PressedCornerRadius = 8;

    /// <summary>The Small button's square shape corner radius at rest, in logical pixels: 12.</summary>
    /// <remarks>Source: androidx.compose.material3 1.5.0, tokens/ButtonSmallTokens.kt, <c>ContainerShapeSquare</c>.</remarks>
    public const float SquareCornerRadius = 12;

    /// <summary>
    /// Material's recommended pointer target, in logical pixels: 44. The button's target is
    /// <see cref="TouchTargetSize"/> square because Fuju has one hit area for every input, which meets this minimum.
    /// </summary>
    /// <remarks>Source: m3.material.io, "Designing structure", target sizes: 44 for a precision pointer, 48 for touch.</remarks>
    public const float PointerTargetSize = 44;

    /// <summary>
    /// The button's target side in layout, in logical pixels: 48. It is the drawn surface's height or width when that
    /// is larger, and it does not change with the input in use, so a row never reflows. The extra small and small
    /// buttons use it to reach the 48-pixel accessible target the Material specification requires for their size.
    /// </summary>
    /// <remarks>Source: androidx.compose.material3 1.5.0, InteractiveComponentSize.kt (<c>minimumInteractiveComponentSize</c>); m3.material.io target sizes.</remarks>
    public const float TouchTargetSize = 48;

    /// <summary>An elevated button: a surface-container-low fill, primary content and a level-1 shadow.</summary>
    /// <param name="label">The visible label, also the accessible name.</param>
    /// <param name="onClick">Called when the button is clicked or invoked.</param>
    /// <param name="leadingIcon">An optional icon drawn before the label.</param>
    /// <param name="shape">The shape at rest: round (a pill) by default.</param>
    /// <param name="size">The button size: Small by default.</param>
    /// <returns>The button's root node; chain modifiers such as <c>.Enabled(false)</c> on it.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="label"/> or <paramref name="onClick"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="size"/> is not one of its values.</exception>
    /// <remarks><inheritdoc cref="Create" path="/remarks"/></remarks>
    internal static Node Elevated(
        string label, Action onClick,
        VectorPath? leadingIcon = null,
        MaterialButtonShape shape = MaterialButtonShape.Round,
        MaterialButtonSize size = MaterialButtonSize.Small) =>
        Create(MaterialButtonVariant.Elevated, label, onClick, leadingIcon, shape, size);

    /// <summary>A filled button: the primary fill with on-primary content.</summary>
    /// <inheritdoc cref="Elevated(string, Action, VectorPath?, MaterialButtonShape, MaterialButtonSize)"/>
    internal static Node Filled(
        string label, Action onClick,
        VectorPath? leadingIcon = null,
        MaterialButtonShape shape = MaterialButtonShape.Round,
        MaterialButtonSize size = MaterialButtonSize.Small) =>
        Create(MaterialButtonVariant.Filled, label, onClick, leadingIcon, shape, size);

    /// <summary>A filled tonal button: the secondary-container fill with on-secondary-container content.</summary>
    /// <inheritdoc cref="Elevated(string, Action, VectorPath?, MaterialButtonShape, MaterialButtonSize)"/>
    internal static Node FilledTonal(
        string label, Action onClick,
        VectorPath? leadingIcon = null,
        MaterialButtonShape shape = MaterialButtonShape.Round,
        MaterialButtonSize size = MaterialButtonSize.Small) =>
        Create(MaterialButtonVariant.FilledTonal, label, onClick, leadingIcon, shape, size);

    /// <summary>An outlined button: a transparent fill, an outline-variant stroke and on-surface-variant content.</summary>
    /// <inheritdoc cref="Elevated(string, Action, VectorPath?, MaterialButtonShape, MaterialButtonSize)"/>
    internal static Node Outlined(
        string label, Action onClick,
        VectorPath? leadingIcon = null,
        MaterialButtonShape shape = MaterialButtonShape.Round,
        MaterialButtonSize size = MaterialButtonSize.Small) =>
        Create(MaterialButtonVariant.Outlined, label, onClick, leadingIcon, shape, size);

    /// <summary>A text button: transparent, borderless, with primary content.</summary>
    /// <inheritdoc cref="Elevated(string, Action, VectorPath?, MaterialButtonShape, MaterialButtonSize)"/>
    internal static Node Text(
        string label, Action onClick,
        VectorPath? leadingIcon = null,
        MaterialButtonShape shape = MaterialButtonShape.Round,
        MaterialButtonSize size = MaterialButtonSize.Small) =>
        Create(MaterialButtonVariant.Text, label, onClick, leadingIcon, shape, size);

    /// <summary>An elevated toggle button: surface-container-low/primary unchecked, primary/on-primary checked.</summary>
    /// <param name="label">The visible label, also the accessible name.</param>
    /// <param name="isChecked">Reads the checked state; the control tracks it.</param>
    /// <param name="onCheckedChange">Writes the new checked state, usually to the state it was read from.</param>
    /// <param name="leadingIcon">An optional icon drawn before the label.</param>
    /// <param name="shape">The unselected shape: the selected shape is the other one.</param>
    /// <param name="size">The button size: Small by default.</param>
    /// <returns>The button's root node.</returns>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="size"/> is not one of its values.</exception>
    /// <remarks><inheritdoc cref="Toggle" path="/remarks"/></remarks>
    internal static Node ElevatedToggle(
        string label, Func<bool> isChecked, Action<bool> onCheckedChange,
        VectorPath? leadingIcon = null,
        MaterialButtonShape shape = MaterialButtonShape.Round,
        MaterialButtonSize size = MaterialButtonSize.Small) =>
        Toggle(MaterialButtonVariant.Elevated, label, isChecked, onCheckedChange, leadingIcon, shape, size);

    /// <summary>A filled toggle button: surface-container/on-surface-variant unchecked, primary/on-primary checked.</summary>
    /// <inheritdoc cref="ElevatedToggle(string, Func{bool}, Action{bool}, VectorPath?, MaterialButtonShape, MaterialButtonSize)"/>
    internal static Node FilledToggle(
        string label, Func<bool> isChecked, Action<bool> onCheckedChange,
        VectorPath? leadingIcon = null,
        MaterialButtonShape shape = MaterialButtonShape.Round,
        MaterialButtonSize size = MaterialButtonSize.Small) =>
        Toggle(MaterialButtonVariant.Filled, label, isChecked, onCheckedChange, leadingIcon, shape, size);

    /// <summary>A filled tonal toggle button: secondary-container unchecked, secondary/on-secondary checked.</summary>
    /// <inheritdoc cref="ElevatedToggle(string, Func{bool}, Action{bool}, VectorPath?, MaterialButtonShape, MaterialButtonSize)"/>
    internal static Node FilledTonalToggle(
        string label, Func<bool> isChecked, Action<bool> onCheckedChange,
        VectorPath? leadingIcon = null,
        MaterialButtonShape shape = MaterialButtonShape.Round,
        MaterialButtonSize size = MaterialButtonSize.Small) =>
        Toggle(MaterialButtonVariant.FilledTonal, label, isChecked, onCheckedChange, leadingIcon, shape, size);

    /// <summary>
    /// An outlined toggle button: transparent/on-surface-variant with an outline unchecked, inverse-surface/
    /// inverse-on-surface without one checked.
    /// </summary>
    /// <inheritdoc cref="ElevatedToggle(string, Func{bool}, Action{bool}, VectorPath?, MaterialButtonShape, MaterialButtonSize)"/>
    internal static Node OutlinedToggle(
        string label, Func<bool> isChecked, Action<bool> onCheckedChange,
        VectorPath? leadingIcon = null,
        MaterialButtonShape shape = MaterialButtonShape.Round,
        MaterialButtonSize size = MaterialButtonSize.Small) =>
        Toggle(MaterialButtonVariant.Outlined, label, isChecked, onCheckedChange, leadingIcon, shape, size);

    /// <summary>Creates one of the five momentary treatments; the named factories are the usual way.</summary>
    /// <param name="variant">The treatment.</param>
    /// <param name="label">The visible label, also the accessible name.</param>
    /// <param name="onClick">Called when the button is clicked or invoked.</param>
    /// <param name="leadingIcon">An optional icon drawn before the label.</param>
    /// <param name="shape">The shape at rest.</param>
    /// <param name="size">The button size.</param>
    /// <returns>The button's root node; chain modifiers such as <c>.Enabled(false)</c> on it.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="label"/> or <paramref name="onClick"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="variant"/> or <paramref name="size"/> is not one of its values.</exception>
    /// <remarks>
    /// The label and the optional icon are drawn at the material's content colour; pressing, hovering, keyboard focus
    /// and the pointer's release outside are handled by <c>.Clickable</c> and the button's observation of its own
    /// interaction state, so <c>Enter</c> and <c>Space</c> click as they do on any Fuju button. The button takes no
    /// pointer tracker, so an ancestor that drags or scrolls keeps the pointer. It is a button to assistive
    /// technologies, named by its label, and its Invoke action runs <paramref name="onClick"/>.
    /// </remarks>
    internal static Node Create(
        MaterialButtonVariant variant,
        string label,
        Action onClick,
        VectorPath? leadingIcon = null,
        MaterialButtonShape shape = MaterialButtonShape.Round,
        MaterialButtonSize size = MaterialButtonSize.Small)
    {
        ArgumentNullException.ThrowIfNull(onClick);
        return Build(variant, label, onClick, null, null, leadingIcon, shape, size, toggle: false);
    }

    /// <summary>Creates one of the four toggle treatments; the named factories are the usual way.</summary>
    /// <param name="variant">The treatment. <see cref="MaterialButtonVariant.Text"/> has no toggle form.</param>
    /// <param name="label">The visible label, also the accessible name.</param>
    /// <param name="isChecked">Reads the checked state; the control tracks it.</param>
    /// <param name="onCheckedChange">Writes the new checked state, usually to the state it was read from.</param>
    /// <param name="leadingIcon">An optional icon drawn before the label.</param>
    /// <param name="shape">The unselected shape: the selected shape is the other one.</param>
    /// <param name="size">The button size.</param>
    /// <returns>The button's root node.</returns>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="variant"/> is <see cref="MaterialButtonVariant.Text"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="variant"/> or <paramref name="size"/> is not one of its values.</exception>
    /// <remarks>
    /// The button is a check box to assistive technologies: its role is <see cref="SemanticRole.CheckBox"/>, it exposes
    /// its checked state, and its Click action toggles it. <c>Space</c> and <c>Enter</c> toggle it, as
    /// <c>.Clickable</c> activates any button. Its container and content swap between the checked and unchecked colour
    /// sets, its shape rests in the opposite form while checked, its outlined form's border animates away, and its
    /// elevation follows the same state transitions as the momentary button. The button takes no pointer tracker.
    /// </remarks>
    internal static Node Toggle(
        MaterialButtonVariant variant,
        string label,
        Func<bool> isChecked,
        Action<bool> onCheckedChange,
        VectorPath? leadingIcon = null,
        MaterialButtonShape shape = MaterialButtonShape.Round,
        MaterialButtonSize size = MaterialButtonSize.Small)
    {
        ArgumentNullException.ThrowIfNull(isChecked);
        ArgumentNullException.ThrowIfNull(onCheckedChange);
        if (variant == MaterialButtonVariant.Text)
            throw new ArgumentException("Material has no text toggle button.", nameof(variant));
        return Build(variant, label, null, isChecked, onCheckedChange, leadingIcon, shape, size, toggle: true);
    }

    // Ours: keep the button target and its focus when a label changes.
    internal static Node CreateBound(MaterialButtonVariant variant, Func<string> label, Action onClick,
        VectorPath? leadingIcon = null, MaterialButtonShape shape = MaterialButtonShape.Round,
        MaterialButtonSize size = MaterialButtonSize.Small)
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(onClick);
        return Build(variant, null, onClick, null, null, leadingIcon, shape, size, toggle: false, readLabel: label);
    }

    private static Node Build(
        MaterialButtonVariant variant,
        string? label,
        Action? onClick,
        Func<bool>? isChecked,
        Action<bool>? onCheckedChange,
        VectorPath? leadingIcon,
        MaterialButtonShape shape,
        MaterialButtonSize size,
        bool toggle,
        Insets? customContentPadding = null,
        float? minimumWidthOverride = null,
        Func<string>? readLabel = null)
    {
        if (readLabel is null)
            ArgumentNullException.ThrowIfNull(label);
        if ((uint)variant > (uint)MaterialButtonVariant.Text)
            throw new ArgumentOutOfRangeException(nameof(variant));
        if ((uint)shape > (uint)MaterialButtonShape.Square)
            throw new ArgumentOutOfRangeException(nameof(shape));
        if ((uint)size > (uint)MaterialButtonSize.XLarge)
            throw new ArgumentOutOfRangeException(nameof(size));

        MaterialButtonMetrics metrics = MaterialButtonMetrics.For(size);
        bool initialChecked = toggle && isChecked!();
        var radii = Animated.Create(new CornerRadii(metrics.Height / 2));
        var morph = new ButtonMorph(radii, metrics, shape, toggle, initialChecked);
        morph.Layout(new Size(metrics.Height, metrics.Height));
        float minimumWidth = toggle ? 0 : minimumWidthOverride ?? MaterialButtonMetrics.ButtonMinimumWidth;
        TextNode text = readLabel is null ? UI.Text(label!) : UI.Text(readLabel);
        Node content = new ButtonContent(text, leadingIcon, metrics)
            .Padding(customContentPadding ?? new Insets(metrics.HorizontalInset, metrics.VerticalInset))
            .MinHeight(metrics.Height)
            .Disabled(static s => s.Opacity(MaterialStateLayer.Disabled));
        if (minimumWidth > 0)
            content.MinWidth(minimumWidth);

        var shapeProvider = new Signal<Func<CornerRadii>?>(null);
        var ripple = new MaterialRipple(MaterialButtonStyles.Content(variant, toggle, initialChecked))
        {
            Shape = () => shapeProvider.Value is { } external ? external() : radii.Value,
            ContentColorSource = toggle ? () => MaterialButtonStyles.Content(variant, true, isChecked!()) : null,
            DisabledFill = MaterialButtonStyles.DisabledFill(variant, toggle),
            DisabledFillOpacity = MaterialButtonStyles.DisabledFillOpacity(variant, toggle),
        };

        var target = new MaterialButtonTarget(shapeProvider);
        morph.Owner = target;
        Node wrapped = ripple.Wrap(content, target);
        Node visual = toggle
            ? wrapped.Style(() =>
            {
                bool check = isChecked!();
                morph.SetChecked(check);
                return MaterialButtonStyles.For(variant, size, true, check);
            })
            : wrapped.Style(MaterialButtonStyles.For(variant, size, false, false));
        visual.CornerRadius(() => shapeProvider.Value is { } external ? external() : radii.Value);
        target.SetVisual(visual);

        var behaviour = new ButtonBehaviour(target, visual, ripple, morph, toggle, isChecked, onCheckedChange);
        behaviour.Attach(onClick!);
        return target;
    }

    // Source: Button.kt, Button's Row centres its content and gives the label the
    // remaining width after its padding, icon and gap. Text.kt, Text has softWrap = true.
    // Ours: centre the lines in a label that wraps, keeping the whole block clickable.
    private sealed class ButtonContent : Layout
    {
        private readonly float _gap;

        public ButtonContent(TextNode text, VectorPath? icon, MaterialButtonMetrics metrics)
        {
            if (icon is not null)
            {
                AddChild(UI.Icon(icon).Width(metrics.IconSize).Height(metrics.IconSize));
                _gap = metrics.IconGap;
            }
            AddChild(text.TextStyle(metrics.TextStyle).Wrap().TextAlign(TextAlignment.Center));
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            int label = children.Count - 1;
            Size icon = label == 0 ? default :
                children[0].Measure(new Constraints(0, constraints.MaxWidth, 0, constraints.MaxHeight));
            float inset = icon.Width + children.Grid.Round(_gap);
            Size text = children[label].Measure(new Constraints(0, Math.Max(0, constraints.MaxWidth - inset),
                0, constraints.MaxHeight));
            float width = inset + text.Width;
            Size size = constraints.Constrain(new Size(width, Math.Max(text.Height, icon.Height)));
            float left = (size.Width - width) / 2;
            if (label != 0)
                children[0].Place(left, (size.Height - icon.Height) / 2);
            children[label].Place(left + inset, (size.Height - text.Height) / 2);
            return size;
        }
    }

    /// <summary>
    /// The button's clickable, focusable target: the drawn surface centred in a square at least
    /// <see cref="TouchTargetSize"/> on each side.
    /// </summary>
    private sealed class MaterialButtonTarget : Layout, IMaterialShapeHost, IMaterialSplitButtonTarget, IMaterialMinimumInteractiveTarget
    {
        private readonly Signal<Func<CornerRadii>?> _shapeProvider;
        private Node? _visual;
        Node? IMaterialMinimumInteractiveTarget.MinimumInteractiveVisual => _visual;
        public bool HasExternallyControlledShape { get; private set; }

        public MaterialButtonTarget(Signal<Func<CornerRadii>?> shapeProvider) => _shapeProvider = shapeProvider;

        /// <summary>Called after the drawn surface is measured, to keep the rest radius in step with its height.</summary>
        public Action<Size>? VisualMeasured { get; set; }

        public void SetVisual(Node visual)
        {
            _visual = visual;
            AddChild(visual);
        }

        void IMaterialSplitButtonTarget.UseSplitButtonTargetConstraints() => _splitButtonTarget = true;
        private bool _splitButtonTarget;

        public void SetMaterialShape(Func<CornerRadii> shape)
        {
            HasExternallyControlledShape = true;
            _shapeProvider.Value = shape;
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            Size visual = default;
            bool found = false;
            for (int i = 0; i < children.Count; i++)
            {
                LayoutChild child = children[i];
                if (ReferenceEquals(child.Node, _visual))
                {
                    visual = child.Measure(_splitButtonTarget ?
                        new Constraints(0, constraints.MaxWidth, 0, constraints.MaxHeight) : constraints);
                    found = true;
                }
            }

            Size size = constraints.Constrain(new Size(
                MathF.Max(visual.Width, TouchTargetSize),
                MathF.Max(visual.Height, TouchTargetSize)));
            for (int i = 0; i < children.Count; i++)
            {
                LayoutChild child = children[i];
                if (ReferenceEquals(child.Node, _visual))
                    child.Place((size.Width - visual.Width) / 2, (size.Height - visual.Height) / 2);
            }

            if (found)
                VisualMeasured?.Invoke(visual);
            return size;
        }
    }

    /// <summary>The shape morph of one button: pressed, checked and rest radii on one animated value.</summary>
    private sealed class ButtonMorph(Animated<CornerRadii> radii, MaterialButtonMetrics metrics, MaterialButtonShape shape, bool toggle, bool isChecked)
    {
        private readonly ThemeToken<Spring> _spring = toggle ? MaterialMotionTokens.SpatialFast : MaterialMotionTokens.EffectsDefault;

        private float _width = metrics.Height;
        private float _height = metrics.Height;
        private bool _pressed;
        private bool _checked = isChecked;

        /// <summary>The node whose theme the springs come from.</summary>
        public Node? Owner { get; set; }

        public void SetChecked(bool isCheckedNow)
        {
            if (isCheckedNow == _checked)
                return;
            _checked = isCheckedNow;
            if (!_pressed)
                radii.AnimateTo(Rest(_width, _height), _spring.At(Owner));
        }

        public void Layout(Size size)
        {
            _width = size.Width;
            _height = size.Height;
            if (_pressed || radii.IsRunning)
                return;
            radii.SnapTo(Rest(_width, _height));
        }

        public void Press()
        {
            if (_pressed)
                return;
            _pressed = true;
            radii.AnimateTo(new CornerRadii(metrics.PressedCorner), _spring.At(Owner));
        }

        public void Release()
        {
            if (!_pressed)
                return;
            _pressed = false;
            radii.AnimateTo(Rest(_width, _height), _spring.At(Owner));
        }

        private CornerRadii Rest(float width, float height)
        {
            bool square = (shape == MaterialButtonShape.Square) ^ (toggle && _checked);
            return square ? new CornerRadii(metrics.SquareCorner) : new CornerRadii(MathF.Min(width, height) / 2);
        }
    }

    /// <summary>The press observation, morph and ripple of one button, momentary or toggle.</summary>
    private sealed class ButtonBehaviour(
        MaterialButtonTarget root,
        Node visual,
        MaterialRipple ripple,
        ButtonMorph morph,
        bool toggle,
        Func<bool>? isChecked,
        Action<bool>? onCheckedChange)
    {
        private bool _pressed;
        private bool _keyboardPress;
        private Point _pointerOrigin;
        private bool _hasPointerOrigin;

        public void Attach(Action onClick)
        {
            root.VisualMeasured = OnVisualMeasured;
            // Source: Ours. Desktop pointer affordance; Material's touch guidance has no cursor concept.
            root.Cursor(CursorShape.PointingHand);
            if (toggle)
            {
                root.Clickable(() => onCheckedChange!(!isChecked!()));
                root.Semantics(s => s
                    .Role(SemanticRole.CheckBox)
                    .Toggled(isChecked!())
                    .Actions(SemanticActions.Click));
            }
            else
            {
                root.Clickable(onClick);
            }

            root.OnPointerPressed(OnPointerPressed);
            root.OnKeyDown(OnKeyDown);
            root.OnKeyUp(OnKeyUp);
            root.AddInteractionFollower(new ButtonStateObserver(this));
            OnInteractionStateChanged();
        }

        private void OnVisualMeasured(Size size) => morph.Layout(size);

        private void OnPointerPressed(PointerEventArgs e)
        {
            if (e.Handled || e.Button != PointerButton.Primary)
                return;
            _pointerOrigin = new Point(e.Position.X - visual.Bounds.X, e.Position.Y - visual.Bounds.Y);
            _hasPointerOrigin = true;
        }

        private void OnKeyDown(KeyEventArgs e)
        {
            if (e.Handled || e.IsRepeat || e.Target != root)
                return;
            if ((e.Modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) != 0)
                return;
            if (e.Key == Key.Space || e.Key == Key.Enter)
                _keyboardPress = true;
        }

        private void OnKeyUp(KeyEventArgs e)
        {
            if (e.Target == root && (e.Key == Key.Space || e.Key == Key.Enter))
                _keyboardPress = false;
        }

        private void OnInteractionStateChanged()
        {
            // The pointer press and the keyboard press both set IsPressed, and every way a press ends clears it: a
            // release inside or outside, a platform cancel, a disabled node, and a keyboard or window focus loss that
            // releases a held key. No pointer tracker is taken from an ancestor that drags or scrolls.
            bool pressed = IsEffectivelyEnabled() && root.IsPressed;
            if (pressed == _pressed)
                return;

            if (pressed)
            {
                _pressed = true;
                if (!root.HasExternallyControlledShape)
                {
                    morph.Press();
                }
                bool keyboard = _keyboardPress;
                _keyboardPress = false;
                Point origin = !keyboard && _hasPointerOrigin
                    ? _pointerOrigin
                    : new Point(visual.Bounds.Width / 2, visual.Bounds.Height / 2);
                _hasPointerOrigin = false;
                ripple.Press(origin);
            }
            else
            {
                _pressed = false;
                _keyboardPress = false;
                _hasPointerOrigin = false;
                if (!root.HasExternallyControlledShape)
                {
                    morph.Release();
                }
                ripple.Release();
            }
        }

        private sealed class ButtonStateObserver(ButtonBehaviour owner) : Node
        {
            protected override void OnStateSourceChanged() => owner.OnInteractionStateChanged();
        }

        private bool IsEffectivelyEnabled()
        {
            for (Node? node = root; node is not null; node = node.Parent)
            {
                if (!node.IsEnabled)
                    return false;
            }

            return true;
        }
    }
}
