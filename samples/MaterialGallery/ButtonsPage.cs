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

sealed partial class ButtonsPage : Component
{
    [State] private partial int Clicks { get; set; }
    [State] private partial bool Favorite { get; set; }

    protected override Node Build() => Sections(
        Example("Button treatments",
            Column(
                Wrap(MaterialButton.Elevated("Elevated", () => Clicks++),
                    MaterialButton.Filled("Filled", () => Clicks++),
                    MaterialButton.FilledTonal("Tonal", () => Clicks++),
                    MaterialButton.Outlined("Outlined", () => Clicks++),
                    MaterialButton.Text("Text", () => Clicks++)).Gap(8),
                Text(() => $"Button actions: {Clicks}")).Gap(12)),
        Example("Sizes",
            Column(Wrap(
                MaterialButton.Filled("XS", () => Clicks++, size: MaterialButtonSize.XSmall),
                MaterialButton.Filled("Small", () => Clicks++, size: MaterialButtonSize.Small),
                MaterialButton.Filled("Medium", () => Clicks++, size: MaterialButtonSize.Medium),
                MaterialButton.Filled("Large", () => Clicks++, size: MaterialButtonSize.Large),
                MaterialButton.Filled("XL", () => Clicks++, size: MaterialButtonSize.XLarge)).Gap(8).AlignItems(Align.Center)).Gap(12)),
        Example("Square shape",
            Wrap(MaterialButton.Filled("Square", () => Clicks++, shape: MaterialButtonShape.Square),
                MaterialButton.Outlined("Square outlined", () => Clicks++, shape: MaterialButtonShape.Square)).Gap(8)),
        Example("Disabled button", MaterialButton.Filled("Disabled", static () => { }).Enabled(false).AlignSelf(Align.Start)),
        Example("Toggle button",
            Wrap(MaterialButton.FilledToggle("Favorite", () => Favorite, value => Favorite = value),
                MaterialButton.FilledTonalToggle("Favorite (tonal)", () => Favorite, value => Favorite = value),
                MaterialButton.OutlinedToggle("Favorite (outlined)", () => Favorite, value => Favorite = value)).Gap(8)));
}
