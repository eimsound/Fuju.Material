using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>Material 3 Expressive icon-only button treatments.</summary>
/// <remarks>
/// Official treatments and state colors follow Material icon button specs and AndroidX Compose Material 3 1.5.0
/// IconButton.kt and IconButtonDefaults.kt at revision 919e948eaa351c590e7e6fc89d4014fad7a6e78c. The size and
/// inset values are transcribed from the five IconButton size token files. The desktop target is at least 48 logical
/// pixels square for every input modality; visual size is the selected Expressive size. Use the accessible name to
/// describe the icon's action. A momentary standard or outlined button takes the content colour it inherits (the
/// <c>Foreground</c> of the nearest ancestor that sets one), for its icon, outline and ripple, as
/// IconButtonDefaults.iconButtonColors and outlinedIconButtonBorder take LocalContentColor; the toggles use the
/// Vibrant sets, which are the defaults of the toggle overloads that take shapes.
/// </remarks>
public static class MaterialIconButton
{
    internal static void SetGroupShape(Node node, Func<CornerRadii> shape)
    {
        if (node is IMaterialShapeHost host)
            host.SetMaterialShape(shape);
        else
            node.CornerRadius(shape);
    }

    /// <summary>
    /// Builds a split button's trailing part: a momentary button in its treatment's colours that shows its checked
    /// (expanded) state as a layer of its content colour, not as a toggle's colour set.
    /// </summary>
    /// <remarks>
    /// Source: SplitButton.kt, SplitButtonDefaults.TrailingButton(checked, ...) and its Tonal, Outlined and Elevated
    /// counterparts: <c>colors</c>, <c>elevation</c> and <c>border</c> are the momentary button's
    /// (<c>ButtonDefaults.buttonColors()</c>, <c>buttonElevation()</c>, <c>outlinedButtonBorder(enabled)</c>, ...) whether
    /// checked or not, and its semantics are <c>role = Role.Button</c> over the toggleable state.
    /// </remarks>
    internal static Node CreateSplitTrailing(MaterialButtonVariant variant, string name, VectorPath icon, Action onClick,
        Func<bool>? isChecked, bool exposesToggleState, MaterialButtonSize size, MaterialSplitButtonMetrics tokens)
    {
        ArgumentNullException.ThrowIfNull(icon);
        ArgumentNullException.ThrowIfNull(onClick);
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("An accessible name is required for a split button's trailing action.", nameof(name));
        var iconButtonSize = (MaterialIconButtonSize)size;
        Validate(variant, iconButtonSize, MaterialIconButtonShape.Round, MaterialIconButtonWidth.Uniform, allowElevated: true);
        MaterialIconButtonMetrics metrics = MaterialIconButtonMetrics.For(iconButtonSize);
        var radii = Animated.Create(new CornerRadii(tokens.Height / 2));
        var morph = new IconButtonMorph(radii, metrics, MaterialIconButtonShape.Round, false, false);
        var shapeProvider = new Signal<Func<CornerRadii>?>(null);
        Func<CornerRadii> shape = () => shapeProvider.Value is { } external ? external() : radii.Value;
        var target = new IconButtonTarget(shapeProvider);
        morph.Owner = target;
        var ripple = new MaterialRipple(MaterialButtonStyles.Content(variant, false, false))
        {
            Shape = shape,
            DisabledFill = MaterialButtonStyles.DisabledFill(variant, false),
            DisabledFillOpacity = MaterialButtonStyles.DisabledFillOpacity(variant, false),
        };
        Node content = new SplitTrailingContent(UI.Icon(icon), tokens, shape, isChecked)
            .Disabled(static s => s.Opacity(MaterialStateLayer.Disabled));
        // The momentary button's style: its colour pair, its outlined border and its elevation per state, as the
        // leading part has them, so the two halves of one split button agree.
        Node visual = ripple.Wrap(content, target).Style(MaterialButtonStyles.For(variant, size, false, false));
        visual.InteractionStateFrom(target);
        visual.CornerRadius(shape);
        target.SetVisual(visual);
        var behaviour = new IconButtonBehaviour(target, visual, ripple, morph, false, null, null);
        behaviour.Attach(name, onClick);
        if (exposesToggleState && isChecked is not null)
        {
            // Source: SplitButton.kt, TrailingButton: a toggleable Surface with `semantics { role = Role.Button }`.
            target.Semantics(s => s.Role(SemanticRole.Button).Toggled(isChecked()).Actions(SemanticActions.Click));
        }
        return target;
    }

    /// <summary>
    /// The trailing part's content: its icon, moved towards the side whose corners are smaller, under the checked layer.
    /// </summary>
    private sealed class SplitTrailingContent : Layout
    {
        // Source: HorizontalCenterOptically.kt, CenterOpticallyCoefficient.
        private const float CenterOpticallyCoefficient = 0.11f;
        private readonly MaterialSplitButtonMetrics _tokens;
        private readonly Func<CornerRadii> _shape;

        internal SplitTrailingContent(Node icon, MaterialSplitButtonMetrics tokens, Func<CornerRadii> shape, Func<bool>? isChecked)
        {
            _tokens = tokens;
            _shape = shape;
            AddChild(icon);
            if (isChecked is not null)
            {
                // Source: SplitButton.kt, TrailingButton: while checked, `drawOutline(shape, color = contentColor,
                // alpha = TrailingButtonStateLayerAlpha)` over the content; that alpha is
                // StateTokens.PressedStateLayerOpacity. The canvas reads the content colour it inherits, which is the
                // disabled one while disabled, as `colors.contentColor(enabled)` is.
                AddChild(UI.Canvas(canvas =>
                {
                    Size size = canvas.Size;
                    if (!isChecked() || !(size.Width > 0) || !(size.Height > 0))
                        return;
                    CornerRadii radii = _shape();
                    float limit = MathF.Min(size.Width, size.Height) / 2;
                    canvas.FillRoundedRect(new Rect(0, 0, size.Width, size.Height),
                        new CornerRadii(MathF.Min(radii.TopLeft, limit), MathF.Min(radii.TopRight, limit),
                            MathF.Min(radii.BottomRight, limit), MathF.Min(radii.BottomLeft, limit)),
                        MaterialStateLayer.Over(canvas.Foreground, MaterialStateLayer.Pressed));
                }).AccessibilityHidden());
            }
            // The correction follows the shape as it morphs between its rest, pressed and checked corners.
            Binding<CornerRadii>.Start(this, shape, static (node, _) => ((SplitTrailingContent)node).InvalidateOwnLayout());
        }

        // Source: HorizontalCenterOptically.kt, Modifier.horizontalCenterOptically(CornerBasedShape, ...):
        // CenterOpticallyCoefficient * (avgStart - avgEnd), kept within the content padding, as TrailingButton passes
        // its start and end padding for maxStartOffset and maxEndOffset.
        private float Correction(Size size)
        {
            CornerRadii radii = _shape();
            float limit = MathF.Min(size.Width, size.Height) / 2;
            float left = (MathF.Min(radii.TopLeft, limit) + MathF.Min(radii.BottomLeft, limit)) / 2;
            float right = (MathF.Min(radii.TopRight, limit) + MathF.Min(radii.BottomRight, limit)) / 2;
            bool rtl = IsRightToLeft;
            float correction = CenterOpticallyCoefficient * ((rtl ? right : left) - (rtl ? left : right));
            return Math.Clamp(correction, -_tokens.TrailingStart, _tokens.TrailingEnd);
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            // Each child is measured once: the icon at its token size, the checked layer at the content's size.
            Size size = constraints.Constrain(new Size(_tokens.TrailingWidth, _tokens.Height));
            Size icon = children[0].Measure(Constraints.Tight(new Size(_tokens.TrailingIcon, _tokens.TrailingIcon)));
            // LayoutChild.Place takes start-relative coordinates, as placeRelative does.
            children[0].Place(((size.Width - icon.Width) / 2) + Correction(size), (size.Height - icon.Height) / 2);
            if (children.Count > 1)
            {
                children[1].Measure(Constraints.Tight(size));
                children[1].Place(0, 0);
            }

            return size;
        }
    }

    /// <summary>An icon whose name follows the language at the button.</summary>
    internal static Node Standard(Func<string> name, VectorPath icon, Action onClick) =>
        Standard(Reactive.Untracked(name), icon, onClick).AccessibleName(name);

    /// <summary>A standard, transparent icon button.</summary>
    internal static Node Standard(
        string name, VectorPath icon, Action onClick,
        MaterialIconButtonSize size = MaterialIconButtonSize.Small,
        MaterialIconButtonShape shape = MaterialIconButtonShape.Round,
        MaterialIconButtonWidth width = MaterialIconButtonWidth.Uniform) =>
        Create(MaterialButtonVariant.Text, name, icon, onClick, size, shape, width);

    /// <summary>A filled icon button.</summary>
    internal static Node Filled(
        string name, VectorPath icon, Action onClick,
        MaterialIconButtonSize size = MaterialIconButtonSize.Small,
        MaterialIconButtonShape shape = MaterialIconButtonShape.Round,
        MaterialIconButtonWidth width = MaterialIconButtonWidth.Uniform) =>
        Create(MaterialButtonVariant.Filled, name, icon, onClick, size, shape, width);

    /// <summary>A filled tonal icon button.</summary>
    internal static Node FilledTonal(
        string name, VectorPath icon, Action onClick,
        MaterialIconButtonSize size = MaterialIconButtonSize.Small,
        MaterialIconButtonShape shape = MaterialIconButtonShape.Round,
        MaterialIconButtonWidth width = MaterialIconButtonWidth.Uniform) =>
        Create(MaterialButtonVariant.FilledTonal, name, icon, onClick, size, shape, width);

    /// <summary>An outlined icon button.</summary>
    internal static Node Outlined(
        string name, VectorPath icon, Action onClick,
        MaterialIconButtonSize size = MaterialIconButtonSize.Small,
        MaterialIconButtonShape shape = MaterialIconButtonShape.Round,
        MaterialIconButtonWidth width = MaterialIconButtonWidth.Uniform) =>
        Create(MaterialButtonVariant.Outlined, name, icon, onClick, size, shape, width);

    /// <summary>A standard icon toggle button.</summary>
    internal static Node StandardToggle(
        string name, VectorPath icon, Func<bool> isChecked, Action<bool> onCheckedChange,
        MaterialIconButtonSize size = MaterialIconButtonSize.Small,
        MaterialIconButtonShape shape = MaterialIconButtonShape.Round,
        MaterialIconButtonWidth width = MaterialIconButtonWidth.Uniform) =>
        Toggle(MaterialButtonVariant.Text, name, icon, isChecked, onCheckedChange, size, shape, width);

    /// <summary>A filled icon toggle button.</summary>
    internal static Node FilledToggle(
        string name, VectorPath icon, Func<bool> isChecked, Action<bool> onCheckedChange,
        MaterialIconButtonSize size = MaterialIconButtonSize.Small,
        MaterialIconButtonShape shape = MaterialIconButtonShape.Round,
        MaterialIconButtonWidth width = MaterialIconButtonWidth.Uniform) =>
        Toggle(MaterialButtonVariant.Filled, name, icon, isChecked, onCheckedChange, size, shape, width);

    /// <summary>A filled tonal icon toggle button.</summary>
    internal static Node FilledTonalToggle(
        string name, VectorPath icon, Func<bool> isChecked, Action<bool> onCheckedChange,
        MaterialIconButtonSize size = MaterialIconButtonSize.Small,
        MaterialIconButtonShape shape = MaterialIconButtonShape.Round,
        MaterialIconButtonWidth width = MaterialIconButtonWidth.Uniform) =>
        Toggle(MaterialButtonVariant.FilledTonal, name, icon, isChecked, onCheckedChange, size, shape, width);

    /// <summary>An outlined icon toggle button.</summary>
    internal static Node OutlinedToggle(
        string name, VectorPath icon, Func<bool> isChecked, Action<bool> onCheckedChange,
        MaterialIconButtonSize size = MaterialIconButtonSize.Small,
        MaterialIconButtonShape shape = MaterialIconButtonShape.Round,
        MaterialIconButtonWidth width = MaterialIconButtonWidth.Uniform) =>
        Toggle(MaterialButtonVariant.Outlined, name, icon, isChecked, onCheckedChange, size, shape, width);

    /// <summary>Creates a momentary treatment; use the named factories for the usual variants.</summary>
    internal static Node Create(
        MaterialButtonVariant variant, string name, VectorPath icon, Action onClick,
        MaterialIconButtonSize size = MaterialIconButtonSize.Small,
        MaterialIconButtonShape shape = MaterialIconButtonShape.Round,
        MaterialIconButtonWidth width = MaterialIconButtonWidth.Uniform)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("An accessible name is required for an icon button.", nameof(name));
        }
        ArgumentNullException.ThrowIfNull(icon);
        ArgumentNullException.ThrowIfNull(onClick);
        Validate(variant, size, shape, width);
        return Build(variant, name, icon, size, shape, width, false, false, onClick, null, null);
    }

    /// <summary>Creates a toggle treatment; its accessible name describes its action.</summary>
    internal static Node Toggle(
        MaterialButtonVariant variant, string name, VectorPath icon,
        Func<bool> isChecked, Action<bool> onCheckedChange,
        MaterialIconButtonSize size = MaterialIconButtonSize.Small,
        MaterialIconButtonShape shape = MaterialIconButtonShape.Round,
        MaterialIconButtonWidth width = MaterialIconButtonWidth.Uniform)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("An accessible name is required for an icon button.", nameof(name));
        }
        ArgumentNullException.ThrowIfNull(icon);
        ArgumentNullException.ThrowIfNull(isChecked);
        ArgumentNullException.ThrowIfNull(onCheckedChange);
        Validate(variant, size, shape, width);
        return Build(variant, name, icon, size, shape, width, true, isChecked(), null, isChecked, onCheckedChange);
    }

    private static Node Build(
        MaterialButtonVariant variant, string name, VectorPath icon,
        MaterialIconButtonSize size, MaterialIconButtonShape shape, MaterialIconButtonWidth width,
        bool toggle, bool initial, Action? onClick, Func<bool>? read, Action<bool>? write)
    {
        MaterialIconButtonMetrics metrics = MaterialIconButtonMetrics.For(size);
        float inset = width switch
        {
            MaterialIconButtonWidth.Narrow => metrics.NarrowInset,
            MaterialIconButtonWidth.Wide => metrics.WideInset,
            _ => metrics.StandardInset,
        };
        float visualWidth = metrics.Icon + inset * 2;
        var radii = Animated.Create(new CornerRadii(metrics.Height / 2));
        var morph = new IconButtonMorph(radii, metrics, shape, toggle, initial);
        ColorToken contentColor = MaterialIconButtonStyles.Content(variant, toggle, initial);
        var shapeProvider = new Signal<Func<CornerRadii>?>(null);
        Func<CornerRadii> liveShape = () => shapeProvider.Value is { } external ? external() : radii.Value;
        var target = new IconButtonTarget(shapeProvider);
        morph.Owner = target;
        // A momentary standard or outlined button has no role of its own: the ripple then draws in the foreground the
        // surface inherits (the constructor's role is not read).
        var ripple = new MaterialRipple(contentColor.IsDefined ? contentColor : MaterialColors.OnSurface)
        {
            Shape = liveShape,
            ContentColorSource = toggle
                ? () => MaterialIconButtonStyles.Content(variant, true, read!())
                : contentColor.IsDefined ? null : static () => default,
            DisabledFill = MaterialIconButtonStyles.DisabledFill(variant, toggle),
            DisabledFillOpacity = 0.10f, // Source: FilledIconButtonTokens and FilledTonalIconButtonTokens.
        };
        float height = metrics.Height;
        float iconSize = metrics.Icon;
        Node glyph = UI.Icon(icon).Width(iconSize).Height(iconSize);
        Node content = variant == MaterialButtonVariant.Outlined && !toggle
            ? new ContentColorBorder(glyph, metrics.OutlineWidth, liveShape)
            : UI.Stack(glyph).AlignItems(Align.Center);
        content.Width(visualWidth).Height(height)
            .Disabled(static s => s.Opacity(MaterialStateLayer.Disabled));
        // The style belongs to the ripple surface, as MaterialButton's does: a split button or a connected group sets
        // that surface's corner radii, so the container and the state layer are clipped to the same shape.
        Node visual = ripple.Wrap(content, target)
            .Style(() => MaterialIconButtonStyles.For(variant, size, shape, toggle, toggle && read!()));
        visual.InteractionStateFrom(target);
        visual.CornerRadius(liveShape);
        target.SetVisual(visual);
        var behaviour = new IconButtonBehaviour(target, visual, ripple, morph, toggle, read, write);
        behaviour.Attach(name, onClick);
        return target;
    }

    /// <summary>
    /// A momentary outlined icon button's content: the icon centred under a border of the content colour.
    /// </summary>
    /// <remarks>
    /// Source: IconButtonDefaults.kt, outlinedIconButtonBorder(enabled): <c>LocalContentColor.current</c>, at
    /// OutlinedIconButtonTokens.DisabledOpacity while disabled, SmallIconButtonTokens.OutlinedOutlineWidth wide. A style's
    /// border takes a role or a colour, not the inherited foreground, so the border is drawn here, inside the content's
    /// disabled opacity, which gives the disabled border the same 0.38.
    /// </remarks>
    private sealed class ContentColorBorder : Layout
    {
        internal ContentColorBorder(Node icon, float width, Func<CornerRadii> shape)
        {
            AddChild(icon);
            AddChild(UI.Canvas(canvas =>
            {
                Size size = canvas.Size;
                if (!(size.Width > 0) || !(size.Height > 0))
                    return;
                CornerRadii radii = shape();
                float limit = MathF.Min(size.Width, size.Height) / 2;
                canvas.DrawRect(new Rect(0, 0, size.Width, size.Height), Color.Transparent, canvas.Foreground, width,
                    new CornerRadii(MathF.Min(radii.TopLeft, limit), MathF.Min(radii.TopRight, limit),
                        MathF.Min(radii.BottomRight, limit), MathF.Min(radii.BottomLeft, limit)));
            }).AccessibilityHidden());
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            // Each child is measured once: the icon at its own size, the border at the content's.
            Size icon = children[0].Measure(constraints.Loosen());
            Size size = constraints.Constrain(icon);
            children[0].Place((size.Width - icon.Width) / 2, (size.Height - icon.Height) / 2);
            children[1].Measure(Constraints.Tight(size));
            children[1].Place(0, 0);
            return size;
        }
    }

    private static void Validate(
        MaterialButtonVariant variant, MaterialIconButtonSize size,
        MaterialIconButtonShape shape, MaterialIconButtonWidth width, bool allowElevated = false)
    {
        bool elevatedIsAllowed = allowElevated && variant == MaterialButtonVariant.Elevated;
        if (!elevatedIsAllowed && (uint)variant > (uint)MaterialButtonVariant.Text)
            throw new ArgumentOutOfRangeException(nameof(variant));
        if ((uint)size > (uint)MaterialIconButtonSize.XLarge)
            throw new ArgumentOutOfRangeException(nameof(size));
        if ((uint)shape > (uint)MaterialIconButtonShape.Square)
            throw new ArgumentOutOfRangeException(nameof(shape));
        if ((uint)width > (uint)MaterialIconButtonWidth.Wide)
            throw new ArgumentOutOfRangeException(nameof(width));
    }

    private sealed class IconButtonTarget : Layout, IMaterialShapeHost, IMaterialSplitButtonTarget, IMaterialMinimumInteractiveTarget
    {
        private readonly Signal<Func<CornerRadii>?> _shapeProvider;
        private Node? _visual;
        Node? IMaterialMinimumInteractiveTarget.MinimumInteractiveVisual => _visual;
        public Action<Size>? VisualMeasured { get; set; }

        public IconButtonTarget(Signal<Func<CornerRadii>?> shapeProvider) => _shapeProvider = shapeProvider;

        public void SetVisual(Node visual)
        {
            _visual = visual;
            AddChild(visual);
        }

        void IMaterialSplitButtonTarget.UseSplitButtonTargetConstraints() => _splitButtonTarget = true;
        private bool _splitButtonTarget;

        public void SetMaterialShape(Func<CornerRadii> shape) => _shapeProvider.Value = shape;

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            Size visualSize = default;
            bool found = false;
            for (int i = 0; i < children.Count; i++)
            {
                LayoutChild child = children[i];
                if (ReferenceEquals(child.Node, _visual))
                {
                    visualSize = child.Measure(_splitButtonTarget
                        ? new Constraints(0, constraints.MaxWidth, 0, constraints.MaxHeight)
                        : constraints);
                    found = true;
                }
            }

            float width = MathF.Max(visualSize.Width, MaterialButton.TouchTargetSize);
            float height = MathF.Max(visualSize.Height, MaterialButton.TouchTargetSize);
            Size size = constraints.Constrain(new Size(width, height));
            for (int i = 0; i < children.Count; i++)
            {
                LayoutChild child = children[i];
                if (ReferenceEquals(child.Node, _visual))
                    child.Place((size.Width - visualSize.Width) / 2, (size.Height - visualSize.Height) / 2);
            }
            if (found)
                VisualMeasured?.Invoke(visualSize);
            return size;
        }
    }

    private sealed class IconButtonMorph(Animated<CornerRadii> radii, MaterialIconButtonMetrics metrics, MaterialIconButtonShape shape, bool toggle, bool isChecked)
    {
        private readonly ThemeToken<Spring> _spring = MaterialMotionTokens.EffectsDefault;

        /// <summary>The node whose theme the springs come from.</summary>
        public Node? Owner { get; set; }
        private bool _pressed;
        private bool _checked = isChecked;
        private float _width = metrics.Height;
        private float _height = metrics.Height;

        public void SetChecked(bool value)
        {
            if (value == _checked)
                return;
            _checked = value;
            if (!_pressed)
                radii.AnimateTo(Rest(), _spring.At(Owner));
        }

        public void Layout(Size size)
        {
            _width = size.Width;
            _height = size.Height;
            if (!_pressed && !radii.IsRunning)
                radii.SnapTo(Rest());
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
            radii.AnimateTo(Rest(), _spring.At(Owner));
        }

        private CornerRadii Rest()
        {
            if (!toggle || !_checked)
                return new CornerRadii(shape == MaterialIconButtonShape.Round ? MathF.Min(_width, _height) / 2 : metrics.SquareCorner);
            return shape == MaterialIconButtonShape.Round
                ? new CornerRadii(metrics.SelectedRoundCorner)
                : new CornerRadii(MathF.Min(_width, _height) / 2);
        }
    }

    private sealed class IconButtonBehaviour(
        IconButtonTarget root, Node visual, MaterialRipple ripple,
        IconButtonMorph morph, bool toggle,
        Func<bool>? isChecked, Action<bool>? onCheckedChange)
    {
        private bool _pressed;
        private bool _keyboardPress;
        private Point _pointerOrigin;
        private bool _hasPointerOrigin;

        public void Attach(string name, Action? onClick)
        {
            root.VisualMeasured = size => morph.Layout(size);
            // Source: Ours. Desktop pointer affordance; Material's touch guidance has no cursor concept.
            root.Cursor(CursorShape.PointingHand);
            root.AccessibleName(name);
            if (toggle)
            {
                root.Clickable(() => onCheckedChange!(!isChecked!()));
                root.Semantics(s => s.Role(SemanticRole.CheckBox).Toggled(isChecked!()).Actions(SemanticActions.Click));
            }
            else
            {
                root.Clickable(onClick!);
            }
            root.OnPointerPressed(OnPointerPressed);
            root.OnKeyDown(OnKeyDown);
            root.OnKeyUp(OnKeyUp);
            root.AddInteractionFollower(new StateObserver(this));
            OnInteractionStateChanged();
        }

        private void OnPointerPressed(PointerEventArgs e)
        {
            if (e.Handled || e.Button != PointerButton.Primary)
                return;
            _pointerOrigin = new Point(e.Position.X - visual.Bounds.X, e.Position.Y - visual.Bounds.Y);
            _hasPointerOrigin = true;
        }

        private void OnKeyDown(KeyEventArgs e)
        {
            bool modified = (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) != 0;
            if (e.Handled || e.IsRepeat || e.Target != root || modified)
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
            if (toggle)
                morph.SetChecked(isChecked!());
            bool pressed = root.IsEffectivelyEnabled && root.IsPressed;
            if (pressed == _pressed)
                return;
            if (pressed)
            {
                _pressed = true;
                morph.Press();
                bool keyboard = _keyboardPress;
                _keyboardPress = false;
                Point origin = !keyboard && _hasPointerOrigin ? _pointerOrigin : new Point(visual.Bounds.Width / 2, visual.Bounds.Height / 2);
                _hasPointerOrigin = false;
                ripple.Press(origin);
            }
            else
            {
                _pressed = false;
                _keyboardPress = false;
                _hasPointerOrigin = false;
                morph.Release();
                ripple.Release();
            }
        }

        private sealed class StateObserver(IconButtonBehaviour owner) : Node
        {
            protected override void OnStateSourceChanged() => owner.OnInteractionStateChanged();
        }
    }
}
