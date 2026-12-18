using Fuju.Accessibility;
using Fuju.Animation;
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
    internal static Layout SingleChoice(Func<int> selectedIndex, Action<int> onSelected, params MaterialSegmentedButtonItem[] items) =>
        Build(selectedIndex, onSelected, items, multiChoice: false);

    /// <summary>Creates a multi-choice row. Each item toggles independently.</summary>
    internal static Layout MultiChoice(Func<IReadOnlySet<int>> selectedIndices, Action<int, bool> onSelectionChanged, params MaterialSegmentedButtonItem[] items)
    {
        ArgumentNullException.ThrowIfNull(selectedIndices);
        ArgumentNullException.ThrowIfNull(onSelectionChanged);
        return Build(() => 0, _ => { }, items, true, selectedIndices, onSelectionChanged);
    }

    private static Layout Build(Func<int> selectedIndex, Action<int> onSelected, MaterialSegmentedButtonItem[] items,
        bool multiChoice, Func<IReadOnlySet<int>>? selectedIndices = null, Action<int, bool>? onSelectionChanged = null)
    {
        ArgumentNullException.ThrowIfNull(selectedIndex);
        ArgumentNullException.ThrowIfNull(onSelected);
        ArgumentNullException.ThrowIfNull(items);
        Node[] segments = new Node[items.Length];
        Node[] probes = new Node[items.Length];
        RadioGroup? radioGroup = multiChoice ? null : new RadioGroup();
        for (int i = 0; i < items.Length; i++)
        {
            int index = i;
            MaterialSegmentedButtonItem item = items[i] ?? throw new ArgumentException("Items cannot contain null.", nameof(items));
            Func<bool> selected = multiChoice ? () => selectedIndices!().Contains(index) : () => selectedIndex() == index;

            Node content = new SegmentContent(item, selected);
            // Ours: Row measures a fixed child unconstrained along its main axis. Give the label
            // and glyph the remaining width after padding so a long label can ellipsise.
            RowLayout visualContent = Row(content.Grow()).AlignItems(Align.Center).Justify(Justify.Center)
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
            // Ours: a second, unpainted copy of the label, which the row measures to learn the segment's width
            // before it measures the segment itself; Fuju has no intrinsic measurement and a child is measured once.
            probes[i] = new WidthProbe(item.Label);
        }

        var row = new SegmentRow(segments, probes);
        if (!multiChoice)
            row.Role(SemanticRole.RadioGroup);
        return row;
    }

    /// <summary>Lays the segments out at one width each, their outlines overlapping by the border.</summary>
    /// <remarks>
    /// Source: SegmentedButton.kt, SingleChoiceSegmentedButtonRow and MultiChoiceSegmentedButtonRow: a Row with
    /// width(IntrinsicSize.Min) and Arrangement.spacedBy(-OutlineWidth) whose buttons each carry weight(1f), so the
    /// row is as wide as its widest button times the count, or as wide as its parent makes it, and the buttons
    /// share that width equally.
    /// Ours: the widest button is found from each label measured on one line. Compose's minimum intrinsic width
    /// is that of the label's longest word, so a label of several words wraps there and stays on one line here;
    /// Fuju does not report a text's minimum intrinsic width.
    /// </remarks>
    private sealed class SegmentRow : Layout
    {
        private readonly int _count;

        internal SegmentRow(Node[] segments, Node[] probes)
        {
            _count = segments.Length;
            foreach (Node segment in segments)
                AddChild(segment);
            // The probes follow the segments so that a segment's index among the children is its index in the row.
            foreach (Node probe in probes)
                AddChild(probe);
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            int count = _count;
            if (count == 0)
                return constraints.Constrain(new Size(0, TouchTargetHeight));

            // Each probe is measured once, unbounded, and placed out of the way.
            float widest = 0;
            for (int i = 0; i < count; i++)
            {
                Size label = children[count + i].Measure(new Constraints(0, float.PositiveInfinity, 0, float.PositiveInfinity));
                children[count + i].Place(0, 0);
                // Source: SegmentedButton.kt, SegmentedButtonContentMeasurePolicy (max(IconSize, icon) + IconSpacing
                // + label), SegmentedButtonDefaults.ContentPadding (12 each side) and SegmentedButton's
                // defaultMinSize(minWidth = ButtonDefaults.MinWidth).
                widest = MathF.Max(widest, MathF.Max(MinimumWidth, 2 * HorizontalInset + IconSize + IconGap + label.Width));
            }

            // Source: RowColumnMeasurePolicy's intrinsic width with weights: the widest weighted child times the
            // count, plus the (negative) spacing; then the incoming constraints.
            float overlap = BorderWidth * (count - 1);
            float natural = widest * count - overlap;
            float rowWidth = float.IsFinite(constraints.MaxWidth)
                ? Math.Clamp(natural, constraints.MinWidth, constraints.MaxWidth)
                : MathF.Max(natural, constraints.MinWidth);
            // Source: RowColumnMeasurePolicy.kt, measure: each weighted child takes the rounded share and the
            // remainder goes, one pixel each, to the first children.
            // Ours: the shares are rounded only when the parent decides the width; the row's own width divides
            // exactly.
            float total = rowWidth + overlap;
            float share = rowWidth == natural ? widest : MathF.Floor(total / count + 0.5f);
            float remainder = rowWidth == natural ? 0 : total - share * count;

            Span<float> heights = count <= 16 ? stackalloc float[count] : new float[count];
            Span<float> starts = count <= 16 ? stackalloc float[count] : new float[count];
            float height = MathF.Max(TouchTargetHeight, constraints.MinHeight);
            float x = 0;
            for (int i = 0; i < count; i++)
            {
                float step = MathF.Abs(remainder) >= 1 ? MathF.Sign(remainder) : remainder;
                remainder -= step;
                float segmentWidth = MathF.Max(0, share + step);
                Size size = children[i].Measure(new Constraints(segmentWidth, segmentWidth, 0, constraints.MaxHeight));
                starts[i] = x;
                x += segmentWidth - BorderWidth;
                heights[i] = size.Height;
                height = MathF.Max(height, size.Height);
            }
            height = MathF.Min(height, constraints.MaxHeight);
            for (int i = 0; i < count; i++)
                children[i].Place(starts[i], (height - heights[i]) / 2);
            return constraints.Constrain(new Size(rowWidth, height));
        }
    }

    /// <summary>A label that is measured and never seen, heard or hit.</summary>
    private sealed class WidthProbe : Layout
    {
        internal WidthProbe(string label)
        {
            AddChild(Text(label).TextStyle(MaterialTypography.LabelLarge));
            this.Opacity(0).AccessibilityHidden();
        }

        protected override bool HitsContent(float x, float y) => false;

        protected override Node? HitTestChildren(float x, float y) => null;

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            Size label = children[0].Measure(constraints);
            children[0].Place(0, 0);
            return label;
        }
    }

    private sealed class SegmentContent : Layout
    {
        private const float Slot = IconSize + IconGap;
        private readonly Func<bool> _selected;
        private readonly TextNode _label;
        private readonly Node _active;
        private readonly Node? _inactive;
        private readonly Signal<float> _glyphOpacity;
        private readonly Signal<float> _glyphScale;
        private Animated<float>? _spatial, _effects;
        private Effect? _effect;
        private float _target;

        internal SegmentContent(MaterialSegmentedButtonItem item, Func<bool> selected)
        {
            _selected = selected;
            _target = selected() ? 1 : 0;
            _glyphOpacity = new(_target);
            _glyphScale = new(_target);
            // Ours: a bounded row can give a segment less than its natural width. Keep the full
            // accessible name on the target and the visible text inside its share of the row.
            _label = Text(item.Label).TextStyle(MaterialTypography.LabelLarge).MaxLines(1);
            VectorPath activePath = item.SelectedIcon ?? Glyphs.Checkmark;
            _active = Icon(activePath).Width(IconSize).Height(IconSize).AccessibilityHidden()
                .TestId("segmented-active-glyph").Opacity(_glyphOpacity);
            AddChild(_active);
            if (item.Icon is { } path)
            {
                _inactive = Icon(path).Width(IconSize).Height(IconSize).AccessibilityHidden()
                    .TestId("segmented-inactive-glyph").Opacity(() => 1 - _glyphOpacity.Value);
                AddChild(_inactive);
            }
            else
                _active.Scale(_glyphScale);
            AddChild(_label);
        }

        protected override void OnMount()
        {
            AnimationClock? clock = WindowHost?.Clock;
            _target = _selected() ? 1 : 0;
            Animated<float>? spatial = _inactive is null ? Animated.Create(_target, clock) : null;
            Animated<float> effects = Animated.Create(_target, clock);
            _spatial = spatial;
            _effects = effects;
            _effect = Effect.Start(() =>
            {
                bool selected = _selected();
                float target = selected ? 1 : 0;
                if (target != _target)
                {
                    _target = target;
                    if (clock?.ReducesMotion == true)
                    {
                        spatial?.SnapTo(target);
                        effects.SnapTo(target);
                    }
                    else
                    {
                        _ = spatial?.AnimateTo(target, MaterialMotionTokens.SpatialFast.At(this));
                        if (selected || _inactive is not null)
                            _ = effects.AnimateTo(target, MaterialMotionTokens.EffectsDefault.At(this));
                        else
                            effects.SnapTo(0);
                    }
                }
                _glyphOpacity.Value = Math.Clamp(effects.Value, 0, 1);
                if (spatial is not null)
                {
                    _glyphScale.Value = Math.Clamp(spatial.Value, 0, 1);
                    InvalidateLayout();
                }
            });
        }

        protected override void OnUnmount()
        {
            _effect?.Dispose();
            _effect = null;
            _spatial?.Stop();
            _spatial = null;
            _effects?.Stop();
            _effects = null;
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            Size glyph = children[0].Measure(Constraints.Tight(new Size(IconSize, IconSize)));
            int labelIndex;
            if (_inactive is not null)
            {
                children[1].Measure(Constraints.Tight(new Size(IconSize, IconSize)));
                labelIndex = 2;
            }
            else labelIndex = 1;
            float maxContentWidth = Math.Max(0, constraints.MaxWidth - Slot);
            Size label = children[labelIndex].Measure(new Constraints(0, maxContentWidth, 0, constraints.MaxHeight));
            float width = Math.Min(constraints.MaxWidth, Slot + label.Width);
            Size size = constraints.Constrain(new Size(width, Math.Max(glyph.Height, label.Height)));
            // Source: SegmentedButton.kt, SegmentedButtonContent: the content sits in a Box with
            // contentAlignment = Alignment.Center, so it is centred in a segment wider than it needs.
            float start = Math.Max(0, (size.Width - width) / 2);
            float labelX = start + (_inactive is null ? Slot / 2 * (1 + _glyphScale.Value) : Slot);
            float height = size.Height;
            children[0].Place(start, (height - glyph.Height) / 2);
            if (_inactive is not null)
            {
                children[1].Place(start, (height - glyph.Height) / 2);
            }
            children[labelIndex].Place(labelX, (height - label.Height) / 2);
            return size;
        }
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

