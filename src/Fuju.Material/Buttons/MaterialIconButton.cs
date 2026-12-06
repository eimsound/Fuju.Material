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
/// describe the icon's action.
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

    internal static Node CreateSplitToggle(MaterialButtonVariant variant, string name, VectorPath icon,
        Func<bool> isChecked, Action<bool> onCheckedChange, MaterialIconButtonSize size,
        float height, float iconSize, float visualWidth)
    {
        ArgumentNullException.ThrowIfNull(icon);
        ArgumentNullException.ThrowIfNull(isChecked);
        ArgumentNullException.ThrowIfNull(onCheckedChange);
        Validate(variant, size, MaterialIconButtonShape.Round, MaterialIconButtonWidth.Uniform, allowElevated: true);
        return Build(variant, name, icon, size, MaterialIconButtonShape.Round, MaterialIconButtonWidth.Uniform,
            true, isChecked(), null, isChecked, onCheckedChange, height, iconSize, visualWidth);
    }

    internal static Node CreateSplit(MaterialButtonVariant variant, string name, VectorPath icon, Action onClick,
        MaterialIconButtonSize size, float height, float iconSize, float visualWidth)
    {
        ArgumentNullException.ThrowIfNull(icon);
        ArgumentNullException.ThrowIfNull(onClick);
        Validate(variant, size, MaterialIconButtonShape.Round, MaterialIconButtonWidth.Uniform, allowElevated: true);
        return Build(variant, name, icon, size, MaterialIconButtonShape.Round, MaterialIconButtonWidth.Uniform,
            false, false, onClick, null, null, height, iconSize, visualWidth);
    }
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
        bool toggle, bool initial, Action? onClick, Func<bool>? read, Action<bool>? write,
        float? heightOverride = null, float? iconSizeOverride = null, float? visualWidthOverride = null)
    {
        MaterialIconButtonMetrics metrics = MaterialIconButtonMetrics.For(size);
        float inset = width switch
        {
            MaterialIconButtonWidth.Narrow => metrics.NarrowInset,
            MaterialIconButtonWidth.Wide => metrics.WideInset,
            _ => metrics.StandardInset,
        };
        float visualWidth = visualWidthOverride ?? metrics.Icon + inset * 2;
        var radii = Animated.Create(new CornerRadii(metrics.Height / 2));
        var morph = new IconButtonMorph(radii, metrics, shape, toggle, initial);
        ColorToken contentColor = MaterialIconButtonStyles.Content(variant, toggle, initial);
        var shapeProvider = new Signal<Func<CornerRadii>?>(null);
        var target = new IconButtonTarget(shapeProvider);
        var ripple = new MaterialRipple(contentColor)
        {
            Shape = () => shapeProvider.Value is { } external ? external() : radii.Value,
            ContentColorSource = toggle ? () => MaterialIconButtonStyles.Content(variant, true, read!()) : null,
            DisabledFill = MaterialIconButtonStyles.DisabledFill(variant, toggle),
            DisabledFillOpacity = 0.10f, // Source: FilledIconButtonTokens and FilledTonalIconButtonTokens.
        };
        float height = heightOverride ?? metrics.Height;
        float iconSize = iconSizeOverride ?? metrics.Icon;
        Node content = UI.Stack(UI.Icon(icon).Width(iconSize).Height(iconSize))
            .Width(visualWidth).Height(height)
            .AlignItems(Align.Center)
            .Disabled(static s => s.Opacity(MaterialStateLayer.Disabled));
        // The style belongs to the ripple surface, as MaterialButton's does: a split button or a connected group sets
        // that surface's corner radii, so the container and the state layer are clipped to the same shape.
        Node visual = ripple.Wrap(content, target)
            .Style(() => MaterialIconButtonStyles.For(variant, size, shape, toggle, toggle && read!()));
        visual.InteractionStateFrom(target);
        visual.CornerRadius(() => shapeProvider.Value is { } external ? external() : radii.Value);
        target.SetVisual(visual);
        var behaviour = new IconButtonBehaviour(target, visual, ripple, morph, toggle, read, write);
        behaviour.Attach(name, onClick);
        return target;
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

    private sealed class IconButtonTarget : Layout, IMaterialShapeHost, IMaterialSplitButtonTarget
    {
        private readonly Signal<Func<CornerRadii>?> _shapeProvider;
        private Node? _visual;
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
        private readonly Spring _spring = MaterialMotion.EffectsDefault;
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
                radii.AnimateTo(Rest(), _spring);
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
            radii.AnimateTo(new CornerRadii(metrics.PressedCorner), _spring);
        }

        public void Release()
        {
            if (!_pressed)
                return;
            _pressed = false;
            radii.AnimateTo(Rest(), _spring);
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
