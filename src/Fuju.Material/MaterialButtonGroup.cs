using Fuju.Animation;

namespace Fuju.Material;

/// <summary>A connected toggle and its controlled selection reader.</summary>
public readonly struct MaterialButtonGroupItem : IEquatable<MaterialButtonGroupItem>
{
    /// <summary>Associates a Material button control with its current selected-state reader.</summary>
    public MaterialButtonGroupItem(Node button, Func<bool> isSelected)
    {
        Button = button ?? throw new ArgumentNullException(nameof(button));
        IsSelected = isSelected ?? throw new ArgumentNullException(nameof(isSelected));
    }

    /// <summary>The independent toggle control.</summary>
    public Node Button { get; }
    /// <summary>Reads whether this connected segment is selected.</summary>
    public Func<bool> IsSelected { get; }

    /// <summary>Compares both the control reference and selected-state reader.</summary>
    public bool Equals(MaterialButtonGroupItem other) =>
        ReferenceEquals(Button, other.Button) && EqualityComparer<Func<bool>>.Default.Equals(IsSelected, other.IsSelected);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is MaterialButtonGroupItem other && Equals(other);
    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Button, IsSelected);
}

/// <summary>The standard or connected horizontal Material 3 button group.</summary>
/// <remarks>
/// Standard groups use the pinned 12 px gap and animate the pressed item's width by 15%, compressing its neighbours
/// by the same growth amount up to the 16 px content-padding limit. Connected groups use their 2 px gap and
/// asymmetric outer/inner corners; their interior corners morph from 8 px to 4 px while pressed. Standard bump uses
/// FastSpatial and snaps when the window reduces motion. Overflow is not part of this API.
/// Source: androidx.compose.material3 1.5.0 ButtonGroup.kt, ButtonGroupSmallTokens.kt,
/// ConnectedButtonGroupSmallTokens.kt, ButtonDefaults.ContentPadding and FastSpatial motion.
/// </remarks>
public static class MaterialButtonGroup
{
    /// <summary>Builds a standard group with token spacing and the pressed-width bump.</summary>
    public static Node Standard(params Node[] buttons) => Create(false, MaterialButtonSize.Small, buttons);

    /// <summary>Builds a connected group at Small height.</summary>
    public static Node Connected(params Node[] buttons) => Create(true, MaterialButtonSize.Small, buttons);

    /// <summary>Builds a connected group whose outer radius follows the given button height.</summary>
    public static Node Connected(MaterialButtonSize size, params Node[] buttons) => Create(true, size, buttons);

    /// <summary>Builds a connected selection group with Material's full pill shape for selected items.</summary>
    public static Node ConnectedToggle(params MaterialButtonGroupItem[] items) => ConnectedToggle(MaterialButtonSize.Small, items);

    /// <summary>Builds a connected selection group at the requested size.</summary>
    public static Node ConnectedToggle(MaterialButtonSize size, params MaterialButtonGroupItem[] items)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (items.Length < 2) throw new ArgumentException("A button group needs at least two items.", nameof(items));
        var buttons = new Node[items.Length];
        var selected = new Func<bool>[items.Length];
        for (int i = 0; i < items.Length; i++)
        {
            buttons[i] = items[i].Button ?? throw new ArgumentNullException(nameof(items), "A connected item needs a button.");
            selected[i] = items[i].IsSelected ?? throw new ArgumentNullException(nameof(items), "A connected item needs a selected-state reader.");
        }
        return Create(true, size, buttons, selected);
    }

    private static Node Create(bool connected, MaterialButtonSize size, Node[] buttons, Func<bool>[]? selected = null)
    {
        ArgumentNullException.ThrowIfNull(buttons);
        if ((uint)size > (uint)MaterialButtonSize.XLarge) throw new ArgumentOutOfRangeException(nameof(size));
        if (buttons.Length < 2) throw new ArgumentException("A button group needs at least two buttons.", nameof(buttons));
        for (int i = 0; i < buttons.Length; i++) ArgumentNullException.ThrowIfNull(buttons[i]);
        return new GroupLayout(buttons, connected, size, selected);
    }

    private sealed class GroupLayout : Layout
    {
        private readonly Node[] _buttons;
        private readonly Animated<float>[] _bump;
        private readonly float[] _widths;
        private readonly bool _connected;
        private readonly float _gap;

        public GroupLayout(Node[] buttons, bool connected, MaterialButtonSize size, Func<bool>[]? selected)
        {
            _buttons = buttons;
            _connected = connected;
            _gap = connected ? MaterialButtonGroupTokens.ConnectedGap : MaterialButtonGroupTokens.StandardGap;
            _widths = new float[buttons.Length];
            MaterialButtonMetrics metrics = MaterialButtonMetrics.For(size);
            _bump = new Animated<float>[buttons.Length];
            for (int i = 0; i < buttons.Length; i++)
            {
                AddChild(buttons[i]);
                _bump[i] = Animated.Create(0f);
                int index = i;
                Binding<float>.Start(this, () => _bump[index].Value, static (node, _) => ((GroupLayout)node).InvalidateLayout());
                if (connected)
                {
                    Action<bool>? selectionChanged = InstallConnectedCorners(buttons[i], i, buttons.Length, metrics.Height,
                        selected is null ? null : selected[i]);
                    if (selected is not null)
                    {
                        Binding<bool>.Start(this, selected[i], (_, value) => selectionChanged!(value));
                    }
                }
                buttons[i].AddInteractionFollower(new InteractionObserver(buttons[i], pressed => Pressed(index, pressed)));
            }
        }

        private void Pressed(int index, bool pressed)
        {
            if (_connected) return;
            float target = pressed ? 1 : 0;
            if (_bump[index].Target.Equals(target)) return;
            if (WindowHost?.Clock.ReducesMotion == true) _bump[index].SnapTo(target);
            else _ = _bump[index].AnimateTo(pressed ? 1 : 0, MaterialMotion.SpatialFast);
            InvalidateLayout();
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            int count = children.Count;
            float[] widths = _widths;
            float total = 0;
            float height = 0;
            for (int i = 0; i < count; i++)
            {
                Size natural = children[i].Measure(new Constraints(0, float.PositiveInfinity, constraints.MinHeight, constraints.MaxHeight));
                widths[i] = natural.Width;
                total += natural.Width;
                height = MathF.Max(height, natural.Height);
            }

            if (!_connected)
            {
                for (int i = 0; i < count; i++)
                {
                    float progress = _bump[i].Value;
                    if (progress <= 0) continue;
                    float growth;
                    if (i > 0 && i < count - 1)
                    {
                        growth = progress * MathF.Min(MaterialButtonGroupTokens.ExpandedRatio * widths[i] / 2,
                            MathF.Min(MaterialButtonGroupTokens.CompressionLimit,
                                MathF.Min(MathF.Max(0, widths[i - 1] - MaterialButton.TouchTargetSize),
                                    MathF.Max(0, widths[i + 1] - MaterialButton.TouchTargetSize))));
                        widths[i - 1] -= growth;
                        widths[i + 1] -= growth;
                        widths[i] += 2 * growth;
                    }
                    else
                    {
                        int neighbor = i == 0 ? 1 : i - 1;
                        growth = progress * MathF.Min(MaterialButtonGroupTokens.ExpandedRatio * widths[i], MathF.Min(MaterialButtonGroupTokens.CompressionLimit, MathF.Max(0, widths[neighbor] - MaterialButton.TouchTargetSize)));
                        widths[neighbor] -= growth;
                        widths[i] += growth;
                    }
                }
            }

            float x = 0;
            for (int i = 0; i < count; i++)
            {
                Size child = children[i].Measure(new Constraints(widths[i], widths[i], constraints.MinHeight, constraints.MaxHeight));
                height = MathF.Max(height, child.Height);
                children[i].Place(x, 0);
                x += widths[i] + (i + 1 < count ? _gap : 0);
            }
            return constraints.Constrain(new Size(MathF.Max(x, total + _gap * (count - 1)), height));
        }

        private static Action<bool>? InstallConnectedCorners(Node button, int index, int count, float height, Func<bool>? isSelected)
        {
            bool currentSelected = isSelected?.Invoke() ?? false;
            var radii = Animated.Create(Shape(false, false, currentSelected));
            bool currentPressed = false;
            bool currentRtl = button.IsRightToLeft;
            CornerRadii Shape(bool isPressed, bool rtl, bool selected)
            {
                float surfaceHeight = button.Children.Length > 0 ? button.Children[0].Bounds.Height : 0;
                float outer = surfaceHeight > 0 ? surfaceHeight / 2 : height / 2;
                if (selected) return new CornerRadii(outer);
                float inner = isPressed ? MaterialButtonGroupTokens.ConnectedPressedInnerCorner : MaterialButtonGroupTokens.ConnectedInnerCorner;
                bool start = index == 0;
                bool end = index == count - 1;
                bool leftOuter = start != rtl;
                bool rightOuter = end != rtl;
                return new CornerRadii(leftOuter ? outer : inner, rightOuter ? outer : inner,
                    rightOuter ? outer : inner, leftOuter ? outer : inner);
            }

            Func<CornerRadii> read = () =>
            {
                bool rtl = button.IsRightToLeft;
                CornerRadii target = Shape(currentPressed, rtl, currentSelected);
                if (rtl != currentRtl)
                {
                    currentRtl = rtl;
                    radii.SnapTo(target);
                }
                else if (!radii.IsRunning && !radii.Target.Equals(target))
                    radii.SnapTo(target);
                return radii.Value;
            };
            MaterialButton.SetGroupShape(button, read);
            MaterialIconButton.SetGroupShape(button, read);
            button.AddInteractionFollower(new ShapeObserver(() =>
            {
                NodeInteraction state = button.GetInteraction();
                bool pressed = (state.IsPressed || state.IsKeyPressed) && button.IsEnabled;
                bool rtl = button.IsRightToLeft;
                if (pressed == currentPressed && rtl == currentRtl) return;
                currentPressed = pressed;
                currentRtl = rtl;
                CornerRadii next = Shape(pressed, rtl, currentSelected);
                if (button.WindowHost?.Clock.ReducesMotion == true) radii.SnapTo(next);
                else _ = radii.AnimateTo(next, MaterialMotion.SpatialFast);
            }));

            if (isSelected is null) return null;
            return selected =>
            {
                if (selected == currentSelected) return;
                currentSelected = selected;
                CornerRadii next = Shape(currentPressed, currentRtl, selected);
                if (button.WindowHost?.Clock.ReducesMotion == true) radii.SnapTo(next);
                else _ = radii.AnimateTo(next, MaterialMotion.SpatialFast);
            };
        }

        private sealed class InteractionObserver(Node button, Action<bool> changed) : Node
        {
            protected override void OnStateSourceChanged()
            {
                NodeInteraction state = button.GetInteraction();
                changed((state.IsPressed || state.IsKeyPressed) && button.IsEnabled);
            }
        }

        private sealed class ShapeObserver(Action changed) : Node
        {
            protected override void OnStateSourceChanged() => changed();
        }
    }
}
