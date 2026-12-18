using System.Collections.Generic;
using System.Numerics;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>Material 3 Assist, Filter, Input and Suggestion chips in flat and applicable elevated treatments.</summary>
/// <remarks>
/// Chips follow androidx.compose.material3 1.5.0's Chip.kt: 32 px high containers inside a target at least 48 px on
/// each side, Label Large text, 18 px icons, and the label 16 px from an edge it shares with no icon. Assist and
/// Suggestion chips are the reference's only overload. Filter and Input chips are the overload that takes
/// <c>shapes</c>: the container morphs between the unselected medium corner, the selected full corner and the pressed
/// small corner, an icon sits 4 px from the label, and an unselected leading icon takes the on-surface-variant role.
/// Filter and Input chips expose checked state. Input removal is an independent, keyboard-operable trailing button
/// named "Remove {label}"; activating it does not activate the chip.
/// </remarks>
public static class MaterialChip
{
    /// <summary>The standard chip container height in logical pixels.</summary>
    /// <remarks>Source: androidx.compose.material3 1.5.0, ChipsTokens.Height and the Assist/Filter/Input/Suggestion ContainerHeight tokens.</remarks>
    public const float Height = 32;

    /// <summary>
    /// The content padding at each end of a chip, in logical pixels. The label is a further spacing from an end it
    /// shares with no icon, which makes 16.
    /// </summary>
    /// <remarks>Source: androidx.compose.material3 1.5.0, AssistChipDefaults.ContentPadding, FilterChipDefaults.ContentPadding and SuggestionChipDefaults.ContentPadding; Chip.kt, ChipArrangement.</remarks>
    public const float HorizontalInset = 8;

    /// <summary>The leading and trailing icon size in logical pixels.</summary>
    /// <remarks>Source: androidx.compose.material3 1.5.0, ChipsTokens.LeadingIconSize and TrailingIconSize.</remarks>
    public const float IconSize = 18;

    /// <summary>The diameter of an Input chip's avatar in logical pixels.</summary>
    /// <remarks>Source: androidx.compose.material3 1.5.0, InputChipTokens.AvatarSize.</remarks>
    public const float AvatarSize = 24;

    /// <summary>The spacing between an Assist or Suggestion chip's icon and its label, and between a label and the padding of an end with no icon, in logical pixels.</summary>
    /// <remarks>Source: androidx.compose.material3 1.5.0, AssistChipDefaults.HorizontalSpacing, FilterChipDefaults.HorizontalSpacing.</remarks>
    public const float IconGap = 8;

    /// <summary>The spacing between a Filter or Input chip's icon and its label, in logical pixels.</summary>
    /// <remarks>Source: androidx.compose.material3 1.5.0, FilterChipDefaults.CompactHorizontalSpacing and FilterChipDefaults.horizontalArrangement(hasLeadingIcon, hasTrailingIcon).</remarks>
    public const float CompactIconGap = 4;

    /// <summary>The least side of a chip's interactive target, in logical pixels.</summary>
    /// <remarks>Source: androidx.compose.material3 1.5.0, Surface.kt, Surface(onClick), minimumInteractiveComponentSize.</remarks>
    public const float TouchTargetSize = 48;

    /// <summary>Creates an Assist chip for a contextual action.</summary>
    internal static Node Assist(string label, Action onClick, VectorPath? leadingIcon = null, VectorPath? trailingIcon = null, bool elevated = false) =>
        Build(label, onClick, leadingIcon, trailingIcon, null, null, Kind.Assist, elevated);

    /// <summary>Creates an elevated Assist chip with a surface-container-low fill and level-1 elevation.</summary>
    internal static Node ElevatedAssist(string label, Action onClick, VectorPath? leadingIcon = null, VectorPath? trailingIcon = null) =>
        Assist(label, onClick, leadingIcon, trailingIcon, elevated: true);

    /// <summary>Creates a Filter chip whose checked state is supplied by <paramref name="isSelected"/>.</summary>
    /// <param name="label">Visible and accessible label.</param>
    /// <param name="isSelected">Reads the current selection state.</param>
    /// <param name="onSelectedChange">Receives the toggled state when activated.</param>
    /// <param name="leadingIcon">Optional leading icon, commonly a checkmark when selected.</param>
    /// <param name="trailingIcon">Optional decorative trailing icon.</param>
    /// <param name="elevated">Uses the elevated surface treatment when true.</param>
    /// <param name="leadingIconWhenSelected">Shows the leading icon only while the chip is selected; it expands in and shrinks out.</param>
    internal static Node Filter(
        string label, Func<bool> isSelected, Action<bool> onSelectedChange,
        VectorPath? leadingIcon = null, VectorPath? trailingIcon = null, bool elevated = false,
        bool leadingIconWhenSelected = false)
    {
        ArgumentNullException.ThrowIfNull(isSelected);
        ArgumentNullException.ThrowIfNull(onSelectedChange);
        return Build(label, null, leadingIcon, trailingIcon, isSelected, onSelectedChange, Kind.Filter, elevated,
            leadingIconWhenSelected);
    }

    /// <summary>Creates an elevated Filter chip.</summary>
    internal static Node ElevatedFilter(string label, Func<bool> isSelected, Action<bool> onSelectedChange,
        VectorPath? leadingIcon = null, VectorPath? trailingIcon = null, bool leadingIconWhenSelected = false) =>
        Filter(label, isSelected, onSelectedChange, leadingIcon, trailingIcon, elevated: true, leadingIconWhenSelected);

    /// <summary>Creates an Input chip with explicit selection and a separate trailing removal action.</summary>
    /// <param name="label">Visible and accessible label.</param>
    /// <param name="isSelected">Reads the current selection state.</param>
    /// <param name="onSelectedChange">Receives the toggled state when the chip body is activated.</param>
    /// <param name="onRemove">Called only by the trailing remove button.</param>
    /// <param name="removeIcon">The visible glyph for the independent remove button.</param>
    /// <param name="leadingIcon">Optional leading icon.</param>
    /// <param name="avatar">Optional avatar node, shaped to a circle at <see cref="AvatarSize"/>; Compose's alternative to a leading icon.</param>
    /// <remarks>The capsule hugs the label and the trailing glyph. The body's target runs from the chip's start to the remove action's and is 48 px high and at least 48 px wide; the remove action keeps a 32 by 48 px target over its glyph, which is the one that answers where a short chip's two targets overlap.</remarks>
    internal static Node Input(string label, Func<bool> isSelected, Action<bool> onSelectedChange, Action onRemove, VectorPath removeIcon, VectorPath? leadingIcon = null, Node? avatar = null)
    {
        ArgumentNullException.ThrowIfNull(isSelected);
        ArgumentNullException.ThrowIfNull(onSelectedChange);
        ArgumentNullException.ThrowIfNull(onRemove);
        ArgumentNullException.ThrowIfNull(removeIcon);
        ArgumentNullException.ThrowIfNull(label);
        return BuildInput(label, leadingIcon, avatar, removeIcon, isSelected, onSelectedChange, onRemove);
    }

    /// <summary>Creates an Input chip with no remove action: Chip.kt's InputChip without a trailing icon.</summary>
    internal static Node Input(string label, Func<bool> isSelected, Action<bool> onSelectedChange, VectorPath? leadingIcon,
        Node? avatar)
    {
        ArgumentNullException.ThrowIfNull(isSelected);
        ArgumentNullException.ThrowIfNull(onSelectedChange);
        ArgumentNullException.ThrowIfNull(label);
        return BuildInput(label, leadingIcon, avatar, null, isSelected, onSelectedChange, null);
    }

    /// <summary>Creates a Suggestion chip for a contextual suggestion.</summary>
    internal static Node Suggestion(string label, Action onClick, VectorPath? leadingIcon = null) =>
        Build(label, onClick, leadingIcon, null, null, null, Kind.Suggestion, false);

    /// <summary>Creates an elevated Suggestion chip with a surface-container-low fill and level-1 elevation.</summary>
    internal static Node ElevatedSuggestion(string label, Action onClick, VectorPath? leadingIcon = null) =>
        Build(label, onClick, leadingIcon, null, null, null, Kind.Suggestion, true);

    private static Node Build(string label, Action? onClick, VectorPath? leadingIcon, VectorPath? trailingIcon,
        Func<bool>? isSelected, Action<bool>? onSelectedChange, Kind kind, bool elevated,
        bool leadingIconWhenSelected = false)
    {
        ArgumentNullException.ThrowIfNull(label);
        if (onClick is null && isSelected is null)
            throw new ArgumentNullException(nameof(onClick));

        bool selected = isSelected?.Invoke() ?? false;
        // Source: Chip.kt, FilterChipDefaults.shapes(); ChipsTokens.kt: UnselectedShape CornerMedium (12), SelectedShape
        // CornerFull (pill), PressedShape CornerSmall.
        var radii = Animated.Create(new CornerRadii(selected ? FullRadius : MediumRadius));
        var morph = isSelected is null ? null : new ChipMorph(radii, selected);
        Func<bool>? leadingShown = leadingIcon is not null && leadingIconWhenSelected ? isSelected : null;
        ChipContent content = Content(label, leadingIcon, trailingIcon, kind, elevated, isSelected, leadingShown);
        var target = new ChipTarget();
        if (morph is not null)
            morph.Owner = target;
        MaterialRipple ripple = new(MaterialChipStyles.Content(elevated, selected))
        {
            Shape = () => morph is null ? new CornerRadii(SmallRadius) : radii.Value,
            ContentColorSource = isSelected is null ? null : () => MaterialChipStyles.Content(elevated, isSelected()),
            // Source: Chip.kt, the disabledContainerColor and disabledSelectedContainerColor of each chip's colours.
            DisabledFill = elevated || isSelected is not null ? MaterialColors.OnSurface : default,
            DisabledFillOpacity = MaterialChipStyles.DisabledContainerOpacity,
            DisabledFillShown = isSelected is null || elevated ? null : isSelected,
        };
        Node visual = ripple.Wrap(content, target)
            .Style(() =>
            {
                bool current = isSelected?.Invoke() ?? false;
                morph?.SetSelected(current);
                return MaterialChipStyles.For(kind, elevated, current);
            });
        visual.InteractionStateFrom(target);
        if (morph is not null)
            visual.CornerRadius(() => radii.Value);
        target.SetVisual(visual);
        if (isSelected is not null)
        {
            // Source: Clickable.kt, KeyEvent.isEnter: Enter toggles as Space does.
            target.Checkable(isSelected, onSelectedChange!, keypad: false).ClicksOnEnter()
                .Role(SemanticRole.CheckBox)
                .AccessibleName(label);
        }
        else
        {
            target.Clickable(onClick!).AccessibleName(label);
        }

        new ChipPress(target, visual, ripple, morph, position => new Point(position.X - visual.Bounds.X, position.Y - visual.Bounds.Y))
            .Attach();
        return target;
    }

    private static Node BuildInput(string label, VectorPath? leadingIcon, Node? avatar, VectorPath? removeIcon,
        Func<bool> isSelected, Action<bool> onSelectedChange, Action? onRemove)
    {
        ChipContent content = Content(label, leadingIcon, null, Kind.Input, false, isSelected, null, avatar,
            trailingReserve: removeIcon is null ? 0 : IconSize);
        Node body = UI.Stack();
        content.Foreground(() => isSelected() ? MaterialColors.OnSecondaryContainer : MaterialColors.OnSurfaceVariant);
        bool initialSelected = isSelected();
        // Source: Chip.kt, InputChipDefaults.shapes(); ChipsTokens.kt.
        var radii = Animated.Create(new CornerRadii(initialSelected ? FullRadius : MediumRadius));
        var morph = new ChipMorph(radii, initialSelected);

        // Ours: the reference's trailing icon is content of the one clickable chip, and an application that wants it
        // to remove the chip makes the icon clickable itself. Here the removal is the chip's own second action, with a
        // target and a name of its own.
        InputChipHitTarget? remove = removeIcon is null || onRemove is null ? null : RemoveTarget(label, removeIcon, onRemove,
            isSelected, radii);

        // The body's state layer follows the whole capsule, not the body's hit target: hovering the label covers the
        // chip from its start to its end, as the reference's single Surface does.
        Node surface = UI.Stack().Style(() =>
        {
            bool current = isSelected();
            morph.SetSelected(current);
            return MaterialChipStyles.For(Kind.Input, false, current);
        }).CornerRadius(() => radii.Value).MinHeight(Height);
        MaterialRipple bodyRipple = new(MaterialChipStyles.Content(false, initialSelected))
        {
            Shape = () => radii.Value,
            ContentColorSource = () => MaterialChipStyles.Content(false, isSelected()),
            DisabledFill = MaterialColors.OnSurface,
            DisabledFillOpacity = MaterialChipStyles.DisabledContainerOpacity,
            DisabledFillShown = isSelected,
        };
        Node bodyVisual = bodyRipple.Wrap(surface, body);
        // Source: Clickable.kt, KeyEvent.isEnter: Enter toggles as Space does.
        body.Checkable(isSelected, onSelectedChange, keypad: false).ClicksOnEnter()
            .Role(SemanticRole.CheckBox).AccessibleName(label);
        morph.Owner = body;
        new ChipPress(body, bodyVisual, bodyRipple, morph, position => new Point(
            position.X + body.Bounds.X - bodyVisual.Bounds.X,
            position.Y + body.Bounds.Y - bodyVisual.Bounds.Y)).Attach();
        return new InputChipLayout(bodyVisual, content, body, remove);
    }

    private const float RemoveTargetWidth = 32;

    private static InputChipHitTarget RemoveTarget(string label, VectorPath removeIcon, Action onRemove, Func<bool> isSelected,
        Animated<CornerRadii> radii)
    {
        InputChipHitTarget remove = new(centerVisual: true, targetWidth: RemoveTargetWidth);
        Node removeGlyph = UI.Icon(removeIcon).Width(IconSize).Height(IconSize).TestId("input-remove-icon")
            .Style(() => MaterialChipStyles.Trailing(Kind.Input, false, isSelected()));
        Node removeContent = UI.Stack(removeGlyph).Width(RemoveTargetWidth).Height(RemoveTargetWidth).AlignItems(Align.Center);
        MaterialRipple removeRipple = new(MaterialColors.OnSurfaceVariant, MaterialCorners.Full)
        {
            Shape = () => radii.Value,
            ContentColorSource = () => isSelected() ? MaterialColors.OnSecondaryContainer : MaterialColors.OnSurfaceVariant,
        };
        Node removeVisual = removeRipple.Wrap(removeContent, remove);
        remove.SetVisual(removeVisual);
        remove.Clickable(onRemove).Role(SemanticRole.Button).DefaultName(() => MaterialText.RemoveChip(label)).TestId("input-remove-target");
        new ChipPress(remove, removeVisual, removeRipple, null,
            position => new Point(position.X - removeVisual.Bounds.X, position.Y - removeVisual.Bounds.Y)).Attach();
        return remove;
    }

    /// <summary>
    /// A 32 px capsule that hugs its content inside a 48 px high box, with the body's target from the chip's start to
    /// the remove action's target and that target over the trailing glyph.
    /// </summary>
    private sealed class InputChipLayout : Layout
    {
        public InputChipLayout(Node surface, Node content, Node body, InputChipHitTarget? remove)
        {
            AddChild(surface);
            AddChild(content);
            AddChild(body);
            if (remove is not null)
                AddChild(remove);
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            // Each child is measured once: the content first, which gives the capsule its width.
            LayoutChild content = children[1];
            Size capsule = content.Measure(new Constraints(0, constraints.MaxWidth, Height, Height));
            // Source: Surface.kt, Surface(onClick), minimumInteractiveComponentSize: the chip's box is at least 48 px
            // each way with the capsule centred in it.
            Size size = constraints.Constrain(new Size(
                MathF.Max(capsule.Width, TouchTargetSize), MathF.Max(Height, TouchTargetSize)));
            float x = MathF.Max(0, (size.Width - capsule.Width) / 2);
            float y = (size.Height - Height) / 2;

            children[0].Measure(Constraints.Tight(new Size(capsule.Width, Height)));
            children[0].Place(x, y);
            content.Place(x, y);

            if (children.Count < 4)
            {
                // Without a remove action the body answers across the chip's whole box, the capsule and the target
                // size around a narrow one.
                children[2].Measure(Constraints.Tight(size));
                children[2].Place(0, 0);
                return size;
            }

            // The remove target is centred on the trailing glyph, which the content left room for at its end.
            float glyphCentre = x + capsule.Width - HorizontalInset - (IconSize / 2);
            float removeX = MathF.Max(0, glyphCentre - (RemoveTargetWidth / 2));
            // The body's target is everything before it: the whole label answers a click and shows a hover. It keeps
            // the least width of a target; the remove target is the later child and answers where the two overlap.
            float bodyWidth = MathF.Max(TouchTargetSize, removeX - x);
            children[2].Measure(Constraints.Tight(new Size(bodyWidth, size.Height)));
            children[2].Place(x, 0);
            children[3].Measure(Constraints.Tight(new Size(RemoveTargetWidth, size.Height)));
            children[3].Place(removeX, 0);
            return size;
        }
    }

    /// <summary>Separates a target's hit/semantic bounds from its 32 px visual and ripple child.</summary>
    private sealed class InputChipHitTarget(bool centerVisual, float targetWidth = 48) : Layout
    {
        public void SetVisual(Node visual)
        {
            AddChild(visual);
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            Size visual = children[0].Measure(new Constraints(0, constraints.MaxWidth, 0, Math.Min(Height, constraints.MaxHeight)));
            float width = Math.Max(targetWidth, visual.Width);
            Size size = constraints.Constrain(new Size(width, MathF.Max(TouchTargetSize, visual.Height)));
            float x = centerVisual ? (size.Width - visual.Width) / 2 : 0;
            children[0].Place(x, (size.Height - visual.Height) / 2);
            return size;
        }
    }

    /// <summary>
    /// The chip's clickable, focusable target: the drawn container centred in a box at least
    /// <see cref="TouchTargetSize"/> on each side.
    /// </summary>
    // Source: Surface.kt, Surface(onClick), minimumInteractiveComponentSize.
    private sealed class ChipTarget : Layout
    {
        public void SetVisual(Node visual) => AddChild(visual);

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            // Ours: the container keeps its own height where a parent would stretch the target, so a row of chips
            // that is taller than 32 px does not draw taller chips.
            Size visual = children[0].Measure(
                new Constraints(constraints.MinWidth, constraints.MaxWidth, 0, constraints.MaxHeight));
            Size size = constraints.Constrain(new Size(
                MathF.Max(visual.Width, TouchTargetSize), MathF.Max(visual.Height, TouchTargetSize)));
            children[0].Place((size.Width - visual.Width) / 2, (size.Height - visual.Height) / 2);
            return size;
        }
    }

    private static ChipContent Content(string label, VectorPath? leadingIcon, VectorPath? trailingIcon, Kind kind,
        bool elevated, Func<bool>? isSelected, Func<bool>? leadingShown, Node? avatar = null, float trailingReserve = 0)
    {
        // Source: Chip.kt, Chip and SelectableChip: the label and the icons take their disabled colours, the scheme's
        // on-surface role at 38%.
        Node text = UI.Text(label).TextStyle(MaterialTypography.LabelLarge)
            .Disabled(static s => s.Foreground(MaterialChipStyles.DisabledContent).Opacity(MaterialChipStyles.DisabledContentOpacity));
        Style LeadingStyle() => MaterialChipStyles.Leading(kind, elevated, isSelected?.Invoke() ?? false);
        Style TrailingStyle() => MaterialChipStyles.Trailing(kind, elevated, isSelected?.Invoke() ?? false);

        // Source: Chip.kt, leadingContent: an avatar takes the leading icon's place.
        Node? leading = avatar is not null
            ? ShapedAvatar(avatar)
            : leadingIcon is not null ? UI.Icon(leadingIcon).Width(IconSize).Height(IconSize).Style(LeadingStyle) : null;
        Node? trailing = null;
        if (trailingIcon is not null)
        {
            trailing = UI.Icon(trailingIcon).Width(IconSize).Height(IconSize).Style(TrailingStyle);
            trailing.AccessibilityHidden();
        }

        bool selectable = kind is Kind.Filter or Kind.Input;
        bool hasTrailing = trailing is not null || trailingReserve > 0;
        // Source: Chip.kt, inputChipPadding: 4 at the start beside an avatar or a bare label, 8 beside an icon, and 8 at
        // the end beside a trailing icon, 4 without one; the other chips' ContentPadding is 8 each side.
        float start = kind == Kind.Input && (avatar is not null || leadingIcon is null) ? 4 : HorizontalInset;
        float end = kind == Kind.Input && !hasTrailing ? 4 : HorizontalInset;
        return new ChipContent(leading, avatar is not null ? AvatarSize : IconSize, text, trailing, trailingReserve,
            start, end, selectable, hasTrailing, leadingShown);
    }

    /// <summary>
    /// The leading content, the label and the trailing content of a chip, placed as Chip.kt's ChipArrangement places
    /// its three children inside the content padding.
    /// </summary>
    private sealed class ChipContent : Layout, IAnimator
    {
        // Source: Chip.kt, maxChipWidth.
        private const float MaxSelectableWidth = 1000;

        private readonly bool _hasLeading;
        private readonly bool _hasTrailing;
        private readonly bool _hasTrailingChild;
        private readonly float _trailingReserve;
        private readonly float _start;
        private readonly float _end;
        private readonly bool _selectable;
        private readonly Func<bool>? _leadingShown;
        private readonly float _leadingSize;
        private readonly Signal<float>? _leadingOpacity;
        private Track _reveal;
        private Track _fade;
        private float _revealTarget;
        private AnimationClock? _clock;

        public ChipContent(Node? leading, float leadingSize, Node label, Node? trailing, float trailingReserve,
            float start, float end, bool selectable, bool hasTrailing, Func<bool>? leadingShown)
        {
            _hasLeading = leading is not null;
            _hasTrailingChild = trailing is not null;
            _hasTrailing = hasTrailing;
            _trailingReserve = trailingReserve;
            _start = start;
            _end = end;
            _selectable = selectable;
            _leadingShown = leading is null ? null : leadingShown;
            _leadingSize = leadingSize;
            if (leading is not null)
            {
                if (_leadingShown is { } shown)
                {
                    // Source: Chip.kt, AnimatingChipContent and SelectableChip(shapes): the leading content expands
                    // from the start and shrinks back on FastSpatial, and fades on DefaultEffects. It is clipped to
                    // the width it has reached.
                    _revealTarget = shown() ? 1 : 0;
                    _reveal.SnapTo(new Vector4(_revealTarget, 0, 0, 0));
                    _fade.SnapTo(new Vector4(_revealTarget, 0, 0, 0));
                    Signal<float> opacity = _leadingOpacity = new Signal<float>(_revealTarget);
                    leading.Opacity(() => opacity.Value);
                    AddChild(UI.Stack(leading).Clip());
                    Binding<bool>.Start(this, shown, static (node, value) => ((ChipContent)node).Reveal(value));
                }
                else
                {
                    AddChild(leading);
                }
            }

            AddChild(label);
            if (trailing is not null)
                AddChild(trailing);
            this.MinHeight(Height);
        }

        private void Reveal(bool shown)
        {
            float target = shown ? 1 : 0;
            if (_revealTarget != target)
            {
                _revealTarget = target;
                var to = new Vector4(target, 0, 0, 0);
                if (WindowHost is { IsShowing: true } host && !host.Clock.ReducesMotion)
                {
                    _reveal.StartSpring(_reveal.Value, to, MaterialMotionTokens.SpatialFast.At(this));
                    _fade.StartSpring(_fade.Value, to, MaterialMotionTokens.EffectsDefault.At(this));
                    _clock = host.Clock;
                    host.Clock.Add(this);
                }
                else
                {
                    Settle();
                }
            }

            InvalidateLayout(); // The spacing beside the label follows whether there is leading content.
        }

        private void Settle()
        {
            _clock?.Remove(this);
            _clock = null;
            var to = new Vector4(_revealTarget, 0, 0, 0);
            _reveal.SnapTo(to);
            _fade.SnapTo(to);
            _leadingOpacity!.Value = _revealTarget;
        }

        bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
        {
            bool revealing = _reveal.Advance(now, reduceMotion);
            bool fading = _fade.Advance(now, reduceMotion);
            _leadingOpacity!.Value = Math.Clamp(_fade.Value.X, 0, 1);
            InvalidateLayout();
            if (!revealing && !fading)
                _clock = null;
            return revealing || fading;
        }

        protected override void OnUnmount()
        {
            if (_clock is not null)
                Settle();
            base.OnUnmount();
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            int index = 0;
            float maxWidth = _selectable ? MathF.Min(constraints.MaxWidth, MaxSelectableWidth) : constraints.MaxWidth;
            var loose = new Constraints(0, float.PositiveInfinity, 0, constraints.MaxHeight);

            // Each child is measured once: the leading and trailing content first, then the label in what is left.
            Size leading = default;
            int leadingIndex = -1;
            if (_hasLeading)
            {
                leadingIndex = index++;
                leading = _leadingShown is null
                    ? children[leadingIndex].Measure(loose)
                    : children[leadingIndex].Measure(Constraints.Tight(
                        new Size(_leadingSize * Math.Clamp(_reveal.Value.X, 0, 1), _leadingSize)));
            }

            int labelIndex = index++;
            Size trailing = new(_trailingReserve, 0);
            int trailingIndex = -1;
            if (_hasTrailingChild)
            {
                trailingIndex = index;
                trailing = children[trailingIndex].Measure(loose);
            }

            // Source: Chip.kt, FilterChipDefaults.horizontalArrangement(hasLeadingIcon, hasTrailingIcon) and
            // InputChipDefaults.horizontalArrangement(hasAvatar, hasLeadingIcon, hasTrailingIcon) for the chips that
            // take shapes: an icon is 4 from the label and the label 8 from the padding of an end with no icon. The
            // other chips' horizontalArrangement() is 8 on both sides.
            bool hasLeading = _hasLeading && (_leadingShown?.Invoke() ?? true);
            float leadingSpacing = _selectable && hasLeading ? CompactIconGap : IconGap;
            float trailingSpacing = _selectable && _hasTrailing ? CompactIconGap : IconGap;

            // Source: RowColumnMeasurePolicy.kt: the row is its three children, the two spacings between them and the
            // padding around them.
            float taken = _start + leading.Width + leadingSpacing + trailingSpacing + trailing.Width + _end;
            float room = float.IsFinite(maxWidth) ? MathF.Max(0, maxWidth - taken) : float.PositiveInfinity;
            Size label = children[labelIndex].Measure(new Constraints(0, room, 0, constraints.MaxHeight));

            float tallest = MathF.Max(label.Height, MathF.Max(leading.Height, trailing.Height));
            Size size = constraints.Constrain(new Size(taken + label.Width, MathF.Max(Height, tallest)));

            // Source: Chip.kt, ChipArrangement.arrange: the leading content at the start, the label after it and the
            // spacing of the side that has content (the trailing spacing when there is no leading content), and the
            // trailing content at the end.
            if (leadingIndex >= 0)
                children[leadingIndex].Place(_start, (size.Height - leading.Height) / 2);
            children[labelIndex].Place(
                _start + leading.Width + (leading.Width > 0 ? leadingSpacing : trailingSpacing),
                (size.Height - label.Height) / 2);
            if (trailingIndex >= 0)
                children[trailingIndex].Place(size.Width - _end - trailing.Width, (size.Height - trailing.Height) / 2);
            return size;
        }
    }

    /// <summary>The reference shapes an avatar to a 24 dp circle and dims it to 38% when the chip is disabled.</summary>
    private static Node ShapedAvatar(Node avatar)
    {
        Node shaped = UI.Stack(avatar).Width(AvatarSize).Height(AvatarSize)
            .AlignItems(Align.Center)
            .CornerRadius(MaterialCorners.Full).Clip()
            .Disabled(static s => s.Opacity(0.38f))
            .AccessibilityHidden()
            .TestId("input-avatar");
        return shaped;
    }

    /// <summary>
    /// The press of one chip target: the ripple from the point of the press, or from the centre for a key, and the
    /// pressed shape. The ripple was wrapped around a node that is not the target, so it attaches no press handling.
    /// </summary>
    private sealed class ChipPress(Node target, Node surface, MaterialRipple ripple, ChipMorph? morph, Func<Point, Point> toSurface)
    {
        private bool _pressed;
        private Point _origin;
        private bool _hasOrigin;

        public void Attach()
        {
            target.OnPointerPressed(e =>
            {
                if (e.Handled || e.Button != PointerButton.Primary)
                    return;
                _origin = toSurface(e.Position);
                _hasOrigin = true;
            });
            target.AddInteractionFollower(new Observer(this));
        }

        private void Changed()
        {
            bool pressed = target.IsEffectivelyEnabled && target.IsPressed;
            if (pressed == _pressed)
                return;
            _pressed = pressed;
            morph?.SetPressed(pressed);
            if (pressed)
            {
                ripple.Press(_hasOrigin ? _origin : new Point(surface.Bounds.Width / 2, surface.Bounds.Height / 2));
            }
            else
            {
                ripple.Release();
            }

            _hasOrigin = false;
        }

        private sealed class Observer(ChipPress owner) : Node
        {
            protected override void OnStateSourceChanged() => owner.Changed();
        }
    }

    internal enum Kind : byte { Assist, Filter, Input, Suggestion }

    /// <summary>Interpolates the token shapes used by Compose SelectableChip for selection and press.</summary>
    private sealed class ChipMorph(Animated<CornerRadii> radii, bool selected)
    {
        private bool _selected = selected;
        private bool _pressed;

        /// <summary>The node whose theme the springs come from.</summary>
        public Node? Owner { get; set; }

        public void SetSelected(bool selectedNow)
        {
            if (selectedNow == _selected)
                return;
            _selected = selectedNow;
            if (!_pressed)
                radii.AnimateTo(Rest, MaterialMotionTokens.SpatialFast.At(Owner));
        }

        public void SetPressed(bool pressed)
        {
            if (pressed == _pressed)
                return;
            _pressed = pressed;
            radii.AnimateTo(pressed ? Pressed : Rest, MaterialMotionTokens.SpatialFast.At(Owner));
        }

        private CornerRadii Rest => new(_selected ? FullRadius : MediumRadius);
        private static CornerRadii Pressed => new(PressedRadius);
    }

    // Source: ChipsTokens.kt and ShapeKeyTokens.kt: CornerMedium=12, CornerSmall=8, CornerFull=50%;
    // a 32 px chip therefore animates to a 16 px radius instead of interpolating an unbounded sentinel.
    private const float SmallRadius = 8; // Source: ChipsTokens.ContainerShape, ShapeKeyTokens.CornerSmall.
    private const float MediumRadius = 12; // Source: ChipsTokens.UnselectedShape for the selectable chips.
    private const float PressedRadius = 8; // Source: ChipsTokens.PressedShape, ShapeKeyTokens.CornerSmall.
    private const float FullRadius = 16;
}
