using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Builds the Material 3 snackbar: its message, and its optional action and dismiss button.</summary>
/// <remarks>
/// The layout is Snackbar.kt's with <c>ComposeMaterial3Flags.isSnackbarStylingFixEnabled</c> at its default, false:
/// <c>LegacyOneRowSnackbar</c> and <c>LegacyNewLineButtonSnackbar</c>.
/// </remarks>
public static class MaterialSnackbar
{
    /// <summary>Creates a Material snackbar. Actions are inline by default and keyboard-operable.</summary>
    /// <remarks>Call this method on the window's UI thread when the returned node is mounted or updated.</remarks>
    internal static Node Create(string message, string? actionLabel = null, Action? onAction = null,
        Action? onDismiss = null, bool actionOnNewLine = false, MaterialSnackbarColors? colors = null)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (actionLabel is not null && string.IsNullOrWhiteSpace(actionLabel))
            throw new ArgumentException("The action label cannot be empty.", nameof(actionLabel));
        if (actionLabel is null && onAction is not null)
            throw new ArgumentException("An action callback requires an action label.", nameof(onAction));
        if (actionLabel is not null && onAction is null)
            throw new ArgumentNullException(nameof(onAction), "A standalone snackbar action needs a callback.");

        MaterialSnackbarColors roles = colors ?? MaterialSnackbarColors.Default;
        // Source: Snackbar.kt, Snackbar: SnackbarTokens.SupportingTextFont (BodyMedium) in the content colour.
        TextNode text = Text(message).TextStyle(MaterialTypography.BodyMedium).Foreground(roles.Content).Wrap();
        text.Semantics(s => s.LiveRegion(LiveRegion.Polite, atomic: true));
        Node? action = actionLabel is { } label ? ActionButton(label, onAction!, roles.Action) : null;
        Node? dismiss = onDismiss is not null ? DismissButton(onDismiss, roles.Dismiss) : null;

        // Source: Snackbar.kt, Snackbar: SnackbarDefaults.shape (SnackbarTokens.ContainerShape, CornerExtraSmall),
        // SnackbarDefaults.color, and SnackbarTokens.ContainerElevation as the shadow.
        return new SnackbarLayout(text, action, dismiss, actionOnNewLine && action is not null)
            .Background(roles.Container).Foreground(roles.Content)
            .CornerRadius(MaterialCorners.ExtraSmall).Style(MaterialSnackbarStyles.Surface);
    }

    // Source: Snackbar.kt, Snackbar(snackbarData): a TextButton whose content colour is the action colour, labelled in
    // SnackbarTokens.ActionLabelTextFont (LabelLarge). Button.kt, ButtonDefaults: TextButtonContentPadding is 12 dp at
    // each side, MinWidth 58 dp and MinHeight 40 dp, inside the 48 dp minimum interactive size.
    private static Node ActionButton(string label, Action onAction, ColorToken color)
    {
        Node content = Stack(Text(label).TextStyle(MaterialTypography.LabelLarge).Foreground(color))
            .AlignItems(Align.Center).Padding(new Insets(12, 0)).MinHeight(40).MinWidth(58);
        Node button = new MaterialRipple(color, MaterialCorners.Full)
            .Wrap(content).Clickable(onAction).Role(SemanticRole.Button).AccessibleName(label).ClicksOnEnter();
        return Stack(button).MinHeight(48).AlignItems(Align.Center);
    }

    // Source: Snackbar.kt, Snackbar(snackbarData): an IconButton holding Icons.Filled.Close in the dismiss colour, inside
    // a TooltipBox whose plain tooltip is the button's description. IconButtonDefaults: a 40 dp container around a 24 dp
    // icon, inside the 48 dp minimum interactive size. Ours: the glyph is the core's close glyph, and the description's
    // wording, which is a platform resource in the reference.
    private static Node DismissButton(Action onDismiss, ColorToken color)
    {
        Node content = Stack(Icon(Glyphs.Close).Width(24).Height(24).Foreground(color))
            .Width(40).Height(40).AlignItems(Align.Center);
        Node button = new MaterialRipple(color, MaterialCorners.Full)
            .Wrap(content).Clickable(onDismiss).Role(SemanticRole.Button).DefaultName(static () => MaterialText.SnackbarDismiss).ClicksOnEnter()
            .ToolTip(static () => Text(static () => MaterialText.SnackbarDismiss).Wrap());
        return Stack(button).Width(48).Height(48).AlignItems(Align.Center);
    }

    private sealed class SnackbarLayout : Layout
    {
        // Source: Snackbar.kt, the private dimensions at the end of the file.
        private const float ContainerMaxWidth = 600;
        private const float HeightToFirstLine = 30;
        private const float HorizontalSpacing = 16;
        private const float HorizontalSpacingButtonSide = 8;
        private const float SeparateButtonExtraY = 2;
        private const float LegacySnackbarVerticalPadding = 6;
        private const float TextEndExtraSpacing = 8;
        private const float LongButtonVerticalOffset = 12;

        // Source: SnackbarTokens.SingleLineContainerHeight (48.dp) and TwoLinesContainerHeight (68.dp).
        private const float SingleLineContainerHeight = 48;
        private const float TwoLinesContainerHeight = 68;

        private readonly TextNode _text;
        private readonly bool _hasAction, _hasDismiss, _newLine;

        public SnackbarLayout(TextNode text, Node? action, Node? dismiss, bool newLine)
        {
            _text = text;
            _hasAction = action is not null;
            _hasDismiss = dismiss is not null;
            _newLine = newLine;
            AddChild(text);
            if (action is not null)
                AddChild(action);
            if (dismiss is not null)
                AddChild(dismiss);
        }

        /// <inheritdoc/>
        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            // Each child is measured once.
            return _newLine ? ArrangeNewLine(children, constraints) : ArrangeOneRow(children, constraints);
        }

        // Source: Snackbar.kt, LegacyOneRowSnackbar.
        private Size ArrangeOneRow(LayoutChildren children, Constraints constraints)
        {
            LayoutChild text = children[0];
            // Without an action or a dismiss button the index names the text, and is not used.
            LayoutChild action = children[_hasAction ? 1 : 0];
            LayoutChild dismiss = children[_hasDismiss ? (_hasAction ? 2 : 1) : 0];
            // Modifier.padding(start = HorizontalSpacing, end = if (dismissAction == null) HorizontalSpacingButtonSide
            // else 0.dp) around the layout, which is then min(constraints.maxWidth, ContainerMaxWidth) wide.
            float end = _hasDismiss ? 0 : HorizontalSpacingButtonSide;
            float available = constraints.HasBoundedWidth ? constraints.MaxWidth : float.PositiveInfinity;
            float container = MathF.Max(0, MathF.Min(available - HorizontalSpacing - end, ContainerMaxWidth));
            var loose = new Constraints(0, container, 0, float.PositiveInfinity);
            Size actionSize = _hasAction ? action.Measure(loose) : default;
            Size dismissSize = _hasDismiss ? dismiss.Measure(loose) : default;
            float extra = _hasDismiss ? 0 : TextEndExtraSpacing;
            float textMaxWidth = MathF.Max(0, container - actionSize.Width - dismissSize.Width - extra);
            Size textSize = text.Measure(new Constraints(0, textMaxWidth, 0, float.PositiveInfinity));
            // The text sits in a Box with LegacySnackbarVerticalPadding above and below it.
            float boxHeight = textSize.Height + (2 * LegacySnackbarVerticalPadding);
            TextLine line = text.FirstLine;
            float firstBaseline = line.IsNone ? float.NaN : LegacySnackbarVerticalPadding + line.Baseline;
            bool oneLine = float.IsNaN(firstBaseline) || _text.LineCount <= 1;

            float boxY, height, actionY;
            if (oneLine)
            {
                height = MathF.Max(SingleLineContainerHeight, MathF.Max(actionSize.Height, dismissSize.Height));
                boxY = (height - boxHeight) / 2;
                // The action's label shares the message's baseline.
                TextLine actionLine = _hasAction ? action.FirstLine : TextLine.None;
                actionY = actionLine.IsNone || float.IsNaN(firstBaseline) ? 0 : boxY + firstBaseline - actionLine.Baseline;
            }
            else
            {
                boxY = HeightToFirstLine - firstBaseline;
                height = MathF.Max(TwoLinesContainerHeight, boxY + boxHeight);
                actionY = (height - actionSize.Height) / 2;
            }

            float dismissX = HorizontalSpacing + container - dismissSize.Width;
            text.Place(HorizontalSpacing, boxY + LegacySnackbarVerticalPadding);
            if (_hasAction)
                action.Place(dismissX - actionSize.Width, actionY);
            if (_hasDismiss)
                dismiss.Place(dismissX, (height - dismissSize.Height) / 2);
            return constraints.Constrain(new Size(HorizontalSpacing + container + end, height));
        }

        // Source: Snackbar.kt, LegacyNewLineButtonSnackbar.
        private Size ArrangeNewLine(LayoutChildren children, Constraints constraints)
        {
            LayoutChild text = children[0];
            LayoutChild action = children[1];
            // Without a dismiss button the index names the text, and is not used.
            LayoutChild dismiss = children[_hasDismiss ? 2 : 0];
            // Modifier.widthIn(max = ContainerMaxWidth).fillMaxWidth().padding(start = HorizontalSpacing, bottom =
            // SeparateButtonExtraY).
            float width = MathF.Min(constraints.HasBoundedWidth ? constraints.MaxWidth : ContainerMaxWidth, ContainerMaxWidth);
            float inner = MathF.Max(0, width - HorizontalSpacing);
            // Box(Modifier.paddingFromBaseline(HeightToFirstLine, LongButtonVerticalOffset).padding(end =
            // HorizontalSpacingButtonSide)) { text() }
            Size textSize = text.Measure(new Constraints(0, MathF.Max(0, inner - HorizontalSpacingButtonSide), 0, float.PositiveInfinity));
            TextLine line = text.FirstLine;
            float textY = 0, boxHeight = textSize.Height;
            if (!line.IsNone)
            {
                // Fuju reports a text's first baseline only; the last is that many line heights below it, the message
                // being set in one style.
                int lines = Math.Max(1, _text.LineCount);
                float lastBaseline = line.Baseline + ((lines - 1) * (textSize.Height / lines));
                textY = MathF.Max(0, HeightToFirstLine - line.Baseline);
                boxHeight = textY + MathF.Max(textSize.Height, lastBaseline + LongButtonVerticalOffset);
            }

            // Box(Modifier.align(Alignment.End).padding(end = if (dismissAction == null) HorizontalSpacingButtonSide
            // else 0.dp)) { Row { action; dismissAction } }
            float end = _hasDismiss ? 0 : HorizontalSpacingButtonSide;
            var loose = new Constraints(0, MathF.Max(0, inner - end), 0, float.PositiveInfinity);
            Size actionSize = action.Measure(loose);
            Size dismissSize = _hasDismiss ? dismiss.Measure(loose) : default;
            float rowHeight = MathF.Max(actionSize.Height, dismissSize.Height);
            float dismissX = width - end - dismissSize.Width;
            text.Place(HorizontalSpacing, textY);
            action.Place(dismissX - actionSize.Width, boxHeight);
            if (_hasDismiss)
                dismiss.Place(dismissX, boxHeight);
            return constraints.Constrain(new Size(width, boxHeight + rowHeight + SeparateButtonExtraY));
        }
    }
}
