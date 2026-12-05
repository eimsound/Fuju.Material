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

/// <summary>The Material surface: the fill and content roles it paints, its shape, tone and border, and the clickable and
/// selectable forms.</summary>
sealed partial class SurfacePage : Component
{
    [State] private partial bool Remember { get; set; } = true;
    [State] private partial string LastAction { get; set; } = "Nothing yet";

    protected override Node Build() => Sections(
        Example("Fill, content role and shape", Wrap(
            MaterialSurface.Create(Text("Surface container")).Padding(new Insets(20, 14))
                .Fill(MaterialColors.SurfaceContainerHigh).Corner(MaterialCorners.Medium),
            MaterialSurface.Create(Text("Primary container")).Padding(new Insets(20, 14))
                .Fill(MaterialColors.PrimaryContainer).Corner(MaterialCorners.Large),
            MaterialSurface.Create(Text("Bordered")).Padding(new Insets(20, 14))
                .Fill(MaterialColors.SurfaceContainerLow).Corner(MaterialCorners.Large)
                .Border(1, MaterialColors.OutlineVariant)).Gap(12).AlignItems(Align.Center)),
        Example("Tonal elevation", Column(
            Text("A surface tinted by its tonal depth: the surface role alone is tinted, as ColorScheme.surfaceColorAtElevation does.").Wrap(),
            MaterialSurface.Create(Wrap(
                    MaterialSurface.Create(Text("Level 1")).Tonal(MaterialElevation.Level1)
                        .Corner(MaterialCorners.Medium).Padding(new Insets(16, 10)),
                    MaterialSurface.Create(Text("Level 3")).Tonal(MaterialElevation.Level3)
                        .Corner(MaterialCorners.Medium).Padding(new Insets(16, 10)),
                    MaterialSurface.Create(Text("Level 5")).Tonal(MaterialElevation.Level5)
                        .Corner(MaterialCorners.Medium).Padding(new Insets(16, 10)))
                    .Gap(12).AlignItems(Align.Center))
                .Fill(MaterialColors.SurfaceContainerLow).Corner(MaterialCorners.Large)
                .Padding(new Insets(16))).Gap(12).AlignItems(Align.Start)),
        Example("Clickable", Column(
            Text("A button in semantics, with the shared ripple, focus ring and press indication.").Wrap(),
            MaterialSurface.Clickable(
                MaterialSurface.Create(Stack(Text("Open details").TextStyle(MaterialTypography.LabelLarge))
                        .Padding(new Insets(16, 12)).AlignItems(Align.Center))
                    .Fill(MaterialColors.SurfaceContainerHigh).Corner(MaterialCorners.Medium),
                () => LastAction = "Opened details",
                "Open details").TestId("surface-clickable"),
            Text(() => LastAction)).Gap(12).AlignItems(Align.Start)),
        Example("Selectable", Column(
            Text("A check box in semantics whose selected state the caller owns.").Wrap(),
            MaterialSurface.Selectable(
                MaterialSurface.Create(Row(
                        Icon(() => Remember ? Icons.CheckBox : Icons.CheckBoxOutlineBlank).Width(20).Height(20),
                        Text("Remember this choice")).Gap(12).Padding(new Insets(16, 12)).AlignItems(Align.Center))
                    .Fill(MaterialColors.SurfaceContainerHigh).Corner(MaterialCorners.Medium),
                () => Remember,
                value => Remember = value,
                "Remember this choice").TestId("surface-selectable"),
            Text(() => Remember ? "Remembered" : "Not remembered")).Gap(12).AlignItems(Align.Start)));
}
