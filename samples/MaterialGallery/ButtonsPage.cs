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
                Wrap(MaterialUI.ElevatedButton("Elevated", () => Clicks++),
                    MaterialUI.FilledButton("Filled", () => Clicks++),
                    MaterialUI.FilledTonalButton("Tonal", () => Clicks++),
                    MaterialUI.OutlinedButton("Outlined", () => Clicks++),
                    MaterialUI.TextButton("Text", () => Clicks++)).Gap(8),
                Text(() => $"Button actions: {Clicks}")).Gap(12)),
        Example("With a leading icon",
            Wrap(MaterialUI.FilledButton("Continue", () => Clicks++, Icons.ArrowForward),
                MaterialUI.FilledTonalButton("Share", () => Clicks++, Icons.Share),
                MaterialUI.OutlinedButton("Download", () => Clicks++, Icons.Download)).Gap(8),
            "The icon takes the label's content role and the button keeps its size's inset and gap."),
        Example("Sizes",
            Column(Wrap(
                MaterialUI.FilledButton("XS", () => Clicks++, size: MaterialButtonSize.XSmall),
                MaterialUI.FilledButton("Small", () => Clicks++, size: MaterialButtonSize.Small),
                MaterialUI.FilledButton("Medium", () => Clicks++, size: MaterialButtonSize.Medium),
                MaterialUI.FilledButton("Large", () => Clicks++, size: MaterialButtonSize.Large),
                MaterialUI.FilledButton("XL", () => Clicks++, size: MaterialButtonSize.XLarge)).Gap(8).AlignItems(Align.Center)).Gap(12)),
        Example("Square shape",
            Wrap(MaterialUI.FilledButton("Square", () => Clicks++, shape: MaterialButtonShape.Square),
                MaterialUI.OutlinedButton("Square outlined", () => Clicks++, shape: MaterialButtonShape.Square)).Gap(8)),
        Example("Disabled button", MaterialUI.FilledButton("Disabled", static () => { }).Enabled(false).AlignSelf(Align.Start)),
        Example("Toggle button",
            Wrap(MaterialUI.FilledToggleButton("Favorite", () => Favorite, value => Favorite = value),
                MaterialUI.FilledTonalToggleButton("Favorite (tonal)", () => Favorite, value => Favorite = value),
                MaterialUI.OutlinedToggleButton("Favorite (outlined)", () => Favorite, value => Favorite = value)).Gap(8)),
        Example("Toggle buttons drawn as shapes",
            Column(
                Text("A toggle's look can name a polygon from the shape family: the container is the outline and the press shows "
                    + "inside it, where the corner morph would have been.").Wrap()
                    .Foreground(MaterialColors.OnSurfaceVariant),
                Wrap(
                        ShapedToggle("Heart", MaterialShapes.Heart),
                        ShapedToggle("Cookie", MaterialShapes.Cookie9Sided)).Gap(8))
                .Gap(12).AlignItems(Align.Stretch)));

    /// <summary>A toggle whose look keeps the shared roles but draws the container as a polygon.</summary>
    private Node ShapedToggle(string label, MaterialPolygon shape) => MaterialUI.ToggleButton(
        () => Favorite, value => Favorite = value, label,
        look: new MaterialToggleButtonLook(MaterialColors.SurfaceContainer, MaterialColors.OnSurfaceVariant,
            MaterialColors.Primary, MaterialColors.OnPrimary, uncheckedCorner: 28, checkedCorner: 8, pressedCorner: 4,
            shape: shape));
}

