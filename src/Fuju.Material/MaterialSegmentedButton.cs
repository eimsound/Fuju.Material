using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Outlined Material 3 segmented button groups for exclusive and independent selection.</summary>
/// <remarks>Source: pinned Compose Material3 1.5.0 at 919e948eaa351c590e7e6fc89d4014fad7a6e78c, SegmentedButton.kt and OutlinedSegmentedButtonTokens.kt.</remarks>
public static class MaterialSegmentedButton
{
    /// <summary>Compose's outlined segmented button visual height.</summary>
    public const float Height = 40;
    /// <summary>Compose's minimum button width.</summary>
    public const float MinimumWidth = 58;
    /// <summary>The minimum pointer and touch target height.</summary>
    public const float TouchTargetHeight = 48;
    /// <summary>Compose's selected icon size.</summary>
    public const float IconSize = 18;
    /// <summary>Compose's icon and label spacing.</summary>
    public const float IconGap = 8;
    /// <summary>Compose's adjacent outline overlap.</summary>
    public const float BorderWidth = 1;
    /// <summary>Compose's horizontal content inset.</summary>
    public const float HorizontalInset = 12;

    /// <summary>Creates a single-choice row. Activating the selected item keeps it selected.</summary>
    public static RowLayout SingleChoice(Func<int> selectedIndex, Action<int> onSelected, params MaterialSegmentedButtonItem[] items) =>
        Build(selectedIndex, onSelected, items, multiChoice: false);

    /// <summary>Creates a multi-choice row. Each item toggles independently.</summary>
    public static RowLayout MultiChoice(Func<IReadOnlySet<int>> selectedIndices, Action<int, bool> onSelectionChanged, params MaterialSegmentedButtonItem[] items)
    {
        ArgumentNullException.ThrowIfNull(selectedIndices);
        ArgumentNullException.ThrowIfNull(onSelectionChanged);
        return Build(() => 0, _ => { }, items, true, selectedIndices, onSelectionChanged);
    }

    private static RowLayout Build(Func<int> selectedIndex, Action<int> onSelected, MaterialSegmentedButtonItem[] items,
        bool multiChoice, Func<IReadOnlySet<int>>? selectedIndices = null, Action<int, bool>? onSelectionChanged = null)
    {
        ArgumentNullException.ThrowIfNull(selectedIndex);
        ArgumentNullException.ThrowIfNull(onSelected);
        ArgumentNullException.ThrowIfNull(items);
        Node[] segments = new Node[items.Length];
        RadioGroup? radioGroup = multiChoice ? null : new RadioGroup();
        for (int i = 0; i < items.Length; i++)
        {
            int index = i;
            MaterialSegmentedButtonItem item = items[i] ?? throw new ArgumentException("Items cannot contain null.", nameof(items));
            Func<bool> selected = multiChoice ? () => selectedIndices!().Contains(index) : () => selectedIndex() == index;

            Node content = Show(selected,
                () => Content(item.SelectedIcon ?? Glyphs.Checkmark, item.Label),
                () => Content(item.Icon, item.Label));
            RowLayout visualContent = Row(content).AlignItems(Align.Center).Justify(Justify.Center)
                .Padding(new Fuju.Insets(HorizontalInset, 0)).MinWidth(MinimumWidth).MinHeight(Height);

            var target = new SegmentTarget();
            CornerRadii Corners() => MaterialSegmentedButtonStyles.Corners(index, items.Length, target.IsRightToLeft);
            var ripple = new MaterialRipple(MaterialColors.OnSurface)
            {
                Shape = Corners,
                ContentColorSource = () => selected() ? MaterialColors.OnSecondaryContainer : MaterialColors.OnSurface,
            };
            Node surface = ripple.Wrap(visualContent, target)
                .Style(() => MaterialSegmentedButtonStyles.For(selected(), index, items.Length, target.IsRightToLeft))
                .CornerRadius(Corners);
            target.SetVisual(surface);
            target.AccessibleName(item.Label);

            if (multiChoice)
            {
                target.Enabled(item.IsEnabled)
                    .Checkable(selected, value => onSelectionChanged!(index, value), keypad: false)
                    .Role(SemanticRole.CheckBox);
            }
            else
            {
                target.Selectable(selected, () => onSelected(index), enterSelects: true)
                    .Role(SemanticRole.RadioButton);
                radioGroup!.Add(target, selected, () => onSelected(index), () => item.IsEnabled);
            }
            new SegmentRippleBehavior(target, surface, ripple).Attach();
            segments[i] = target;
        }

        RowLayout row = Row(segments).AlignItems(Align.Center).MinHeight(TouchTargetHeight);
        row.Spacing = -BorderWidth;
        if (!multiChoice)
            row.Role(SemanticRole.RadioGroup);
        return row;
    }

    private static RowLayout Content(VectorPath? icon, string label)
    {
        RowLayout row = Row().AlignItems(Align.Center).Justify(Justify.Center);
        if (icon is not null)
        {
            row.Add(Icon(icon).Width(IconSize).Height(IconSize).AccessibilityHidden());
            row.Spacing = IconGap;
        }
        else
        {
            float centeredSlot = (IconSize + IconGap) / 2;
            row.Add(Spacer().Width(centeredSlot).Height(IconSize));
        }
        row.Add(Text(label).TextStyle(MaterialTypography.LabelLarge));
        if (icon is null)
            row.Add(Spacer().Width((IconSize + IconGap) / 2).Height(IconSize));
        return row;
    }

    /// <summary>The focusable and hittable target around the smaller drawn segmented surface.</summary>
    private sealed class SegmentTarget : Layout
    {
        private Node? _visual;

        public void SetVisual(Node visual)
        {
            _visual = visual;
            AddChild(visual);
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            Size visual = default;
            for (int i = 0; i < children.Count; i++)
                if (ReferenceEquals(children[i].Node, _visual))
                    visual = children[i].Measure(constraints);

            Size target = constraints.Constrain(new Size(MathF.Max(visual.Width, MinimumWidth), MathF.Max(visual.Height, TouchTargetHeight)));
            for (int i = 0; i < children.Count; i++)
                if (ReferenceEquals(children[i].Node, _visual))
                    children[i].Place((target.Width - visual.Width) / 2, (target.Height - visual.Height) / 2);
            return target;
        }
    }

    /// <summary>Bridges the target's public interaction state to the ripple wrapped around its smaller visual.</summary>
    private sealed class SegmentRippleBehavior(SegmentTarget target, Node visual, MaterialRipple ripple)
    {
        private bool _pressed;
        private bool _keyboardPress;
        private Point _pointerOrigin;
        private bool _hasPointerOrigin;

        public void Attach()
        {
            target.OnPointerPressed(OnPointerPressed);
            target.OnKeyDown(OnKeyDown);
            target.OnKeyUp(OnKeyUp);
            target.AddInteractionFollower(new StateObserver(this));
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
            if (!e.Handled && !e.IsRepeat && e.Target == target &&
                (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) == 0 &&
                (e.Key == Key.Space || e.Key == Key.Enter))
                _keyboardPress = true;
        }

        private void OnKeyUp(KeyEventArgs e)
        {
            if (e.Target == target && (e.Key == Key.Space || e.Key == Key.Enter))
                _keyboardPress = false;
        }

        private void OnInteractionStateChanged()
        {
            bool pressed = target.IsEffectivelyEnabled && target.IsPressed;
            if (pressed == _pressed)
                return;
            _pressed = pressed;
            if (pressed)
            {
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
                _keyboardPress = false;
                _hasPointerOrigin = false;
                ripple.Release();
            }
        }

        private sealed class StateObserver(SegmentRippleBehavior owner) : Node
        {
            protected override void OnStateSourceChanged() => owner.OnInteractionStateChanged();
        }
    }
}

/// <summary>Label and optional icons for one segmented button.</summary>
public sealed class MaterialSegmentedButtonItem
{
    /// <summary>Creates a segment definition. The selected icon substitutes for the inactive icon in the leading slot.</summary>
    public MaterialSegmentedButtonItem(string label, bool enabled = true, VectorPath? icon = null, VectorPath? selectedIcon = null)
    {
        ArgumentNullException.ThrowIfNull(label);
        Label = label;
        IsEnabled = enabled;
        Icon = icon;
        SelectedIcon = selectedIcon;
    }

    /// <summary>Visible and accessible label.</summary>
    public string Label { get; }
    /// <summary>Whether this segment accepts user input.</summary>
    public bool IsEnabled { get; }
    /// <summary>Optional icon shown in the leading slot while unselected.</summary>
    public VectorPath? Icon { get; }
    /// <summary>Optional icon shown in the leading slot while selected; defaults to a checkmark.</summary>
    public VectorPath? SelectedIcon { get; }
}

internal static class MaterialSegmentedButtonStyles
{
    // OutlinedSegmentedButtonTokens disabled text is OnSurface at 38%; disabled outline is OnSurface at 12%.
    // ColorToken cannot express alpha from a theme role, so these source-matched values retain the system WindowText role.
    private static readonly ColorToken DisabledContent = ColorToken.Define(
        Color.Hex(0x1D1B20).WithAlpha(0.38f), // Source: MaterialColors.OnSurface light value, alpha from OutlinedSegmentedButtonTokens.DisabledLabelTextOpacity.
        Color.Hex(0xE6E0E9).WithAlpha(0.38f), HighContrastRole.WindowText); // Source: MaterialColors.OnSurface dark value and OutlinedSegmentedButtonTokens.DisabledLabelTextOpacity.
    private static readonly ColorToken DisabledOutline = ColorToken.Define(
        Color.Hex(0x1D1B20).WithAlpha(0.12f), // Source: MaterialColors.OnSurface light value, alpha from OutlinedSegmentedButtonTokens.DisabledOutlineOpacity.
        Color.Hex(0xE6E0E9).WithAlpha(0.12f), HighContrastRole.WindowText); // Source: MaterialColors.OnSurface dark value and OutlinedSegmentedButtonTokens.DisabledOutlineOpacity.
    private static readonly Style?[] s_styles = new Style?[16];

    public static CornerRadii Corners(int index, int count, bool rtl)
    {
        const float radius = 20; // Compose CornerFull, clamped to half the 40 px container.
        int edge = count <= 1 ? 0 : index == 0 ? 1 : index == count - 1 ? 2 : 3;
        return (edge, rtl) switch
        {
            (1, false) => new CornerRadii(radius, 0, 0, radius),
            (2, false) => new CornerRadii(0, radius, radius, 0),
            (1, true) => new CornerRadii(0, radius, radius, 0),
            (2, true) => new CornerRadii(radius, 0, 0, radius),
            (0, _) => new CornerRadii(radius),
            _ => new CornerRadii(0),
        };
    }

    public static Style For(bool selected, int index, int count, bool rtl)
    {
        int edge = count <= 1 ? 0 : index == 0 ? 1 : index == count - 1 ? 2 : 3;
        int key = (selected ? 4 : 0) + edge;
        int cacheKey = key + (rtl ? 8 : 0);
        return s_styles[cacheKey] ??= Build(selected, Corners(index, count, rtl));
    }

    private static Style Build(bool selected, CornerRadii corners)
    {
        ColorToken content = selected ? MaterialColors.OnSecondaryContainer : MaterialColors.OnSurface;
        var style = new Style().Foreground(content)
            .Border(MaterialSegmentedButton.BorderWidth, MaterialColors.Outline).CornerRadius(corners)
            .Padding(new Fuju.Insets(0))
            .Disabled(static s => s.Foreground(DisabledContent).BorderColor(DisabledOutline))
            .FocusVisible(static s => s.FocusVisual());
        if (selected)
            style.Background(MaterialColors.SecondaryContainer);
        else
            style.Background(Color.Transparent);
        style.Freeze();
        return style;
    }
}
