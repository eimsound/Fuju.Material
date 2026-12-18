using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>A caller-controlled expandable FAB menu whose toggle morphs and whose items appear one after another.</summary>
/// <remarks>Source: FloatingActionButtonMenu.kt, FloatingActionButtonMenu, FloatingActionButtonMenuItemColumn and ToggleFloatingActionButton.</remarks>
public sealed class MaterialFabMenuNode : Layout
{
    // Source: FloatingActionButtonMenu.kt, FabMenuButtonPaddingBottom.
    private const float ButtonBottom = 16;
    // Source: FloatingActionButtonMenu.kt, FabMenuPaddingBottom (FabMenuBaselineTokens.CloseButtonBetweenSpace).
    private const float ButtonGap = 8;
    // Source: FloatingActionButtonMenu.kt, FabMenuItemSpacingVertical (FabMenuBaselineTokens.ListItemBetweenSpace).
    private const float ItemGap = 4;
    private static readonly WindowExtensionSlot<OpenMenus> Menus = new();
    private readonly Signal<bool> _expanded;
    private readonly Func<bool> _readExpanded;
    private readonly Action<bool> _changed;
    private readonly Func<Action, Node>[] _items;
    private readonly FabToggle _toggle;
    private readonly MenuHost _menu;
    private readonly Signal<int> _itemsVersion = new(0);
    private ItemSlot[]? _slots;
    private ItemColumn? _column;
    private Animated<float>? _stagger;
    private Effect? _staggerEffect, _itemsEffect;
    private float _staggerValue;
    private readonly Scope _bindingScope;

    internal MaterialFabMenuNode(Func<bool> expanded, Action<bool> changed, string name, VectorPath openIcon, VectorPath closeIcon,
        MaterialFabMenuSize toggleSize, Func<Action, Node>[] items)
    {
        _readExpanded = expanded;
        _expanded = new Signal<bool>(expanded());
        _changed = changed;
        _items = items;
        _toggle = new FabToggle(() => IsExpanded, SetExpanded, name, openIcon, closeIcon, toggleSize, menu: true);
        // Source: FloatingActionButtonMenu.kt, FabMenuPaddingHorizontal.
        this.Padding(new Insets(16, 0, 16, 0));
        _menu = new MenuHost();
        AddChild(_menu);
        _staggerValue = IsExpanded ? items.Length : 0;
        if (IsExpanded)
            EnsureItems(shown: true);
        AddChild(Toggle);
        this.OnControlKeyDown(OnKeyDown, first: true);
        WireToggle(Toggle);
        _bindingScope = new Scope(Scope.Current, this);
        _bindingScope.Run(() => Effect.Start(() =>
        {
            bool value = _readExpanded();
            if (value != _expanded.Peek())
                ApplyExpandedState(value);
        }));
    }

    /// <summary>The FAB toggle button: one node for the menu's life, which morphs between its two states.</summary>
    public Node Toggle => _toggle.Button;
    /// <summary>Whether the menu is expanded.</summary>
    public bool IsExpanded => _expanded.Value;
    /// <summary>
    /// Progress of the toggle's morph, zero collapsed and one expanded. It follows a spring, so it passes one
    /// before it settles there.
    /// </summary>
    public float ExpansionProgress => _toggle.CheckedProgress;
    /// <summary>Requests a state change, which the toggle and the items animate to.</summary>
    public void SetExpanded(bool expanded)
    {
        if (!IsEffectivelyEnabled || IsExpanded == expanded)
        {
            return;
        }
        _changed(expanded);
        ApplyExpandedState(expanded);
    }

    private void ApplyExpandedState(bool expanded)
    {
        if (_expanded.Peek() == expanded)
        {
            return;
        }
        Node? focused = WindowHost?.FocusedNode;
        bool returnFocus = !expanded && focused is not null && IsAncestorOrSelf(focused);
        _expanded.Value = expanded;
        ObservePresses(expanded);
        _toggle.Update();
        bool animate = WindowHost is { IsShowing: true } host && !host.Clock.ReducesMotion;

        if (expanded)
            EnsureItems(shown: false);
        float shownTarget = expanded ? _items.Length : 0;
        // Source: FloatingActionButtonMenu.kt, FloatingActionButtonMenuItemColumn: the count of shown items is an
        // Animatable<Int> on MotionSchemeKeyTokens.SlowEffects with visibilityThreshold = 1, so that the last item does
        // not wait for the spring to settle. A spring that starts within its threshold of the target is there at once,
        // as Compose's is.
        Spring slow = MaterialMotionTokens.EffectsSlow.At(this);
        var staggerSpring = new Spring(slow.Stiffness, slow.DampingRatio, 1);
        if (_stagger is { } stagger && animate && MathF.Abs(shownTarget - _staggerValue) > staggerSpring.Threshold)
            _ = stagger.AnimateTo(shownTarget, staggerSpring);
        else if (_stagger is { } snapped && animate)
            snapped.SnapTo(shownTarget);
        else
        {
            _stagger?.SnapTo(shownTarget);
            ApplyStagger(shownTarget, snap: true);
        }

        if (returnFocus)
            Toggle.Focus();
    }

    /// <summary>Builds the items for an expansion; they stay until the last has faded after a collapse.</summary>
    private void EnsureItems(bool shown)
    {
        if (_slots is not null)
            return;
        var slots = new ItemSlot[_items.Length];
        AnimationClock? clock = _stagger is null ? null : WindowHost?.Clock;
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i] = new ItemSlot(_items[i](AfterSelection), shown);
            if (clock is not null)
                slots[i].StartMotion(clock);
        }
        _slots = slots;
        _column = new ItemColumn(slots, _toggle.InitialSize);
        // Source: FloatingActionButtonMenu.kt, FloatingActionButtonMenuItemColumn: clipToBounds, and
        // verticalScroll(enabled = expanded) when the items are taller than the room, so that a menu that is closing
        // no longer scrolls.
        // Ours: Fuju's scroll view cannot be told to stop taking the wheel, so the wheel over a closing menu is taken
        // here and goes nowhere, where Compose would leave it to a scrolling ancestor.
        ScrollViewNode scroll = ScrollView(_column, ScrollAxes.Vertical).ScrollBars(false).Clip();
        scroll.OnScroll(e => e.Handled |= !_expanded.Peek(), first: true);
        _menu.SetContent(scroll);
        _itemsVersion.Value++;
    }

    private void RemoveItems()
    {
        if (_slots is not { } slots)
            return;
        foreach (ItemSlot slot in slots)
            slot.StopMotion();
        _slots = null;
        _column = null;
        _menu.SetContent(null);
        _itemsVersion.Value++;
    }

    /// <summary>Shows the items the stagger has reached and hides the others.</summary>
    private void ApplyStagger(float value, bool snap)
    {
        if (_slots is not { } slots)
            return;
        // Source: VectorConverters.kt, IntToVector: the animated Int is the spring's value truncated.
        // FloatingActionButtonMenu.kt, FloatingActionButtonMenuItemColumn: itemVisible = index >= itemCount - value,
        // so the item nearest the button comes first and the furthest leaves first.
        _staggerValue = value;
        int shown = (int)value;
        for (int i = 0; i < slots.Length; i++)
            slots[i].SetShown(i >= slots.Length - shown, snap);
        if (snap)
        {
            _column?.Refresh();
            RemoveItemsWhenGone();
        }
    }

    private void RemoveItemsWhenGone()
    {
        if (_expanded.Peek() || _slots is not { } slots)
            return;
        foreach (ItemSlot slot in slots)
            if (slot.Shown || slot.Alpha != 0)
                return;
        RemoveItems();
    }

    // Ours: a press on a non-focusable surface may leave focus where it is. Observe it in the window
    // before dispatch so that the original target still gets the press, even if it handles it itself.
    private void ObservePresses(bool open)
    {
        if (WindowHost is not { } window)
            return;
        if (open)
            window.GetOrCreateExtension(Menus, static host => new OpenMenus(host)).Active.Add(this);
        else if (window.GetExtension(Menus) is { } menus && menus.Active.Remove(this) && menus.Active.Count == 0)
            window.SetExtension(Menus, null);
    }

    private sealed class OpenMenus(WindowHost window) : WindowExtension
    {
        internal readonly List<MaterialFabMenuNode> Active = [];

        public override void OnPointerPressed(in PointerEvent pointerEvent)
        {
            Node? hit = window.HitTest(pointerEvent.Position);
            // A callback may open or remove other menus. Snapshot only when there is more than one.
            if (Active.Count == 1)
                DismissOutside(Active[0], hit);
            else
                foreach (MaterialFabMenuNode menu in Active.ToArray())
                    DismissOutside(menu, hit);
        }

        private void DismissOutside(MaterialFabMenuNode menu, Node? hit)
        {
            if (menu.WindowHost == window && menu.IsEffectivelyVisible && !menu.IsAncestorOrSelf(hit))
                menu.SetExpanded(false);
        }
    }

    /// <inheritdoc/>
    protected override void OnMount()
    {
        ObservePresses(IsExpanded);
        _toggle.Mount(WindowHost?.Clock);
        AnimationClock? clock = WindowHost?.Clock;
        if (IsExpanded)
            EnsureItems(shown: true);
        Animated<float> stagger = Animated.Create(IsExpanded ? _items.Length : 0f, clock);
        _stagger = stagger;
        if (_slots is { } existing && clock is not null)
            foreach (ItemSlot slot in existing)
                slot.StartMotion(clock);
        _staggerEffect = Effect.Start(() => ApplyStagger(stagger.Value, snap: false));
        _itemsEffect = Effect.Start(() =>
        {
            _ = _itemsVersion.Value;
            if (_slots is not { } slots)
                return;
            bool changed = false;
            foreach (ItemSlot slot in slots)
                changed |= slot.FollowMotion();
            if (changed)
                _column?.Refresh();
            RemoveItemsWhenGone();
        });
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        ObservePresses(false);
        _toggle.Unmount();
        _staggerEffect?.Dispose();
        _staggerEffect = null;
        _itemsEffect?.Dispose();
        _itemsEffect = null;
        _stagger?.Stop();
        _stagger = null;
        ApplyStagger(IsExpanded ? _items.Length : 0, snap: true);
        if (_slots is { } slots)
            foreach (ItemSlot slot in slots)
                slot.StopMotion();
        _bindingScope.Dispose();
    }

    private void AfterSelection()
    {
        SetExpanded(false);
        Toggle.Focus();
    }

    private void WireToggle(Node toggle)
    {
        toggle.OnControlKeyDown(OnKeyDown, first: true);
        toggle.OnFocusChanged(OnToggleFocusChanged);
    }

    private void OnToggleFocusChanged(bool focused)
    {
        if (!focused && IsExpanded && !IsAncestorOrSelf(WindowHost?.FocusedNode))
            SetExpanded(false);
    }

    private void OnKeyDown(KeyEventArgs e)
    {
        if (!e.Handled && e.Key.Named == NamedKey.Escape && IsExpanded)
        {
            SetExpanded(false);
            Toggle.Focus();
            e.Handled = true;
        }
        else if (!e.Handled && IsExpanded && ReferenceEquals(e.Target, Toggle) &&
            (e.Key.Named == NamedKey.ArrowDown || (e.Key.Named == NamedKey.Tab && (e.Modifiers & KeyModifiers.Shift) == 0)) &&
            FocusFirstMenuItem(_menu))
            e.Handled = true;
    }

    private static bool FocusFirstMenuItem(Node node)
    {
        ReadOnlySpan<Node> children = node.Children;
        for (int i = 0; i < children.Length; i++)
        {
            if (FocusFirstMenuItem(children[i]))
                return true;
            if (children[i].IsFocusable && children[i].Focus())
                return true;
        }
        return false;
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        // A child that is not visible is not among the children, so the item column and the toggle are found by
        // their nodes; each is measured once.
        int menuIndex = -1, toggleIndex = -1;
        for (int i = 0; i < children.Count; i++)
        {
            if (ReferenceEquals(children[i].Node, _menu))
                menuIndex = i;
            else if (ReferenceEquals(children[i].Node, Toggle))
                toggleIndex = i;
        }

        // Source: FloatingActionButtonMenu.kt, FloatingActionButtonMenu's measure policy: both take the parent's
        // constraints, the menu is as tall as the taller of the items' column and the button with its bottom
        // padding, and both sit at the end. The column keeps room under its items for the button, which lies over it.
        // ToggleFloatingActionButton: the button is a Box of its closed size, Modifier.size(initialSize) with
        // contentAlignment = TopEnd, around the container, which is laid out at containerSize(checkedProgress); a
        // medium or large toggle so shrinks towards its top end corner as it opens. A toggle the caller has hidden
        // leaves that room, as the Box of a fixed size does.
        float box = _toggle.InitialSize;
        Size toggle = toggleIndex >= 0
            ? children[toggleIndex].Measure(new Constraints(0, float.PositiveInfinity, 0, float.PositiveInfinity))
            : default;
        float maxMenuHeight = constraints.MaxHeight;
        // Ours: a parent that scrolls gives no height limit, and Compose's column would then never scroll; the
        // column is kept within the window, less 16 px at each end, so that every item can still be reached.
        if (WindowHost is { } host)
            maxMenuHeight = MathF.Min(maxMenuHeight, MathF.Max(0, host.Size.Height - 32));
        Size menu = menuIndex >= 0
            ? children[menuIndex].Measure(new Constraints(0, constraints.MaxWidth, 0, maxMenuHeight))
            : default;
        float width = MathF.Max(box, menu.Width);
        float height = MathF.Max(box + ButtonBottom, menu.Height);
        Size size = constraints.Constrain(new Size(width, height));
        if (menuIndex >= 0)
            children[menuIndex].Place(MathF.Max(0, size.Width - menu.Width), 0);
        if (toggleIndex >= 0)
            children[toggleIndex].Place(MathF.Max(0, size.Width - toggle.Width), size.Height - box - ButtonBottom);
        return size;
    }

    /// <summary>Holds the scrolling column of items while there are any, and is empty otherwise.</summary>
    private sealed class MenuHost : Layout
    {
        public void SetContent(Node? content)
        {
            if (Children.Length > 0)
                RemoveChildAt(0);
            if (content is not null)
                AddChild(content);
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            if (children.Count == 0)
                return default;
            Size size = children[0].Measure(constraints);
            children[0].Place(0, 0);
            return size;
        }
    }

    /// <summary>The items in a column, each at the end edge, with room under them for the toggle.</summary>
    private sealed class ItemColumn : Layout
    {
        private readonly ItemSlot[] _slots;
        private readonly float[] _widths, _heights;
        private readonly float _buttonHeight;

        public ItemColumn(ItemSlot[] slots, float buttonHeight)
        {
            _slots = slots;
            _buttonHeight = buttonHeight;
            _widths = new float[slots.Length];
            _heights = new float[slots.Length];
            foreach (ItemSlot slot in slots)
                AddChild(slot);
        }

        public void Refresh() => InvalidateLayout();

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            // Source: FloatingActionButtonMenu.kt, FloatingActionButtonMenuItemColumn's measure policy: the column
            // is as wide as its widest item and, as soon as one item shows, as tall as all of them with their
            // spacing and the room for the button; with none showing its height is zero.
            float width = 0, height = 0;
            bool any = false;
            for (int i = 0; i < children.Count; i++)
            {
                Size item = children[i].Measure(new Constraints(0, constraints.MaxWidth, 0, float.PositiveInfinity));
                _widths[i] = item.Width;
                _heights[i] = item.Height;
                width = MathF.Max(width, item.Width);
                height += item.Height;
                any |= _slots[i].Alpha != 0;
            }
            if (children.Count > 1)
                height += ItemGap * (children.Count - 1);
            // Source: bottomPadding = buttonHeight + FabMenuButtonPaddingBottom + FabMenuPaddingBottom, where the
            // button's height is that of the toggle's box, its closed size.
            height += _buttonHeight + ButtonBottom + ButtonGap;
            float y = 0;
            for (int i = 0; i < children.Count; i++)
            {
                children[i].Place(width - _widths[i], y);
                y += _heights[i] + ItemGap;
            }
            return new Size(MathF.Min(width, constraints.MaxWidth), any ? height : 0);
        }
    }

    /// <summary>One item's place in the column: it holds the item's size, width and alpha while the item comes and goes.</summary>
    private sealed class ItemSlot : Layout
    {
        private readonly Node _item;
        private readonly MaterialFabMenu.ItemContent? _content;
        private readonly Signal<float> _opacity;
        private readonly Signal<bool> _hidden;
        private Animated<float>? _widthSpring, _alphaSpring;
        private Size _natural;
        private float _width;
        private bool _measured, _wasShown;

        public ItemSlot(Node item, bool shown)
        {
            _item = item;
            _content = MaterialFabMenu.ContentOf(item);
            Shown = _wasShown = shown;
            _width = Alpha = shown ? 1 : 0;
            _opacity = new Signal<float>(Alpha);
            if (_content is not null)
                _content.Progress = _width;
            else
                ClipsContent = true; // Ours: an item that is not MaterialUI.FabMenuItem's is cut at the slot's edge as it grows.
            AddChild(item);
            // Source: FloatingActionButtonMenu.kt, FloatingActionButtonMenuItem: placeWithLayer { alpha = alphaAnim.value }.
            this.Opacity(_opacity);
            _hidden = new Signal<bool>(Alpha == 0);
            this.AccessibilityHidden(_hidden);
        }

        /// <summary>Whether the stagger has reached this item.</summary>
        public bool Shown { get; private set; }
        /// <summary>The item's alpha; an item at zero is not there, as Compose does not place it.</summary>
        public float Alpha { get; private set; }

        public void StartMotion(AnimationClock clock)
        {
            _widthSpring ??= Animated.Create(_width, clock);
            _alphaSpring ??= Animated.Create(Alpha, clock);
        }

        public void StopMotion()
        {
            _widthSpring?.Stop();
            _widthSpring = null;
            _alphaSpring?.Stop();
            _alphaSpring = null;
        }

        public void SetShown(bool shown, bool snap)
        {
            if (Shown == shown && !snap)
                return;
            Shown = shown;
            _wasShown |= shown;
            float target = shown ? 1 : 0;
            if (shown && Children.Length == 0)
                AddChild(_item);
            if (snap || _widthSpring is null || _alphaSpring is null)
            {
                _widthSpring?.SnapTo(target);
                _alphaSpring?.SnapTo(target);
                Apply(target, target);
            }
            else
            {
                // Source: FloatingActionButtonMenu.kt, FloatingActionButtonMenuItem: widthAnim on
                // MotionSchemeKeyTokens.FastSpatial and alphaAnim on FastEffects.
                _ = _widthSpring.AnimateTo(target, MaterialMotionTokens.SpatialFast.At(this));
                _ = _alphaSpring.AnimateTo(target, MaterialMotionTokens.EffectsFast.At(this));
            }
        }

        /// <summary>Takes the springs' values; true when the column has to be laid out again.</summary>
        public bool FollowMotion() =>
            _widthSpring is { } width && _alphaSpring is { } alpha && Apply(width.Value, alpha.Value);

        private bool Apply(float width, float alpha)
        {
            bool wasThere = Alpha != 0;
            bool changed = false;
            if (_width != width)
            {
                _width = width;
                if (_content is not null)
                    _content.Progress = width;
                InvalidateLayout();
                changed = true;
            }
            if (Alpha != alpha)
            {
                Alpha = alpha;
                _opacity.Value = Math.Clamp(alpha, 0, 1);
                _hidden.Value = alpha == 0;
                changed |= wasThere != (alpha != 0);
            }
            // Source: FloatingActionButtonMenu.kt, MenuItemVisibilityModifier: an item at alpha zero is not placed and
            // its semantics are cleared. Here it is hidden from accessibility and the pointer, and once it has faded
            // out it leaves the tree until it is shown again.
            // Ours: an item that has not come yet stays in the tree, so that the key that moves focus from the toggle
            // to the first item just after the menu opens finds it, as Compose's focusRequester does.
            if (alpha == 0 && !Shown && _wasShown && _measured && Children.Length > 0)
            {
                RemoveChildAt(0);
                changed = true;
            }
            return changed;
        }

        protected override bool HitsContent(float x, float y) => false;

        protected override Node? HitTestChildren(float x, float y) => Alpha == 0 ? null : base.HitTestChildren(x, y);

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            float progress = MathF.Max(_width, 0);
            if (children.Count == 0)
                return new Size(MathF.Min(_natural.Width * progress, constraints.MaxWidth), _natural.Height);

            Size item = children[0].Measure(new Constraints(0, constraints.MaxWidth, 0, constraints.MaxHeight));
            _measured = true;
            if (_content is { } content)
            {
                // MaterialUI.FabMenuItem's pill grows by itself, from its end edge.
                _natural = new Size(content.Natural.Width, item.Height);
                children[0].Place(0, 0);
                return item;
            }

            // Source: FloatingActionButtonMenu.kt, FloatingActionButtonMenuItem: the content is laid out at
            // width * max(widthAnim, 0) and aligned to the end, so it is uncovered from its end edge.
            _natural = item;
            float width = MathF.Min(item.Width * progress, constraints.MaxWidth);
            children[0].Place(width - item.Width, 0);
            return new Size(width, item.Height);
        }
    }
}
