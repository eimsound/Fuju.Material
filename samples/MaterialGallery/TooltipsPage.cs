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
            Text("Holds a short explanation under an optional title, and may offer one action.").Wrap(),
            Text("Rich tooltip"),
            MaterialUI.TextButton("Learn more", () => _rich.Close())));

        Node textOnly = MaterialUI.OutlinedButton("Rich tooltip with text only", static () => { }, Icons.Info);
        MaterialUI.RichTooltip(textOnly, _textOnly, () => MaterialUI.RichTooltipSurface(
            Text("Without a title or an action the rich form is its supporting text on the container.").Wrap()));

        return Sections(
            Example("Plain tooltip", Column(
                Text("The plain form names an action on hover or focus: inverse-surface container, on-inverse-surface label.").Wrap(),
                plain).Gap(12).AlignItems(Align.Start)),
            Example("Rich tooltip", Column(
                Text("Resting the pointer on the button, moving the keyboard focus to it, or pressing it opens the rich form; Tab then reaches its action, and Escape, a press outside or the pointer leaving dismisses it.").Wrap(),
                Wrap(rich, textOnly).Gap(12, 12),
                Text(() => _rich.IsOpen ? "Rich tooltip open" : "Rich tooltip closed").TestId("rich-tooltip-state"))
                .Gap(12).AlignItems(Align.Start)));
    }
}
