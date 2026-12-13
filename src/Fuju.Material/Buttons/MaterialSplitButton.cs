using Fuju;
using Fuju.Animation;
using Fuju.Graphics;

namespace Fuju.Material;

/// <summary>Material 3 split button layout and themed action factories.</summary>
/// <remarks>
/// The leading action and the trailing button are separate accessible controls; the trailing one keeps its treatment's
/// momentary colours, is a button to assistive technologies as SplitButtonDefaults.TrailingButton is, and shows its
/// checked state as a layer of its content colour at 10% and in its shape. Each split size uses its
/// SplitButton token file's 2 px spacing, size-specific inner and hovered/pressed corners, leading/trailing padding,
/// trailing icon size and container height. The inner corners mirror in RTL. A popup surface is deliberately supplied
/// by the host application, or use <see cref="CreateMenu"/> for Fuju's menu host. The controlled factories report the
/// caller's state as the trailing button's toggled state. Source: androidx.compose.material3 1.5.0 SplitButton.kt and SplitButton*Tokens.kt.
/// </remarks>
public static class MaterialSplitButton
{
    /// <summary>The token gap between the primary action and trailing trigger.</summary>
    public const float Spacing = 2;

    /// <summary>Builds a filled split button at Small size.</summary>
    internal static Node Filled(string label, Action onPrimary, string trailingName, VectorPath trailingIcon,
        Func<bool> isExpanded, Action<bool> onExpandedChange, MaterialButtonSize size = MaterialButtonSize.Small,
        VectorPath? leadingIcon = null) => Create(MaterialButtonVariant.Filled, label, onPrimary, trailingName,
            trailingIcon, isExpanded, onExpandedChange, size, leadingIcon);

    /// <summary>Builds a filled tonal split button.</summary>
    internal static Node FilledTonal(string label, Action onPrimary, string trailingName, VectorPath trailingIcon,
        Func<bool> isExpanded, Action<bool> onExpandedChange, MaterialButtonSize size = MaterialButtonSize.Small,
        VectorPath? leadingIcon = null) => Create(MaterialButtonVariant.FilledTonal, label, onPrimary, trailingName,
            trailingIcon, isExpanded, onExpandedChange, size, leadingIcon);

    /// <summary>Builds an elevated split button.</summary>
    internal static Node Elevated(string label, Action onPrimary, string trailingName, VectorPath trailingIcon,
        Func<bool> isExpanded, Action<bool> onExpandedChange, MaterialButtonSize size = MaterialButtonSize.Small,
        VectorPath? leadingIcon = null) => Create(MaterialButtonVariant.Elevated, label, onPrimary, trailingName,
            trailingIcon, isExpanded, onExpandedChange, size, leadingIcon);

    /// <summary>Builds an outlined split button.</summary>
    internal static Node Outlined(string label, Action onPrimary, string trailingName, VectorPath trailingIcon,
        Func<bool> isExpanded, Action<bool> onExpandedChange, MaterialButtonSize size = MaterialButtonSize.Small,
        VectorPath? leadingIcon = null) => Create(MaterialButtonVariant.Outlined, label, onPrimary, trailingName,
            trailingIcon, isExpanded, onExpandedChange, size, leadingIcon);

    /// <summary>Builds the chosen split treatment and size with an independently controlled trailing toggle.</summary>
    internal static Node Create(MaterialButtonVariant variant, string label, Action onPrimary, string trailingName,
        VectorPath trailingIcon, Func<bool> isExpanded, Action<bool> onExpandedChange,
        MaterialButtonSize size = MaterialButtonSize.Small, VectorPath? leadingIcon = null)
    {
        ArgumentNullException.ThrowIfNull(onPrimary);
        ArgumentNullException.ThrowIfNull(isExpanded);
        ArgumentNullException.ThrowIfNull(onExpandedChange);
        if (variant == MaterialButtonVariant.Text || (uint)variant > (uint)MaterialButtonVariant.Outlined)
            throw new ArgumentOutOfRangeException(nameof(variant), "Split buttons support elevated, filled, filled tonal and outlined treatments.");
        if ((uint)size > (uint)MaterialButtonSize.XLarge)
        {
            throw new ArgumentOutOfRangeException(nameof(size));
        }

        MaterialSplitButtonMetrics tokens = MaterialSplitButtonMetrics.For(size);
        Node primary = MaterialButton.CreateSplitLeading(variant, label, onPrimary, leadingIcon, size, tokens);
        Node trailing = MaterialIconButton.CreateSplitTrailing(variant, trailingName, trailingIcon,
            () => onExpandedChange(!isExpanded()), isExpanded, exposesToggleState: true, size, tokens);
        return new SplitRow(primary, trailing, MaterialButtonMetrics.For(size), size, isExpanded);
    }

    /// <summary>Builds a split button whose trailing button reports controlled external popup state.</summary>
    /// <remarks>
    /// Use this when an application hosts the popup elsewhere. The trailing region remains a button and calls
    /// <paramref name="onExpandedChange"/> with the next value; <paramref name="isExpanded"/> drives its selected
    /// shape and checked layer, and is reported as the button's toggled state.
    /// </remarks>
    internal static Node CreateControlledTrigger(MaterialButtonVariant variant, string label, Action onPrimary,
        string trailingName, VectorPath trailingIcon, Func<bool> isExpanded, Action<bool> onExpandedChange,
        MaterialButtonSize size = MaterialButtonSize.Small, VectorPath? leadingIcon = null)
    {
        ArgumentNullException.ThrowIfNull(onPrimary);
        ArgumentNullException.ThrowIfNull(isExpanded);
        ArgumentNullException.ThrowIfNull(onExpandedChange);
        if (variant == MaterialButtonVariant.Text || (uint)variant > (uint)MaterialButtonVariant.Outlined)
            throw new ArgumentOutOfRangeException(nameof(variant));
        if ((uint)size > (uint)MaterialButtonSize.XLarge)
        {
            throw new ArgumentOutOfRangeException(nameof(size));
        }
        MaterialSplitButtonMetrics tokens = MaterialSplitButtonMetrics.For(size);
        Node primary = MaterialButton.CreateSplitLeading(variant, label, onPrimary, leadingIcon, size, tokens);
        Node trailing = MaterialIconButton.CreateSplitTrailing(variant, trailingName, trailingIcon,
            () => onExpandedChange(!isExpanded()), isExpanded, exposesToggleState: true, size, tokens);
        return new SplitRow(primary, trailing, MaterialButtonMetrics.For(size), size, isExpanded);
    }

    /// <summary>Builds the split layout with Fuju's menu popup attached to the trailing control.</summary>
    /// <remarks>The standard Fuju menu host owns expanded state, arrow-key navigation, Escape and outside dismissal.</remarks>
    internal static Node CreateMenu(MaterialButtonVariant variant, string label, Action onPrimary, string trailingName,
        VectorPath trailingIcon, MenuEntry[] menuItems, MaterialButtonSize size = MaterialButtonSize.Small,
        VectorPath? leadingIcon = null)
    {
        ArgumentNullException.ThrowIfNull(menuItems);
        ArgumentNullException.ThrowIfNull(onPrimary);
        if (variant == MaterialButtonVariant.Text || (uint)variant > (uint)MaterialButtonVariant.Outlined)
            throw new ArgumentOutOfRangeException(nameof(variant));
        if ((uint)size > (uint)MaterialButtonSize.XLarge)
        {
            throw new ArgumentOutOfRangeException(nameof(size));
        }
        MaterialSplitButtonMetrics tokens = MaterialSplitButtonMetrics.For(size);
        Node primary = MaterialButton.CreateSplitLeading(variant, label, onPrimary, leadingIcon, size, tokens);
        // Source: SplitButton.kt `TrailingCheckedShape = CircleShape` and `shapeByInteraction`, which use the checked
        // shape while the trailing action's menu is open; every split corner and the ripple follow that shape, and the
        // checked layer is drawn while it is open. The menu host owns the trigger's expanded semantics.
        MenuBehaviour? menu = null;
        Func<bool> isOpen = () => menu?.IsOpen ?? false;
        Node trailing = MaterialIconButton.CreateSplitTrailing(variant, trailingName, trailingIcon, static () => { },
            isOpen, exposesToggleState: false, size, tokens).MenuFlyout(menuItems);
        menu = MenuBehaviour.Of(trailing);
        return new SplitRow(primary, trailing, MaterialButtonMetrics.For(size), size, menu is null ? null : isOpen);
    }

    /// <summary>Combines existing action controls with split-button shape geometry at the specified size.</summary>
    internal static Node Create(Node primaryAction, Node trailingAction, MaterialButtonSize size = MaterialButtonSize.Small)
    {
        ArgumentNullException.ThrowIfNull(primaryAction);
        ArgumentNullException.ThrowIfNull(trailingAction);
        if ((uint)size > (uint)MaterialButtonSize.XLarge)
        {
            throw new ArgumentOutOfRangeException(nameof(size));
        }
        var metrics = MaterialButtonMetrics.For(size);
        return new SplitRow(primaryAction, trailingAction, metrics, size, null);
    }

    private sealed class SplitRow : Layout
    {
        private readonly Node _primary;
        private readonly Node _trailing;
        private readonly MaterialButtonMetrics _metrics;
        private readonly MaterialButtonSize _size;
        private readonly float _gap;
        private bool _expandedState;
        private readonly Animated<CornerRadii> _primaryRadii;
        private readonly Animated<CornerRadii> _trailingRadii;
        private readonly Func<bool>? _isExpanded;
        private bool _primaryRtl;
        private bool _trailingRtl;

        public SplitRow(Node primary, Node trailing, MaterialButtonMetrics metrics, MaterialButtonSize size, Func<bool>? isExpanded)
        {
            _primary = primary;
            _trailing = trailing;
            if (primary is IMaterialSplitButtonTarget primaryTarget)
            {
                primaryTarget.UseSplitButtonTargetConstraints();
            }
            if (trailing is IMaterialSplitButtonTarget trailingTarget)
            {
                trailingTarget.UseSplitButtonTargetConstraints();
            }
            _metrics = metrics;
            _size = size;
            _gap = MaterialSplitButtonMetrics.For(size).Gap;
            _expandedState = isExpanded?.Invoke() ?? false;
            _isExpanded = isExpanded;
            AddChild(primary);
            AddChild(trailing);
            _primaryRadii = Animated.Create(Profile(primary, leading: true, pressed: false));
            _trailingRadii = Animated.Create(Profile(trailing, leading: false, pressed: false));
            _primaryRtl = primary.IsRightToLeft;
            _trailingRtl = trailing.IsRightToLeft;
            MaterialButton.SetGroupShape(primary, () => ReadShape(primary, true));
            MaterialIconButton.SetGroupShape(primary, () => ReadShape(primary, true));
            MaterialButton.SetGroupShape(trailing, () => ReadShape(trailing, false));
            MaterialIconButton.SetGroupShape(trailing, () => ReadShape(trailing, false));
            primary.AddInteractionFollower(new StateObserver(() => Update(primary, true)));
            trailing.AddInteractionFollower(new StateObserver(() => Update(trailing, false)));
            if (isExpanded is not null)
                Binding<bool>.Start(this, isExpanded, static (node, value) => ((SplitRow)node).ExpandedChanged(value));
        }

        private void ExpandedChanged(bool expanded)
        {
            if (_expandedState == expanded)
            {
                return;
            }
            _expandedState = expanded;
            NodeInteraction state = _trailing.GetInteraction();
            CornerRadii next = Profile(_trailing, leading: false, pressed: state.IsPressed || state.IsKeyPressed);
            if (_trailingRadii.Target.Equals(next))
            {
                return;
            }
            if (_trailing.WindowHost?.Clock.ReducesMotion == true)
            {
                _trailingRadii.SnapTo(next);
            }
            else _ = _trailingRadii.AnimateTo(next, MaterialMotion.EffectsDefault);
        }

        private void Update(Node node, bool leading)
        {
            NodeInteraction state = node.GetInteraction();
            bool pressed = state.IsPressed || state.IsKeyPressed;
            CornerRadii next = Profile(node, leading, pressed);
            Animated<CornerRadii> track = leading ? _primaryRadii : _trailingRadii;
            if (track.Target.Equals(next))
            {
                return;
            }
            if (node.WindowHost?.Clock.ReducesMotion == true)
            {
                track.SnapTo(next);
            }
            else _ = track.AnimateTo(next, MaterialMotion.EffectsDefault);
        }

        private CornerRadii ReadShape(Node node, bool leading)
        {
            bool rtl = node.IsRightToLeft;
            bool previous = leading ? _primaryRtl : _trailingRtl;
            Animated<CornerRadii> track = leading ? _primaryRadii : _trailingRadii;
            if (rtl != previous)
            {
                if (leading)
                {
                    _primaryRtl = rtl;
                }
                else _trailingRtl = rtl;
                track.SnapTo(Profile(node, leading, node.IsPressed));
            }
            return track.Value;
        }

        private CornerRadii Profile(Node node, bool leading, bool pressed)
        {
            float height = _metrics.Height;
            float outer = height / 2;
            MaterialSplitButtonMetrics tokens = MaterialSplitButtonMetrics.For(_size);
            float inner = tokens.InnerCorner;
            // Source: SplitButton.kt shapeByInteraction: pressedShape first, else checkedShape (CircleShape), else shape.
            // trailingButtonShapesInternal uses the rest and pressed inner corners; the pinned source never reads
            // InnerHoveredCornerCornerSize, so hovering must not move the shape.
            if (pressed)
            {
                inner = tokens.PressedInnerCorner;
            }
            else if (!leading && (_isExpanded?.Invoke() ?? _expandedState))
            {
                inner = height / 2;
            }
            bool startIsLeft = !node.IsRightToLeft;
            bool leftOuter = leading == startIsLeft;
            bool rightOuter = !leading == startIsLeft;
            return new CornerRadii(leftOuter ? outer : inner, rightOuter ? outer : inner,
                rightOuter ? outer : inner, leftOuter ? outer : inner);
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            // Keep the child roots' interactive envelope (48 px for the standard button factories).
            // Their own layout centres the token-sized visual inside that target. A custom Node may
            // still choose its own size, so only impose the split control's minimum target here.
            float targetHeight = MathF.Min(MaterialButton.TouchTargetSize, constraints.MaxHeight);
            var buttonConstraints = new Constraints(0, constraints.MaxWidth, targetHeight, constraints.MaxHeight);
            // Source: SplitButtonLayout measures the trailing button first, which gives it priority for width, and the
            // leading one in what is left. It evens their heights through intrinsic measurement, which a Fuju layout does
            // not have, so each keeps its own and both are centred.
            Size b = children[1].Measure(buttonConstraints);
            Size a = children[0].Measure(new Constraints(0, MathF.Max(0, constraints.MaxWidth - b.Width - _gap), targetHeight,
                constraints.MaxHeight));
            float height = MathF.Max(a.Height, b.Height);
            children[0].Place(0, (height - a.Height) / 2);
            children[1].Place(a.Width + _gap, (height - b.Height) / 2);
            return constraints.Constrain(new Size(a.Width + b.Width + _gap, height));
        }

        private sealed class StateObserver(Action changed) : Node
        {
            protected override void OnStateSourceChanged() => changed();
        }
    }
}
