using Fuju.Accessibility;
using Fuju.Animation;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>The standard or connected horizontal Material 3 button group.</summary>
/// <remarks>
/// Standard groups use the pinned 12 px gap and animate the pressed item's width by 15%, compressing its neighbours
/// by the same growth amount up to the 24 px compression limit. Connected groups use their 2 px gap and
/// asymmetric outer/inner corners; their interior corners morph from 8 px to 4 px while pressed. Standard bump uses
/// FastSpatial and snaps when the window reduces motion. Use <see cref="StandardWithOverflow(MaterialButtonGroupAction[])"/> when the caller
/// can provide an explicit menu action for each button that may move out of the visible row.
/// Source: androidx.compose.material3 1.5.0 ButtonGroup.kt, ButtonGroupSmallTokens.kt,
/// ConnectedButtonGroupSmallTokens.kt, ButtonDefaults.ContentPadding and FastSpatial motion.
/// </remarks>
public static class MaterialButtonGroup
{
    /// <summary>Builds a standard group with token spacing and the pressed-width bump.</summary>
    internal static Node Standard(params Node[] buttons) => Create(false, MaterialButtonSize.Small, buttons);

    /// <summary>
    /// Builds a Small standard group that moves trailing actions into a keyboard-operable menu when the row is too
    /// narrow. Each descriptor explicitly supplies the menu equivalent; the library never guesses an action from a Node.
    /// </summary>
    internal static Node StandardWithOverflow(params MaterialButtonGroupAction[] actions) =>
        StandardWithOverflow(actions, overflowIcon: null);

    /// <summary>The English label of the overflow trigger. The trigger and its tooltip use the current translation.</summary>
    public const string OverflowName = "More options";

    /// <summary>
    /// Builds a Small standard group that moves trailing actions into a keyboard-operable menu when the row is too
    /// narrow, drawing the trigger with <paramref name="overflowIcon"/> — Compose's default is <c>Icons.Filled.MoreVert</c>
    /// — or with the core's own dots when none is given.
    /// </summary>
    internal static Node StandardWithOverflow(MaterialButtonGroupAction[] actions, VectorPath? overflowIcon)
    {
        ArgumentNullException.ThrowIfNull(actions);
        if (actions.Length < 2)
        {
            throw new ArgumentException("A button group needs at least two actions.", nameof(actions));
        }
        var buttons = new Node[actions.Length];
        var seen = new HashSet<Node>(ReferenceEqualityComparer.Instance);
        for (int i = 0; i < actions.Length; i++)
        {
            buttons[i] = actions[i].Button ?? throw new ArgumentNullException(nameof(actions), "Each action needs a button.");
            if (actions[i].OverflowLabel is null || actions[i].OnOverflow is null)
                throw new ArgumentException("Each action needs a menu label and callback.", nameof(actions));
            if (!seen.Add(buttons[i]))
                throw new ArgumentException("Each action needs its own button node.", nameof(actions));
        }
        return new GroupLayout(buttons, connected: false, MaterialButtonSize.Small, selected: null, overflowActions: actions,
            overflowIcon: overflowIcon).Clip();
    }

    /// <summary>Builds a connected group at Small height.</summary>
    internal static Node Connected(params Node[] buttons) => Create(true, MaterialButtonSize.Small, buttons);

    /// <summary>Builds a connected group whose outer radius follows the given button height.</summary>
    internal static Node Connected(MaterialButtonSize size, params Node[] buttons) => Create(true, size, buttons);

    /// <summary>Builds a connected selection group with Material's full pill shape for selected items.</summary>
    internal static Node ConnectedToggle(params MaterialButtonGroupItem[] items) => ConnectedToggle(MaterialButtonSize.Small, items);

    /// <summary>Builds a connected selection group at the requested size.</summary>
    internal static Node ConnectedToggle(MaterialButtonSize size, params MaterialButtonGroupItem[] items)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (items.Length < 2)
        {
            throw new ArgumentException("A button group needs at least two items.", nameof(items));
        }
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
        if ((uint)size > (uint)MaterialButtonSize.XLarge)
        {
            throw new ArgumentOutOfRangeException(nameof(size));
        }
        if (buttons.Length < 2)
        {
            throw new ArgumentException("A button group needs at least two buttons.", nameof(buttons));
        }
        for (int i = 0; i < buttons.Length; i++)
        {
            ArgumentNullException.ThrowIfNull(buttons[i]);
        }
        return new GroupLayout(buttons, connected, size, selected);
    }

    private sealed class GroupLayout : Layout
    {
        private readonly Node[] _buttons;
        private readonly ActionSlot[] _slots;
        private readonly Animated<float>[] _bump;
        private readonly bool[] _held;
        private readonly bool[] _releasePending;
        private readonly float[] _widths;
        private readonly Size[] _natural;
        private bool _measuredNatural;
        private readonly bool _connected;
        private readonly float _gap;
        private readonly Node? _overflow;
        private readonly bool[] _shown;
        private readonly bool[] _wasFocusable;
        private readonly MaterialButtonGroupAction[]? _overflowActions;
        private int _focusReturnIndex = -1;
        private int _visibleCount = -1;

        public GroupLayout(Node[] buttons, bool connected, MaterialButtonSize size, Func<bool>[]? selected,
            MaterialButtonGroupAction[]? overflowActions = null, VectorPath? overflowIcon = null)
        {
            _buttons = buttons;
            _slots = new ActionSlot[buttons.Length];
            _connected = connected;
            _gap = connected ? MaterialButtonGroupTokens.ConnectedGap : MaterialButtonGroupTokens.StandardGap;
            _widths = new float[buttons.Length];
            _natural = new Size[buttons.Length];
            _shown = Enumerable.Repeat(true, buttons.Length).ToArray();
            _wasFocusable = new bool[buttons.Length];
            _overflowActions = overflowActions;
            MaterialButtonMetrics metrics = MaterialButtonMetrics.For(size);
            _bump = new Animated<float>[buttons.Length];
            _held = new bool[buttons.Length];
            _releasePending = new bool[buttons.Length];
            for (int i = 0; i < buttons.Length; i++)
            {
                _slots[i] = new ActionSlot(buttons[i]);
                AddChild(_slots[i]);
                _bump[i] = Animated.Create(0f);
                int index = i;
                Binding<float>.Start(this, () => _bump[index].Value, (node, _) => ((GroupLayout)node).BumpMoved(index));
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
            if (overflowActions is { Length: > 0 })
            {
                // ButtonGroupDefaults.OverflowIndicator: a filled icon button whose content description is the
                // "More options" string, inside a plain tooltip with that text. The reference draws Icons.Filled.MoreVert;
                // the icon is a caller's choice here, so that this package need not depend on an icon set.
                _overflow = MaterialIconButton.Filled(OverflowName, overflowIcon ?? Glyphs.More, static () => { })
                    .MenuFlyout(CreateOverflowEntries)
                    .AccessibleName(static () => MaterialText.ButtonGroupMoreOptions)
                    .ToolTip(static () => UI.Text(static () => MaterialText.ButtonGroupMoreOptions).Wrap())
                    .Focusable(false)
                    .AccessibilityHidden();
                AddChild(_overflow);
            }
        }

        private MenuEntry[] CreateOverflowEntries()
        {
            MaterialButtonGroupAction[]? actions = _overflowActions;
            if (actions is null)
            {
                return [];
            }
            List<MenuEntry> entries = [];
            for (int i = 0; i < actions.Length; i++)
            {
                if (_shown[i])
                {
                    continue;
                }
                int index = i;
                entries.Add(MenuFlyoutItem(actions[index].OverflowLabel, actions[index].OnOverflow,
                    default, string.Empty, () => _buttons[index].IsEnabled));
            }
            return entries.ToArray();
        }

        private bool _overflowShown;

        // Source: ButtonGroup.kt, EnlargeOnPressNode: a press animates the item's progress to 1; a release first waits
        // `waitUntil { pressedAnimatable.value > 0.75f }` and only then animates it back to 0, so a quick click still
        // shows most of the bump. waitUntil also gives up after MAX_WAIT_TIME_MILLIS (1 s), which a spring that settles
        // in a fraction of that never reaches; here a progress that stops short of the threshold is released too.
        private const float ReleaseThreshold = 0.75f;

        private void Pressed(int index, bool pressed)
        {
            if (_connected)
            {
                return;
            }
            if (pressed == _held[index])
            {
                return;
            }
            _held[index] = pressed;
            if (WindowHost?.Clock.ReducesMotion == true)
            {
                _releasePending[index] = false;
                _bump[index].SnapTo(pressed ? 1 : 0);
                InvalidateLayout();
                return;
            }
            if (pressed)
            {
                _releasePending[index] = false;
                _ = _bump[index].AnimateTo(1, MaterialMotionTokens.SpatialFast.At(this));
            }
            else if (_bump[index].Value > ReleaseThreshold || !_bump[index].IsRunning)
            {
                _ = _bump[index].AnimateTo(0, MaterialMotionTokens.SpatialFast.At(this));
            }
            else
            {
                _releasePending[index] = true;
            }
            InvalidateLayout();
        }

        /// <summary>Runs as an item's progress moves: lays the row out again and lets a waiting release go.</summary>
        private void BumpMoved(int index)
        {
            if (_releasePending[index] && (_bump[index].Value > ReleaseThreshold || !_bump[index].IsRunning))
            {
                _releasePending[index] = false;
                _ = _bump[index].AnimateTo(0, MaterialMotionTokens.SpatialFast.At(this));
            }
            InvalidateLayout();
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            int count = _buttons.Length;
            float[] widths = _widths;
            float total = 0;
            float height = 0;
            // A child is measured once a pass. While a press bump plays, each action is measured at its bumped width, which
            // is worked out from the natural widths of the last pass with no bump; otherwise each is measured at its natural
            // width, which is then its width.
            bool bumping = false;
            if (!_connected && _measuredNatural)
                for (int i = 0; i < count && !bumping; i++)
                    bumping = _bump[i].Value > 0;
            for (int i = 0; i < count; i++)
            {
                Size natural = bumping ? _natural[i]
                    : _natural[i] = children[i].Measure(new Constraints(0, float.PositiveInfinity, constraints.MinHeight, constraints.MaxHeight));
                widths[i] = natural.Width;
                total += natural.Width;
                height = MathF.Max(height, natural.Height);
            }

            int visibleCount = count;
            Size overflowSize = default;
            if (_overflow is not null)
            {
                overflowSize = children[count].Measure(new Constraints(0, constraints.MaxWidth, constraints.MinHeight, constraints.MaxHeight));
                float maxWidth = constraints.MaxWidth;
                if (!float.IsPositiveInfinity(maxWidth))
                {
                    float required = total + _gap * Math.Max(0, count - 1);
                    if (required > maxWidth)
                    {
                        visibleCount = 0;
                        float used = overflowSize.Width;
                        while (visibleCount < count)
                        {
                            float next = widths[visibleCount] + _gap;
                            if (used + next > maxWidth)
                            {
                                break;
                            }
                            used += next;
                            visibleCount++;
                        }
                    }
                }
            }
            bool overflowShown = visibleCount < count;
            bool hiddenSetChanged = _visibleCount != visibleCount;
            _visibleCount = visibleCount;
            bool returnFromOverflow = !overflowShown && _overflow is { IsFocused: true };
            if (_overflowShown != overflowShown)
            {
                _overflowShown = overflowShown;
                if (overflowShown)
                    _overflow?.Focusable(true).AccessibilityHidden(false);
            }
            for (int i = 0; i < count; i++)
            {
                bool shown = i < visibleCount;
                if (_shown[i] != shown)
                {
                    _shown[i] = shown;
                    if (!shown)
                    {
                        _wasFocusable[i] = _buttons[i].IsFocusable;
                        if (_buttons[i].IsFocused && _overflow is { IsFocusable: true })
                        {
                            _focusReturnIndex = i;
                            _overflow.Focus();
                        }
                        _buttons[i].Focusable(false);
                        _slots[i].SetHidden(true);
                    }
                    else
                    {
                        _buttons[i].Focusable(_wasFocusable[i]);
                        _slots[i].SetHidden(false);
                        if (_overflow is { IsFocused: true } && _focusReturnIndex == i)
                        {
                            _buttons[i].Focus();
                            _focusReturnIndex = -1;
                        }
                    }
                }
            }

            if (!overflowShown)
            {
                if (returnFromOverflow && _overflow is { IsFocused: true })
                {
                    int restoreIndex = _focusReturnIndex >= 0 && _focusReturnIndex < count
                        ? _focusReturnIndex
                        : Array.FindIndex(_buttons, static button => button.IsFocusable);
                    if (restoreIndex >= 0)
                    {
                        _buttons[restoreIndex].Focus();
                    }
                    _focusReturnIndex = -1;
                }
                _overflow?.Focusable(false).AccessibilityHidden(true);
            }

            if (hiddenSetChanged)
                CloseOverflowMenuIfOpen();

            if (!_connected)
            {
                int bumpCount = overflowShown ? visibleCount : count;
                for (int i = 0; i < bumpCount; i++)
                {
                    float progress = _bump[i].Value;
                    if (progress <= 0)
                    {
                        continue;
                    }
                    // Source: ButtonGroup.kt, the measure policy's "expand and compress logic": a middle item grows by
                    // up to half its expanded ratio on each side and an end item by its whole ratio on one, each side
                    // limited by the neighbour's compression limit and by the neighbour's width.
                    if (i > 0 && i < bumpCount - 1)
                    {
                        float target = progress * MathF.Min(MaterialButtonGroupTokens.ExpandedRatio * widths[i] / 2,
                            MaterialButtonGroupTokens.CompressionLimit);
                        float before = MathF.Min(target, widths[i - 1]);
                        float after = MathF.Min(target, widths[i + 1]);
                        widths[i - 1] -= before;
                        widths[i + 1] -= after;
                        widths[i] += before + after;
                    }
                    else
                    {
                        if (bumpCount < 2)
                        {
                            continue;
                        }
                        int neighbor = i == 0 ? 1 : i - 1;
                        float growth = MathF.Min(
                            progress * MathF.Min(MaterialButtonGroupTokens.ExpandedRatio * widths[i], MaterialButtonGroupTokens.CompressionLimit),
                            widths[neighbor]);
                        widths[neighbor] -= growth;
                        widths[i] += growth;
                    }
                }
            }

            // The actions in the row first, so that the row's width is known, then whatever it does not show — the
            // actions that moved into the menu, and the trigger when the row needs none — past that width, where the
            // group's clip hides them. Nothing hidden is therefore drawn over the row.
            float x = 0;
            _measuredNatural |= !bumping;
            for (int i = 0; i < count; i++)
            {
                Size child = bumping
                    ? children[i].Measure(new Constraints(widths[i], widths[i], constraints.MinHeight, constraints.MaxHeight))
                    : children[i].Size;
                height = MathF.Max(height, child.Height);
                if (i >= visibleCount)
                    continue;
                children[i].Place(x, 0);
                x += widths[i] + (i + 1 < visibleCount || overflowShown ? _gap : 0);
            }

            // Past the row and past the room the group was given, so that a group wider than its content — one given a
            // fixed width, as the gallery's narrow example is — still clips what it does not show.
            float hiddenX = float.IsPositiveInfinity(constraints.MaxWidth)
                ? x + _gap
                : MathF.Max(x, constraints.MaxWidth) + _gap;
            for (int i = visibleCount; i < count; i++)
            {
                children[i].Place(hiddenX, 0);
                hiddenX += widths[i] + _gap;
            }

            if (_overflow is not null)
            {
                if (overflowShown)
                {
                    children[count].Place(x, 0);
                    x += overflowSize.Width;
                    height = MathF.Max(height, overflowSize.Height);
                }
                else
                {
                    children[count].Place(MathF.Max(x, hiddenX), 0);
                }
            }
            float naturalWidth = _overflow is null ? total + _gap * (count - 1) : x;
            return constraints.Constrain(new Size(MathF.Max(x, naturalWidth), height));
        }

        private void CloseOverflowMenuIfOpen()
        {
            if (_overflow is null || WindowHost is not { } host)
            {
                return;
            }
            if (MenuBehaviour.Of(_overflow) is { } menu)
            {
                menu.Close();
                return;
            }
            ISemanticBehaviour? behavior = _overflow.SemanticBehaviour;
            if (behavior is null)
            {
                return;
            }
            foreach (WindowHost popupHost in host.OpenPopupHosts.ToArray())
            {
                PopupNode? popup = popupHost.Root is { } root ? PopupNode.Of(root) : null;
                if (popup is not null && ReferenceEquals(popup.Behaviour, behavior))
                    popup.Close();
            }
        }

        private static Action<bool>? InstallConnectedCorners(Node button, int index, int count, float height, Func<bool>? isSelected)
        {
            bool currentSelected = isSelected?.Invoke() ?? false;
            var radii = Animated.Create(Shape(false, false, currentSelected));
            bool currentPressed = false;
            bool currentRtl = button.IsRightToLeft;
            float currentOuter = Outer();
            float Outer()
            {
                float surfaceHeight = button.Children.Length > 0 ? button.Children[0].Bounds.Height : 0;
                return surfaceHeight > 0 ? surfaceHeight / 2 : height / 2;
            }

            CornerRadii Shape(bool isPressed, bool rtl, bool selected)
            {
                float outer = Outer();
                // Source: ToggleButton.kt, shapeByInteraction: the pressed shape first, then the checked one, so a
                // selected segment squares its inner corners while it is pressed.
                if (selected && !isPressed)
                {
                    return new CornerRadii(outer);
                }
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
                // Read the live selection: the press/release observer can run before the selection binding, and a stale
                // rest target there would move the shape the wrong way before the selected shape takes over.
                CornerRadii target = Shape(currentPressed, rtl, isSelected?.Invoke() ?? currentSelected);
                float outer = Outer();
                if (outer != currentOuter)
                {
                    // The surface's height settled (or changed): the outer pills must match it in this frame.
                    currentOuter = outer;
                    radii.SnapTo(target);
                }
                else if (rtl != currentRtl)
                {
                    currentRtl = rtl;
                    radii.SnapTo(target);
                }
                else if (!radii.IsRunning && !radii.Target.Equals(target))
                {
                    if (button.WindowHost?.Clock.ReducesMotion == true)
                        radii.SnapTo(target);
                    else _ = radii.AnimateTo(target, MaterialMotionTokens.SpatialFast.At(button));
                }
                return radii.Value;
            };
            MaterialButton.SetGroupShape(button, read);
            MaterialIconButton.SetGroupShape(button, read);
            button.AddInteractionFollower(new ShapeObserver(button, () =>
            {
                NodeInteraction state = button.GetInteraction();
                bool pressed = (state.IsPressed || state.IsKeyPressed) && button.IsEnabled;
                bool rtl = button.IsRightToLeft;
                if (pressed == currentPressed && rtl == currentRtl)
                {
                    return;
                }
                currentPressed = pressed;
                currentRtl = rtl;
                // The selection may have changed in this same frame; use it now rather than the cached value.
                CornerRadii next = Shape(pressed, rtl, isSelected?.Invoke() ?? currentSelected);
                if (button.WindowHost?.Clock.ReducesMotion == true)
                {
                    radii.SnapTo(next);
                }
                else _ = radii.AnimateTo(next, MaterialMotionTokens.SpatialFast.At(button));
            }));

            if (isSelected is null)
            {
                return null;
            }
            return selected =>
            {
                if (selected == currentSelected)
                {
                    return;
                }
                currentSelected = selected;
                CornerRadii next = Shape(currentPressed, currentRtl, selected);
                if (button.WindowHost?.Clock.ReducesMotion == true)
                {
                    radii.SnapTo(next);
                }
                else _ = radii.AnimateTo(next, MaterialMotionTokens.SpatialFast.At(button));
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

        /// <summary>
        /// Follows the button's press. A release is applied one frame later: the click that selects the toggle runs
        /// after the interaction release, so applying the release shape in the same event would move the corner back
        /// toward the unselected rest before the selected shape takes over — the visible twitch on a connected toggle.
        /// </summary>
        private sealed class ShapeObserver(Node button, Action changed) : Node, IAnimator
        {
            private bool _pending;
            private WindowHost? _host;

            protected override void OnStateSourceChanged()
            {
                NodeInteraction state = button.GetInteraction();
                bool pressed = (state.IsPressed || state.IsKeyPressed) && button.IsEnabled;
                if (!pressed && button.WindowHost is { } host)
                {
                    _pending = true;
                    _host = host;
                    host.WakeAt(this, host.Clock.Now + TimeSpan.FromTicks(1)); // Ours: the next frame, after the click has selected the toggle.
                    return;
                }

                if (button.WindowHost is { } active)
                {
                    active.CancelWake(this);
                }
                _host = null;
                _pending = false;
                changed();
            }

            bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
            {
                if (!_pending)
                {
                    return false;
                }
                _pending = false;
                _host = null;
                changed();
                return false;
            }

            protected override void OnUnmount()
            {
                _host?.CancelWake(this);
                _host = null;
                _pending = false;
                base.OnUnmount();
            }
        }

        private sealed class ActionSlot : Layout
        {
            public ActionSlot(Node button) => AddChild(button);

            public void SetHidden(bool hidden) => this.AccessibilityHidden(hidden);

            protected override Size Arrange(LayoutChildren children, Constraints constraints)
            {
                if (children.Count == 0)
                {
                    return default;
                }
                Size size = children[0].Measure(constraints);
                children[0].Place(0, 0);
                return size;
            }
        }
    }
}
