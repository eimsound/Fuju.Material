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

    /// <summary>The spacing between an icon and its label in logical pixels.</summary>
    /// <remarks>Source: androidx.compose.material3 1.5.0, FilterChipDefaults.HorizontalSpacing; used for the standard icon arrangement.</remarks>
    public const float IconGap = 8;

    /// <summary>Creates an Assist chip for a contextual action.</summary>
    public static Node Assist(string label, Action onClick, VectorPath? leadingIcon = null, VectorPath? trailingIcon = null, bool elevated = false) =>
        Build(label, onClick, leadingIcon, trailingIcon, null, null, Kind.Assist, elevated);

    /// <summary>Creates an elevated Assist chip with a surface-container-low fill and level-1 elevation.</summary>
    public static Node ElevatedAssist(string label, Action onClick, VectorPath? leadingIcon = null, VectorPath? trailingIcon = null) =>
        Assist(label, onClick, leadingIcon, trailingIcon, elevated: true);

    /// <summary>Creates a Filter chip whose checked state is supplied by <paramref name="isSelected"/>.</summary>
    /// <param name="label">Visible and accessible label.</param>
    /// <param name="isSelected">Reads the current selection state.</param>
    /// <param name="onSelectedChange">Receives the toggled state when activated.</param>
    /// <param name="leadingIcon">Optional leading icon, commonly a checkmark when selected.</param>
    /// <param name="trailingIcon">Optional decorative trailing icon.</param>
    /// <param name="elevated">Uses the elevated surface treatment when true.</param>
    public static Node Filter(string label, Func<bool> isSelected, Action<bool> onSelectedChange, VectorPath? leadingIcon = null, VectorPath? trailingIcon = null, bool elevated = false)
    {
        ArgumentNullException.ThrowIfNull(isSelected);
        ArgumentNullException.ThrowIfNull(onSelectedChange);
        return Build(label, null, leadingIcon, trailingIcon, isSelected, onSelectedChange, Kind.Filter, elevated);
    }

    /// <summary>Creates an elevated Filter chip.</summary>
    public static Node ElevatedFilter(string label, Func<bool> isSelected, Action<bool> onSelectedChange, VectorPath? leadingIcon = null, VectorPath? trailingIcon = null) =>
        Filter(label, isSelected, onSelectedChange, leadingIcon, trailingIcon, elevated: true);

    /// <summary>Creates an Input chip with explicit selection and a separate trailing removal action.</summary>
    /// <param name="label">Visible and accessible label.</param>
    /// <param name="isSelected">Reads the current selection state.</param>
    /// <param name="onSelectedChange">Receives the toggled state when the chip body is activated.</param>
    /// <param name="onRemove">Called only by the trailing remove button.</param>
    /// <param name="removeIcon">The visible glyph for the independent remove button.</param>
    /// <param name="leadingIcon">Optional leading icon.</param>
    public static Node Input(string label, Func<bool> isSelected, Action<bool> onSelectedChange, Action onRemove, VectorPath removeIcon, VectorPath? leadingIcon = null)
    {
        ArgumentNullException.ThrowIfNull(isSelected);
        ArgumentNullException.ThrowIfNull(onSelectedChange);
        ArgumentNullException.ThrowIfNull(onRemove);
        ArgumentNullException.ThrowIfNull(removeIcon);
        ArgumentNullException.ThrowIfNull(label);
        return BuildInput(label, leadingIcon, removeIcon, isSelected, onSelectedChange, onRemove);
    }

    /// <summary>Creates a Suggestion chip for a contextual suggestion.</summary>
    public static Node Suggestion(string label, Action onClick, VectorPath? leadingIcon = null) =>
        Build(label, onClick, leadingIcon, null, null, null, Kind.Suggestion, false);

    /// <summary>Creates an elevated Suggestion chip with a surface-container-low fill and level-1 elevation.</summary>
    public static Node ElevatedSuggestion(string label, Action onClick, VectorPath? leadingIcon = null) =>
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
                ? new CornerRadii(root?.IsPressed == true ? PressedRadius : MediumRadius)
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

    private static Node BuildInput(string label, VectorPath? leadingIcon, VectorPath removeIcon, Func<bool> isSelected,
        Action<bool> onSelectedChange, Action onRemove)
    {
        RowLayout content = Content(label, leadingIcon, null, Kind.Input, false, isSelected);
        Node? body;
        Node remove = UI.Stack(UI.Icon(removeIcon).Width(IconSize).Height(IconSize)
                .Style(() => MaterialChipStyles.Trailing(Kind.Input, false, isSelected())))
            .Width(IconSize).MinHeight(48).AlignItems(Align.Center)
            .Clickable(onRemove).Role(SemanticRole.Button).AccessibleName("Remove " + label);
        bool initialSelected = isSelected();
        // Source: pinned ChipsTokens.kt maps the default Input shape to CornerMedium and selected to CornerFull.
        var radii = Animated.Create(new CornerRadii(initialSelected ? FullRadius : MediumRadius));
        var morph = new ChipMorph(radii, initialSelected);
        // The body ripple and the whole Input surface follow one tracked shape; the remove button remains a sibling.
        MaterialRipple bodyRipple = new(MaterialChipStyles.Content(Kind.Input, false, initialSelected))
        {
            Shape = () => radii.Value,
            ContentColorSource = () => MaterialChipStyles.Content(Kind.Input, false, isSelected()),
            DisabledFill = MaterialChipStyles.DisabledFill(Kind.Input, false, initialSelected),
            DisabledFillOpacity = MaterialChipStyles.DisabledFillOpacity(Kind.Input, false, initialSelected),
        };
        body = bodyRipple.Wrap(content).Checkable(isSelected, onSelectedChange, keypad: false)
            .Role(SemanticRole.CheckBox).AccessibleName(label);
        Node surface = UI.Stack().AlignSelf(Align.Stretch).MinHeight(Height)
            .Style(() =>
        {
            bool current = isSelected();
            morph.SetSelected(current);
            return MaterialChipStyles.For(Kind.Input, false, current);
        }).CornerRadius(() => radii.Value).MinHeight(Height);
        Node row = UI.Row(body, remove)
            .AlignItems(Align.Center)
            .MinHeight(48);
        body.AddInteractionFollower(new ChipStateObserver(body, morph));
        return UI.Stack(surface, row).AlignItems(Align.Center);
    }

    private static RowLayout Content(string label, VectorPath? leadingIcon, VectorPath? trailingIcon, Kind kind, bool elevated, Func<bool>? isSelected)
    {
        Node text = UI.Text(label).TextStyle(MaterialTypography.LabelLarge);
        bool selected = isSelected?.Invoke() ?? false;
        Style LeadingStyle() => isSelected is null
            ? MaterialChipStyles.Leading(kind, elevated, selected)
            : MaterialChipStyles.Leading(kind, elevated, isSelected());
        Style TrailingStyle() => isSelected is null
            ? MaterialChipStyles.Trailing(kind, elevated, selected)
            : MaterialChipStyles.Trailing(kind, elevated, isSelected());
        Node[] children;
        if (leadingIcon is not null && trailingIcon is not null)
        {
            Node start = UI.Icon(leadingIcon).Width(IconSize).Height(IconSize).Style(LeadingStyle);
            Node end = UI.Icon(trailingIcon).Width(IconSize).Height(IconSize).Style(TrailingStyle);
            end.AccessibilityHidden();
            children = [start, text, end];
        }
        else if (leadingIcon is not null)
        {
            children = [UI.Icon(leadingIcon).Width(IconSize).Height(IconSize).Style(LeadingStyle), text];
        }
        else if (trailingIcon is not null)
        {
            Node end = UI.Icon(trailingIcon).Width(IconSize).Height(IconSize).Style(TrailingStyle);
            end.AccessibilityHidden();
            children = [text, end];
        }
        else
        {
            children = [text];
        }

        return UI.Row(children)
            .Gap((leadingIcon is not null || trailingIcon is not null) ? IconGap : 0)
            .AlignItems(Align.Center)
            .Padding(new Insets(HorizontalInset, 0))
            .MinHeight(Height);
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
    private const float MediumRadius = 12;
    private const float PressedRadius = 8;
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
