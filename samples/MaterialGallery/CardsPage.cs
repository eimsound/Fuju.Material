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

sealed partial class CardsPage : Component
{
    [State] private partial int CardActions { get; set; }
    [State] private partial int ChildActions { get; set; }

    protected override Node Build() => Sections(
        Example("Card treatments",
            Wrap(MaterialUI.ElevatedCard(Text("Elevated").Padding(16)),
                MaterialUI.FilledCard(Text("Filled").Padding(16)),
                MaterialUI.OutlinedCard(Text("Outlined").Padding(16))).Gap(12)),
        Example("Cards drawn as shapes",
            Column(
                Text("A card takes a polygon from the shape family: the container and the outlined variant's border follow "
                    + "the outline, and the content stays in the card's padding.").Wrap()
                    .Foreground(MaterialColors.OnSurfaceVariant),
                Wrap(
                        MaterialUI.FilledCard(Text("Heart").Padding(24), MaterialShapes.Heart),
                        MaterialUI.OutlinedCard(Text("Cookie").Padding(24), MaterialShapes.Cookie9Sided),
                        MaterialUI.ElevatedCard(Text("Pentagon").Padding(24), MaterialShapes.Pentagon))
                    .Gap(12))
                .Gap(12).AlignItems(Align.Stretch)),
        Example("Clickable card with a child action",
            Column(
                MaterialUI.FilledCard(Column(Text("Open details"),
                        MaterialUI.TextButton("Child action", () => ChildActions++)).Gap(8).Padding(16),
                    () => CardActions++, "Open details").AlignSelf(Align.Start),
                Text(() => $"Card actions: {CardActions} · Child actions: {ChildActions}")).Gap(12)));
}
