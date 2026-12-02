using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;

namespace Fuju.Material;

/// <summary>Material 3 standard, small, large, and extended floating action buttons.</summary>
/// <remarks>Sizes, shapes, roles and elevation follow AndroidX Compose Material 3 1.5.0 FloatingActionButton.kt and FabBaselineTokens, FabSmallTokens, FabLargeTokens, and ExtendedFabPrimaryTokens at revision 919e948eaa351c590e7e6fc89d4014fad7a6e78c.</remarks>
public static class MaterialFab
{
    /// <summary>A standard 56 px icon FAB.</summary>
    public static Node Standard(string name, VectorPath icon, Action onClick) => Icon(name, icon, onClick, 56, 24);
    /// <summary>A small 40 px icon FAB.</summary>
    public static Node Small(string name, VectorPath icon, Action onClick) => Icon(name, icon, onClick, 40, 24);
    /// <summary>A large 96 px icon FAB.</summary>
    public static Node Large(string name, VectorPath icon, Action onClick) => Icon(name, icon, onClick, 96, 32);

    /// <summary>An extended FAB with a leading icon and visible label.</summary>
    public static Node Extended(string label, VectorPath icon, Action onClick)
    {
        Validate(label, icon, onClick);
        Node content = new ExtendedContent(
            UI.Icon(icon).Width(24).Height(24),
            UI.Text(label).TextStyle(MaterialTypography.LabelLarge));
        return Build(label, content, onClick, 80, 56, 3);
    }

    private static Node Icon(string name, VectorPath icon, Action onClick, float side, float iconSide)
    {
        Validate(name, icon, onClick);
        Node content = UI.Stack(UI.Icon(icon).Width(iconSide).Height(iconSide)).AlignItems(Align.Center);
        int styleIndex = side switch { 40 => 1, 56 => 0, _ => 2 };
        return Build(name, content, onClick, side, side, styleIndex);
    }

    private static void Validate(string name, VectorPath icon, Action onClick)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("An accessible name is required for a FAB.", nameof(name));
        ArgumentNullException.ThrowIfNull(icon);
        ArgumentNullException.ThrowIfNull(onClick);
    }

    private static Node Build(string name, Node content, Action onClick, float width, float height, int styleIndex)
    {
        Node body = UI.Stack(content).MinWidth(width).MinHeight(height).AlignItems(Align.Center)
            .Style(MaterialFabStyles.For(styleIndex));
        var ripple = new MaterialRipple(MaterialColors.OnPrimaryContainer, MaterialFabStyles.ShapeFor(styleIndex))
        {
            DisabledFill = MaterialColors.OnSurface,
            DisabledFillOpacity = 0.10f,
        };
        var target = new FabTarget();
        Node visual = ripple.Wrap(body, target);
        target.SetVisual(visual);
        body.InteractionStateFrom(target);
        target.AccessibleName(name).Clickable(onClick);
        target.Semantics(s => s.Role(SemanticRole.Button).Actions(SemanticActions.Click));
        var behavior = new FabBehavior(target, visual, ripple);
        behavior.Attach();
        return target;
    }

    private sealed class FabTarget : Layout
    {
        private Node? _visual;
        public Point PressOrigin { get; set; }
        public bool HasPressOrigin { get; set; }
        public void SetVisual(Node visual) { _visual = visual; AddChild(visual); }
        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            Size drawn = default;
            for (int i = 0; i < children.Count; i++)
            {
                LayoutChild child = children[i];
                if (ReferenceEquals(child.Node, _visual)) drawn = child.Measure(constraints);
            }
            Size target = constraints.Constrain(new Size(MathF.Max(MaterialButton.TouchTargetSize, drawn.Width), MathF.Max(MaterialButton.TouchTargetSize, drawn.Height)));
            for (int i = 0; i < children.Count; i++)
            {
                LayoutChild child = children[i];
                if (ReferenceEquals(child.Node, _visual)) child.Place((target.Width - drawn.Width) / 2, (target.Height - drawn.Height) / 2);
            }
            return target;
        }
    }

    /// <summary>Regular Extended FAB content: 16 px start, 20 px end, 12 px icon-label space.</summary>
    private sealed class ExtendedContent : Layout
    {
        private readonly Node _icon;
        private readonly Node _text;

        public ExtendedContent(Node icon, Node text)
        {
            _icon = icon;
            _text = text;
            AddChild(icon);
            AddChild(text);
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            Size iconSize = default;
            Size textSize = default;
            for (int i = 0; i < children.Count; i++)
            {
                LayoutChild child = children[i];
                if (ReferenceEquals(child.Node, _icon)) iconSize = child.Measure(constraints);
                else if (ReferenceEquals(child.Node, _text)) textSize = child.Measure(constraints);
            }

            Size size = constraints.Constrain(new Size(
                MathF.Max(80, 16 + iconSize.Width + 12 + textSize.Width + 20),
                MathF.Max(56, MathF.Max(iconSize.Height, textSize.Height))));
            // LayoutChild.Place uses logical start coordinates and mirrors them for RTL.
            const float iconX = 16;
            float textX = iconX + iconSize.Width + 12;
            for (int i = 0; i < children.Count; i++)
            {
                LayoutChild child = children[i];
                if (ReferenceEquals(child.Node, _icon)) child.Place(iconX, (size.Height - iconSize.Height) / 2);
                else if (ReferenceEquals(child.Node, _text)) child.Place(textX, (size.Height - textSize.Height) / 2);
            }
            return size;
        }
    }

    private sealed class FabBehavior(FabTarget root, Node visual, MaterialRipple ripple)
    {
        private bool _pressed;
        private bool _keyboardPress;

        public void Attach()
        {
            root.OnPointerPressed(OnPointerPressed);
            root.OnKeyDown(OnKeyDown);
            root.OnKeyUp(OnKeyUp);
            root.AddInteractionFollower(new StateObserver(this));
        }

        private void OnPointerPressed(PointerEventArgs e)
        {
            if (e.Handled || e.Button != PointerButton.Primary) return;
            root.PressOrigin = new Point(e.Position.X - visual.Bounds.X, e.Position.Y - visual.Bounds.Y);
            root.HasPressOrigin = true;
        }

        private void OnKeyDown(KeyEventArgs e)
        {
            if (e.Handled || e.IsRepeat || e.Target != root ||
                (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) != 0) return;
            if (e.Key == Fuju.Key.Space || e.Key == Fuju.Key.Enter) _keyboardPress = true;
        }

        private void OnKeyUp(KeyEventArgs e)
        {
            if (e.Target == root && (e.Key == Fuju.Key.Space || e.Key == Fuju.Key.Enter)) _keyboardPress = false;
        }

        private void OnInteractionChanged()
        {
            bool pressed = root.IsEffectivelyEnabled && root.IsPressed;
            if (pressed == _pressed) return;
            if (pressed)
            {
                _pressed = true;
                Point origin = _keyboardPress || !root.HasPressOrigin
                    ? new Point(visual.Bounds.Width / 2, visual.Bounds.Height / 2)
                    : root.PressOrigin;
                root.HasPressOrigin = false;
                _keyboardPress = false;
                ripple.Press(origin);
            }
            else
            {
                _pressed = false;
                root.HasPressOrigin = false;
                _keyboardPress = false;
                if (root.IsEffectivelyEnabled) ripple.Release();
                else ripple.Cancel();
            }
        }

        private sealed class StateObserver(FabBehavior owner) : Node
        {
            protected override void OnStateSourceChanged() => owner.OnInteractionChanged();
        }
    }
}
