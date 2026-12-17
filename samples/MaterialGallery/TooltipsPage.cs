using System.Globalization;
using System.Runtime.CompilerServices;
using Fuju;
using Fuju.Accessibility;
using Fuju.Material;
using Fuju.Theming;
using Icons = Fuju.MaterialIcons.Outlined;
using static Fuju.UI;
using static MaterialGallery.Examples;

namespace MaterialGallery;

/// <summary>Plain and rich tooltips, the two forms the tooltip family provides.</summary>
sealed partial class TooltipsPage : Component
{
    private readonly MaterialTooltipState _estimate = new();
    private readonly MaterialRichTooltipState _rich = new();
    private readonly MaterialRichTooltipState _textOnly = new();

    protected override Node Build()
    {
        // A plain tooltip is the core's presenter styled by Material, so any control given one has the plain form.
        Node plain = MaterialUI.OutlinedButton("Hover for a plain tooltip", static () => { }, Icons.Info)
            .ToolTip("Saves the current draft");

        Node rich = MaterialUI.FilledButton("Open a rich tooltip", () => _rich.Open(), Icons.Info)
            .TestId("open-rich-tooltip");
        MaterialUI.RichTooltip(rich, _rich, () => MaterialUI.RichTooltipSurface(
            Text("Save an article to read it later, even when you are offline.").Wrap(),
            Text("Reading list"),
            MaterialUI.TextButton("Got it", _rich.Close), showCaret: true),
            MaterialTooltipAnchorPosition.Above, spacing: 12);

        Node textOnly = MaterialUI.OutlinedButton("Rich tooltip with text only", static () => { }, Icons.Info);
        MaterialUI.RichTooltip(textOnly, _textOnly, () => MaterialUI.RichTooltipSurface(
            Text("Without a title or an action the rich form is its supporting text on the container.").Wrap()));

        Node estimate = MaterialUI.OutlinedButton("Reading time", _estimate.Open, Icons.Schedule)
            .TestId("show-plain-tooltip");
        MaterialUI.TooltipBox(estimate, _estimate,
            () => MaterialUI.PlainTooltipSurface(Text("About 6 minutes").Wrap(), showCaret: true),
            MaterialTooltipAnchorPosition.Below, spacing: 12);

        return Sections(
            Example("Plain tooltip", Column(
                Text("The plain form names an action on hover or focus: inverse-surface container, on-inverse-surface label.").Wrap(),
                plain).Gap(12).AlignItems(Align.Start)),
            Example("Rich tooltip", Column(
                Text("Hover, focus or long press for details. Tab reaches the action. Escape closes the tooltip.").Wrap(),
                Wrap(rich, textOnly).Gap(12, 12),
                Text(() => _rich.IsOpen ? "Rich tooltip open" : "Rich tooltip closed").TestId("rich-tooltip-state"))
                .Gap(12).AlignItems(Align.Start)),
            Example("Tooltip placement", Wrap(
                At("Above", MaterialTooltipAnchorPosition.Above),
                At("Below", MaterialTooltipAnchorPosition.Below),
                At("Start", MaterialTooltipAnchorPosition.Start),
                At("End", MaterialTooltipAnchorPosition.End),
                At("Left", MaterialTooltipAnchorPosition.Left),
                At("Right", MaterialTooltipAnchorPosition.Right)).Gap(8, 8),
                "Start and end follow the reading direction. Each tooltip flips when it reaches a window edge.",
                source: """
                    var hint = new MaterialRichTooltipState();
                    Node button = MaterialUI.OutlinedButton("End", hint.Open);
                    MaterialUI.RichTooltip(button, hint, () =>
                        MaterialUI.RichTooltipSurface(Text("Next item"), showCaret: true),
                        MaterialTooltipAnchorPosition.End, spacing: 12);
                    """),
            Example("Anchored plain tooltip", estimate.AlignSelf(Align.Start),
                "Hover to keep the estimate visible. Click, tab to the button or hold it for a brief hint.",
                source: """
                    var hint = new MaterialTooltipState();
                    Node button = MaterialUI.OutlinedButton("Reading time", hint.Open, Icons.Schedule);
                    MaterialUI.TooltipBox(button, hint,
                        () => MaterialUI.PlainTooltipSurface(Text("About 6 minutes").Wrap(), showCaret: true),
                        MaterialTooltipAnchorPosition.Below, spacing: 12);
                    """));
    }

    private static Node At(string label, MaterialTooltipAnchorPosition position)
    {
        var hint = new MaterialRichTooltipState();
        Node button = MaterialUI.OutlinedButton(label, hint.Open).TestId("place-" + label);
        var colors = new MaterialRichTooltipColors(MaterialColors.TertiaryContainer, MaterialColors.OnTertiaryContainer,
            MaterialColors.OnTertiaryContainer, MaterialColors.OnTertiaryContainer);
        MaterialUI.RichTooltip(button, hint,
            () => MaterialUI.RichTooltipSurface(Text(label + " side"), showCaret: true, colors: colors),
            position, spacing: 12);
        return button;
    }
}
