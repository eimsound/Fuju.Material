using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// A label appended to a node, from Label.kt's <c>Label</c>: a tooltip above its anchor that takes no room in the layout,
/// no focus and no input, shown while the anchor is pressed or hovered, while a condition of the caller's holds, or
/// always.
/// </summary>
/// <remarks>
/// The label appears and goes at once: the reference shows it through <c>BasicTooltipBox</c>, which has none of
/// <c>TooltipBox</c>'s scale and fade.
/// </remarks>
public static class MaterialLabel
{
    /// <summary>The distance between a label and its anchor, in logical pixels.</summary>
    // Source: Tooltip.kt, SpacingBetweenTooltipAndAnchor: 4.dp, the default of rememberTooltipPositionProvider, which
    // Label.kt calls with TooltipAnchorPosition.Above.
    public const float Gap = 4;

    /// <summary>
    /// Shows <paramref name="label"/> above <paramref name="anchor"/> while <paramref name="shown"/> holds, as a popup
    /// attached to <paramref name="owner"/>.
    /// </summary>
    // Source: Label.kt, Label: BasicTooltipBox(positionProvider = rememberTooltipPositionProvider(Above),
    // focusable = false, enableUserInput = false). Tooltip.kt, TooltipPositionProviderImpl.abovePositioning: centred
    // on the anchor, above it, and below it where there is no room above; Fuju's popup placement moves it the same way.
    internal static PopupNode Attach(Node owner, Node anchor, Func<bool> shown, Func<Node> label)
    {
        PopupNode popup = ShowPopup(shown, label, new PopupOptions
        {
            Anchor = anchor,
            Direction = PopupDirection.Above,
            Align = PopupAlign.Center,
            Gap = Gap,
            LightDismiss = false,
            TakesKeyboard = false,
        });
        owner.AttachFragment(popup);
        return popup;
    }

    internal static T Create<T>(T content, Func<Node> label, bool isPersistent, Node? interactionSource) where T : Node
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(label);
        if (isPersistent)
        {
            // Source: Label.kt, LabelStateImpl: isVisible is always true, and show and dismiss do nothing.
            Attach(content, content, static () => true, label);
            return content;
        }

        Node source = interactionSource ?? content;
        var shown = new Signal<bool>(false);
        // Source: Label.kt, HandleInteractions: the label is visible while any press, drag or hover of the interaction
        // source is active. Ours: a Fuju node's interaction state has no drag, and its press ends when the pointer
        // leaves it, so a drag is the caller's to report (MaterialUI.Label with a condition).
        source.AddInteractionFollower(new InteractionObserver(source, shown));
        Attach(content, content, () => shown.Value, label);
        return content;
    }

    /// <summary>A plain tooltip's surface around a line of text, which is what the reference's samples label with.</summary>
    internal static Node Text(Func<string> text)
    {
        TextNode node = UI.Text(text);
        return MaterialTooltipStyles.Plain(node).AccessibilityHidden();
    }

    private sealed class InteractionObserver(Node source, Signal<bool> shown) : Node
    {
        protected override void OnStateSourceChanged()
        {
            NodeInteraction interaction = source.GetInteraction();
            shown.Value = source.IsEffectivelyEnabled && (interaction.IsPressed || interaction.IsHovered);
        }
    }
}
