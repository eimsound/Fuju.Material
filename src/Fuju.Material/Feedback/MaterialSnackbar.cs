using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Builds the pinned Material 3 snackbar visual with its message and optional actions.</summary>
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
        Node text = Text(message).TextStyle(MaterialTypography.BodyMedium).Foreground(roles.Content)
            .Wrap().Semantics(s => s.LiveRegion(LiveRegion.Polite, atomic: true));
        var actions = new List<Node>(2);
        if (actionLabel is { } label)
            actions.Add(ActionButton(label, onAction!, roles.Action));
        if (onDismiss is not null)
            actions.Add(DismissButton(onDismiss, roles.Dismiss));

        // Source: Snackbar.kt OneRowSnackbar: 16 dp leading inset, 8 dp end inset when dismiss is present,
        // 8 dp extra at the text end otherwise. The inline row constrains text before its actions in RTL and LTR.
        Insets contentInsets = new(16, 0, actions.Count == 0 ? 16 : onDismiss is null ? 16 : 0, 0);
        Node body;
        if (actionOnNewLine && actions.Count > 0)
        {
            Node actionRow = Row(actions.ToArray()).Gap(0).AlignItems(Align.Center)
                .AlignSelf(Align.End).Padding(new Insets(0, 0, onDismiss is null ? 8 : 0, 0));
            body = Column(text.Padding(new Insets(0, 14)), actionRow).Padding(contentInsets);
        }
        else
        {
            text.Grow();
            Node[] children = actions.Count == 0 ? [text] : [text, .. actions];
            body = Row(children).AlignItems(Align.Center).Padding(contentInsets).MinHeight(48);
        }

        // Source: SnackbarTokens.kt single-line (48 dp) and two-line (68 dp) minimum heights.
        return Column(body).Background(roles.Container).Foreground(roles.Content)
            .CornerRadius(MaterialCorners.ExtraSmall).Style(MaterialSnackbarStyles.Surface)
            .Width(float.PositiveInfinity).MinHeight(actionOnNewLine && actions.Count > 0 ? 68 : 48);
    }

    private static Node ActionButton(string label, Action onAction, ColorToken color)
    {
        Node content = Stack(Text(label).TextStyle(MaterialTypography.LabelLarge).Foreground(color))
            .AlignItems(Align.Center).Padding(new Insets(8, 0)).MinHeight(48).MinWidth(48);
        Node button = new MaterialRipple(color, MaterialCorners.Full) { FocusIndicator = MaterialFocusIndicator.InsetRing }
            .Wrap(content).Clickable(onAction).Role(SemanticRole.Button).AccessibleName(label).ClicksOnEnter();
        return button;
    }

    private static Node DismissButton(Action onDismiss, ColorToken color)
    {
        Node content = Stack(Text("×").TextStyle(MaterialTypography.TitleLarge).Foreground(color))
            .Width(48).Height(48).AlignItems(Align.Center);
        return new MaterialRipple(color, MaterialCorners.Full)
            { FocusIndicator = MaterialFocusIndicator.InsetRing }
            .Wrap(content).Clickable(onDismiss).Role(SemanticRole.Button).AccessibleName("Dismiss").ClicksOnEnter();
    }
}

