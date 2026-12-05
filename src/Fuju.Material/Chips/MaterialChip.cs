using System.Collections.Generic;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>Material 3 Assist, Filter, Input and Suggestion chips in flat and applicable elevated treatments.</summary>
/// <remarks>
/// Chips use the pinned Compose Material3 1.5.0 anatomy: 32 px high containers, Label Large text, 8 px horizontal
/// content insets and 18 px leading and trailing icons. Filter and Input chips expose checked state. Input removal is
/// an independent, keyboard-operable trailing button named "Remove {label}"; activating it does not activate the chip.
/// Filter and Input chips use Expressive shape morphing between the unselected medium corner, selected full corner and
/// pressed small corner. Flat outlines, elevated surfaces and disabled states follow their component token files.
/// </remarks>
public static class MaterialChip
{
    /// <summary>The standard chip container height in logical pixels.</summary>
    /// <remarks>Source: androidx.compose.material3 1.5.0, ChipsTokens.Height and the Assist/Filter/Input/Suggestion ContainerHeight tokens.</remarks>
    public const float Height = 32;

    /// <summary>The horizontal content inset in logical pixels.</summary>
    /// <remarks>Source: androidx.compose.material3 1.5.0, AssistChipDefaults.ContentPadding, FilterChipDefaults.ContentPadding and SuggestionChipDefaults.ContentPadding.</remarks>
    public const float HorizontalInset = 8;

    /// <summary>The leading and trailing icon size in logical pixels.</summary>
    /// <remarks>Source: androidx.compose.material3 1.5.0, ChipsTokens.LeadingIconSize and TrailingIconSize.</remarks>
    public const float IconSize = 18;

    /// <summary>The diameter of an Input chip's avatar in logical pixels.</summary>
    /// <remarks>Source: androidx.compose.material3 1.5.0, InputChipTokens.AvatarSize.</remarks>
    public const float AvatarSize = 24;

    /// <summary>The spacing between an icon and its label in logical pixels.</summary>
    /// <remarks>Source: androidx.compose.material3 1.5.0, FilterChipDefaults.HorizontalSpacing; used for the standard icon arrangement.</remarks>
    public const float IconGap = 8;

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
    internal static Node Filter(
        string label, Func<bool> isSelected, Action<bool> onSelectedChange,
        VectorPath? leadingIcon = null, VectorPath? trailingIcon = null, bool elevated = false)
    {
        ArgumentNullException.ThrowIfNull(isSelected);
        ArgumentNullException.ThrowIfNull(onSelectedChange);
        return Build(label, null, leadingIcon, trailingIcon, isSelected, onSelectedChange, Kind.Filter, elevated);
    }

    /// <summary>Creates an elevated Filter chip.</summary>
    internal static Node ElevatedFilter(string label, Func<bool> isSelected, Action<bool> onSelectedChange, VectorPath? leadingIcon = null, VectorPath? trailingIcon = null) =>
        Filter(label, isSelected, onSelectedChange, leadingIcon, trailingIcon, elevated: true);

    /// <summary>Creates an Input chip with explicit selection and a separate trailing removal action.</summary>
    /// <param name="label">Visible and accessible label.</param>
    /// <param name="isSelected">Reads the current selection state.</param>
    /// <param name="onSelectedChange">Receives the toggled state when the chip body is activated.</param>
    /// <param name="onRemove">Called only by the trailing remove button.</param>
    /// <param name="removeIcon">The visible glyph for the independent remove button.</param>
    /// <param name="leadingIcon">Optional leading icon.</param>
    /// <param name="avatar">Optional avatar node, shaped to a circle at <see cref="AvatarSize"/>; Compose's alternative to a leading icon.</param>
    /// <remarks>The capsule hugs the label and the trailing glyph; the body keeps a 48 px high target that runs under the label, and the remove action keeps a 32 by 48 px target over its glyph, so the two targets overlap only in the blank space after the label. A label-free chip is about 48 px wide; a longer label widens it.</remarks>
    internal static Node Input(string label, Func<bool> isSelected, Action<bool> onSelectedChange, Action onRemove, VectorPath removeIcon, VectorPath? leadingIcon = null, Node? avatar = null)
    {
        ArgumentNullException.ThrowIfNull(isSelected);
        ArgumentNullException.ThrowIfNull(onSelectedChange);
        ArgumentNullException.ThrowIfNull(onRemove);
        ArgumentNullException.ThrowIfNull(removeIcon);
        ArgumentNullException.ThrowIfNull(label);
        return BuildInput(label, leadingIcon, avatar, removeIcon, isSelected, onSelectedChange, onRemove);
    }

    /// <summary>Creates a Suggestion chip for a contextual suggestion.</summary>
    internal static Node Suggestion(string label, Action onClick, VectorPath? leadingIcon = null) =>
        Build(label, onClick, leadingIcon, null, null, null, Kind.Suggestion, false);

    /// <summary>Creates an elevated Suggestion chip with a surface-container-low fill and level-1 elevation.</summary>
    internal static Node ElevatedSuggestion(string label, Action onClick, VectorPath? leadingIcon = null) =>
        Build(label, onClick, leadingIcon, null, null, null, Kind.Suggestion, true);

    private static Node Build(string label, Action? onClick, VectorPath? leadingIcon, VectorPath? trailingIcon,
        Func<bool>? isSelected, Action<bool>? onSelectedChange, Kind kind, bool elevated)
    {
        ArgumentNullException.ThrowIfNull(label);
        if (onClick is null && isSelected is null)
            throw new ArgumentNullException(nameof(onClick));

        bool selected = isSelected?.Invoke() ?? false;
        // Source: pinned Chip.kt/ChipsTokens.kt: unselected CornerMedium (12), selected CornerFull (pill).
        var radii = Animated.Create(new CornerRadii(selected ? FullRadius : MediumRadius));
        var morph = isSelected is null ? null : new ChipMorph(radii, selected);
        RowLayout content = Content(label, leadingIcon, trailingIcon, kind, elevated, isSelected);
        Node? root = null;
        MaterialRipple ripple = new(MaterialChipStyles.Content(kind, elevated, selected))
        {
            Shape = () => morph is null
                ? new CornerRadii(root?.IsPressed == true ? PressedRadius : SmallRadius)
                : radii.Value,
            ContentColorSource = isSelected is null ? null : () => MaterialChipStyles.Content(kind, elevated, isSelected()),
            DisabledFill = MaterialChipStyles.DisabledFill(kind, elevated, selected),
            DisabledFillOpacity = MaterialChipStyles.DisabledFillOpacity(kind, elevated, selected),
        };
        root = ripple.Wrap(content)
            .Style(() =>
            {
                bool current = isSelected?.Invoke() ?? false;
                morph?.SetSelected(current);
                return MaterialChipStyles.For(kind, elevated, current);
            });
        if (morph is not null)
            root.CornerRadius(() => radii.Value);
        if (isSelected is not null)
        {
            root.Checkable(isSelected, onSelectedChange!, keypad: false)
                .Role(SemanticRole.CheckBox)
                .AccessibleName(label);
            root.AddInteractionFollower(new ChipStateObserver(root, morph!));
        }
        else
        {
            root.Clickable(onClick!).AccessibleName(label);
        }
        root.MinHeight(Height);
        return root;
    }

    private static Node BuildInput(string label, VectorPath? leadingIcon, Node? avatar, VectorPath removeIcon,
        Func<bool> isSelected, Action<bool> onSelectedChange, Action onRemove)
    {
        InputChipHitTarget body = new(centerVisual: false);
        RowLayout content = Content(label, leadingIcon, null, Kind.Input, false, isSelected, separateTrailingAction: true,
            avatar: avatar);
        content.Foreground(() => body.IsEffectivelyEnabled
            ? isSelected() ? MaterialColors.OnSecondaryContainer : MaterialColors.OnSurfaceVariant
            : MaterialChipStyles.DisabledContent);
        bool initialSelected = isSelected();
        // Source: pinned ChipsTokens.kt maps the default Input shape to CornerMedium and selected to CornerFull.
        var radii = Animated.Create(new CornerRadii(initialSelected ? FullRadius : MediumRadius));
        var morph = new ChipMorph(radii, initialSelected);
        InputChipLayout? layout = null;

        InputChipHitTarget remove = new(centerVisual: true, targetWidth: 32);
        Node removeGlyph = UI.Icon(removeIcon).Width(IconSize).Height(IconSize).TestId("input-remove-icon")
            .Style(() => MaterialChipStyles.InputTrailing(isSelected(), layout?.IsEffectivelyEnabled ?? true));
        Node removeContent = UI.Stack(removeGlyph).Width(32).Height(32).AlignItems(Align.Center);
        MaterialRipple removeRipple = new(MaterialColors.OnSurfaceVariant, MaterialCorners.Full)
        {
            Shape = () => radii.Value,
            ContentColorSource = () => !remove.IsEffectivelyEnabled
                ? MaterialChipStyles.DisabledContent
                : isSelected() ? MaterialColors.OnSecondaryContainer : MaterialColors.OnSurfaceVariant,
        };
        Node removeVisual = removeRipple.Wrap(removeContent, remove);
        removeVisual.InteractionStateFrom(remove);
        remove.SetVisual(removeVisual);
        remove.Clickable(onRemove).Role(SemanticRole.Button).AccessibleName("Remove " + label).TestId("input-remove-target");

        // Keep the painted/ripple surface at chip height while the independently focusable action owns a 48 px target.
        MaterialRipple bodyRipple = new(MaterialChipStyles.Content(Kind.Input, false, initialSelected))
        {
            Shape = () => radii.Value,
            ContentColorSource = () => body.IsEffectivelyEnabled
                ? MaterialChipStyles.Content(Kind.Input, false, isSelected())
                : MaterialChipStyles.DisabledContent,
            DisabledFill = MaterialChipStyles.DisabledFill(Kind.Input, false, initialSelected),
            DisabledFillOpacity = MaterialChipStyles.DisabledFillOpacity(Kind.Input, false, initialSelected),
        };
        Node bodyVisual = bodyRipple.Wrap(content, body);
        bodyVisual.InteractionStateFrom(body);
        body.SetVisual(bodyVisual);
        body.Checkable(isSelected, onSelectedChange, keypad: false)
            .Role(SemanticRole.CheckBox).AccessibleName(label);
        Node surface = UI.Stack().AlignSelf(Align.Stretch).MinHeight(Height)
            .Style(() =>
        {
            bool current = isSelected();
            morph.SetSelected(current);
            return MaterialChipStyles.For(Kind.Input, false, current);
        }).CornerRadius(() => radii.Value).MinHeight(Height);
        body.AddInteractionFollower(new ChipStateObserver(body, morph));
        layout = new InputChipLayout(surface, body, remove);
        return layout;
    }

    /// <summary>A content-hugging 32 px capsule behind a body and a remove target whose heights stay 48 px.</summary>
    private sealed class InputChipLayout : Layout
    {
        private const float TargetHeight = 48;
        private const float RemoveTargetWidth = 32;
        private const float RemoveIconGap = 8;
        private const float EndInset = 8;

        public InputChipLayout(Node surface, InputChipHitTarget body, InputChipHitTarget remove)
        {
            AddChild(surface);
            AddChild(body);
            AddChild(remove);
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            LayoutChild body = children[1], remove = children[2];
            body.Measure(new Constraints(0, float.PositiveInfinity, TargetHeight, TargetHeight));
            float contentWidth = ((InputChipHitTarget)body.Node).VisualWidth;
            float surfaceWidth = contentWidth + RemoveIconGap + MaterialChip.IconSize + EndInset;
            float width = constraints.HasBoundedWidth ? MathF.Min(surfaceWidth, constraints.MaxWidth) : surfaceWidth;
            float height = MathF.Max(TargetHeight, constraints.MinHeight);
            if (constraints.HasBoundedHeight)
                height = MathF.Min(height, constraints.MaxHeight);

            // The body target starts at the chip's start; the remove target sits over the icon, one pixel after the
            // label's content, so its 32 px cell never covers a glyph.
            float removeX = contentWidth + 1;
            remove.Measure(Constraints.Tight(new Size(RemoveTargetWidth, TargetHeight)));
            children[0].Measure(Constraints.Tight(new Size(width, Height)));
            children[0].Place(0, (height - Height) / 2);
            body.Place(0, (height - body.Size.Height) / 2);
            remove.Place(MathF.Min(removeX, MathF.Max(0, width - RemoveTargetWidth)), (height - TargetHeight) / 2);
            return new Size(width, height);
        }
    }

    /// <summary>Separates a target's hit/semantic bounds from its 32 px visual and ripple child.</summary>
    private sealed class InputChipHitTarget(bool centerVisual, float targetWidth = 48) : Layout
    {
        private const float TargetHeight = 48;

        /// <summary>The visual's width as last measured, which the chip's surface follows.</summary>
        internal float VisualWidth { get; private set; }

        public void SetVisual(Node visual)
        {
            AddChild(visual);
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            Size visual = children[0].Measure(new Constraints(0, constraints.MaxWidth, 0, Math.Min(Height, constraints.MaxHeight)));
            VisualWidth = visual.Width;
            float width = Math.Max(targetWidth, visual.Width);
            Size size = constraints.Constrain(new Size(width, MathF.Max(TargetHeight, visual.Height)));
            float x = centerVisual ? (size.Width - visual.Width) / 2 : 0;
            children[0].Place(x, (size.Height - visual.Height) / 2);
            return size;
        }
    }

    private static RowLayout Content(string label, VectorPath? leadingIcon, VectorPath? trailingIcon, Kind kind, bool elevated,
        Func<bool>? isSelected, bool separateTrailingAction = false, Node? avatar = null)
    {
        Node text = UI.Text(label).TextStyle(MaterialTypography.LabelLarge);
        bool selected = isSelected?.Invoke() ?? false;
        Style LeadingStyle() => isSelected is null
            ? MaterialChipStyles.Leading(kind, elevated, selected)
            : MaterialChipStyles.Leading(kind, elevated, isSelected());
        Style TrailingStyle() => isSelected is null
            ? MaterialChipStyles.Trailing(kind, elevated, selected)
            : MaterialChipStyles.Trailing(kind, elevated, isSelected());
        var children = new List<Node>(4);
        if (avatar is not null)
            children.Add(ShapedAvatar(avatar));
        if (leadingIcon is not null)
            children.Add(UI.Icon(leadingIcon).Width(IconSize).Height(IconSize).Style(LeadingStyle));
        children.Add(text);
        if (trailingIcon is not null)
        {
            Node end = UI.Icon(trailingIcon).Width(IconSize).Height(IconSize).Style(TrailingStyle);
            end.AccessibilityHidden();
            children.Add(end);
        }

        return UI.Row([.. children])
            .Gap((leadingIcon is not null || trailingIcon is not null || avatar is not null) ? IconGap : 0)
            .AlignItems(Align.Center)
            .Padding(new Insets(HorizontalInset, 0, separateTrailingAction ? 0 : HorizontalInset, 0))
            .MinHeight(Height);
    }

    /// <summary>The reference shapes an avatar to a 24 dp circle and dims it to 38% when the chip is disabled.</summary>
    private static Node ShapedAvatar(Node avatar)
    {
        Node shaped = UI.Stack(avatar).Width(AvatarSize).Height(AvatarSize)
            .CornerRadius(MaterialCorners.Full).Clip()
            .Disabled(static s => s.Opacity(0.38f))
            .AccessibilityHidden()
            .TestId("input-avatar");
        return shaped;
    }

    internal enum Kind : byte { Assist, Filter, Input, Suggestion }

    /// <summary>Interpolates the token shapes used by Compose SelectableChip for selection and press.</summary>
    private sealed class ChipMorph(Animated<CornerRadii> radii, bool selected)
    {
        private bool _selected = selected;
        private bool _pressed;

        public void SetSelected(bool selectedNow)
        {
            if (selectedNow == _selected)
                return;
            _selected = selectedNow;
            if (!_pressed)
                radii.AnimateTo(Rest, MaterialMotion.SpatialFast);
        }

        public void SetPressed(bool pressed)
        {
            if (pressed == _pressed)
                return;
            _pressed = pressed;
            radii.AnimateTo(pressed ? Pressed : Rest, MaterialMotion.SpatialFast);
        }

        private CornerRadii Rest => new(_selected ? FullRadius : MediumRadius);
        private static CornerRadii Pressed => new(PressedRadius);
    }

    // Source: pinned ChipsTokens.kt and ShapeKeyTokens.kt: CornerMedium=12, CornerSmall=8, CornerFull=50%;
    // a 32 px chip therefore animates to a 16 px radius instead of interpolating an unbounded sentinel.
    private const float SmallRadius = 8; // Source: ChipsTokens.ContainerShape, ShapeKeyTokens.CornerSmall.
    private const float MediumRadius = 12; // Source: ChipsTokens.UnselectedShape for the selectable chips.
    private const float PressedRadius = 8; // Source: ChipsTokens.PressedShape, ShapeKeyTokens.CornerSmall.
    private const float FullRadius = 16;

    private sealed class ChipStateObserver(Node source, ChipMorph morph) : Node
    {
        protected override void OnStateSourceChanged()
        {
            bool enabled = true;
            for (Node? node = source; node is not null; node = node.Parent)
                enabled &= node.IsEnabled;
            morph.SetPressed(enabled && source.IsPressed);
        }
    }
}
