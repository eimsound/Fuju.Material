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

sealed partial class FabPage : Component
{
    [State] private partial bool ShowAdd { get; set; } = true;
    [State] private partial bool Editing { get; set; }
    [State] private partial int Count { get; set; }
    [State] private partial bool Extended { get; set; } = true;

    protected override Node Build() => Sections(
        Example("Small, standard and large FABs",
            Column(
                Wrap(MaterialUI.SmallFab("Add (small)", Icons.Add, () => Count++),
                    MaterialUI.Fab("Add", Icons.Add, () => Count++),
                    MaterialUI.LargeFab("Add (large)", Icons.Add, () => Count++)).Gap(16).AlignItems(Align.Center),
                Text(() => $"Items added: {Count}")).Gap(12)),
        Example("Toggle FAB",
            Column(
                Wrap(
                    MaterialUI.ToggleFab(() => Editing, value => Editing = value,
                        "Edit standard", Icons.Edit, Icons.Check),
                    MaterialUI.ToggleFab(() => Editing, value => Editing = value,
                        "Edit medium", Icons.Edit, Icons.Check, MaterialFabMenuSize.Medium,
                        containerColor: MaterialColors.SecondaryContainer, checkedContainerColor: MaterialColors.Secondary),
                    MaterialUI.ToggleFab(() => Editing, value => Editing = value,
                        "Edit large", Icons.Edit, Icons.Check, MaterialFabMenuSize.Large,
                        containerColor: MaterialColors.TertiaryContainer, checkedContainerColor: MaterialColors.Tertiary))
                    .Gap(16).AlignItems(Align.Start),
                Text(() => Editing ? "Editing the note" : "Reading the note").TextStyle(MaterialTypography.BodyMedium))
                .Gap(12).AlignItems(Align.Start),
            "Tap any pencil to edit. All three sizes show the same state and keep their original space."),
        Example("Show and hide a FAB",
            Column(
                MaterialUI.Switch(() => ShowAdd, value => ShowAdd = value, "Show add button"),
                Row(
                    Text(() => $"Items added: {Count}").TextStyle(MaterialTypography.TitleMedium).Wrap().Grow(),
                    MaterialUI.AnimatedFab(MaterialUI.Fab("Add item", Icons.Add, () => Count++), () => ShowAdd))
                    .AlignItems(Align.Center).Gap(16).Padding(16)
                    .Background(MaterialColors.SurfaceContainerLow).CornerRadius(MaterialCorners.Large))
                .AlignItems(Align.Stretch).Gap(12),
            "The button scales towards the bottom end. The row shrinks when the button finishes fading."),
        Example("Medium and preset FABs", Wrap(
            MaterialUI.MediumFab("Add (medium)", Icons.Add, () => Count++),
            MaterialUI.Fab("Secondary", Icons.Add, () => Count++, MaterialFab.ColorPreset.Secondary),
            MaterialUI.Fab("Tertiary", Icons.Add, () => Count++, MaterialFab.ColorPreset.Tertiary)).Gap(12)),
        Example("FABs drawn as shapes", Column(
            Text("A FAB takes a polygon from the shape family and is drawn as it, at any of the standard sizes.")
                .Wrap().Foreground(MaterialColors.OnSurfaceVariant),
            Wrap(
                MaterialUI.ShapedFab("Add (heart)", Icons.Favorite, () => Count++, MaterialShapes.Heart),
                MaterialUI.ShapedFab("Add (cookie)", Icons.Add, () => Count++, MaterialShapes.Cookie9Sided, 56, 24,
                    MaterialFab.ColorPreset.Secondary),
                MaterialUI.ShapedFab("Add (pill)", Icons.Add, () => Count++, MaterialShapes.Pill, 80, 28,
                    MaterialFab.ColorPreset.Tertiary)).Gap(16).AlignItems(Align.Center))
            .Gap(12)),
        Example("Extended FAB sizes", Wrap(
            MaterialUI.ExtendedFab("Create small", Icons.Add, () => Count++, MaterialFab.ExtendedFabSize.Small),
            MaterialUI.ExtendedFab("Create medium", Icons.Add, () => Count++, MaterialFab.ExtendedFabSize.Medium),
            MaterialUI.ExtendedFab("Create large", Icons.Add, () => Count++, MaterialFab.ExtendedFabSize.Large)).Gap(12)),
        Example("Extended FAB collapse", Column(
            MaterialUI.FilledTonalToggleButton("Extended", () => Extended, value => Extended = value),
            MaterialUI.ExtendedFab("Create", Icons.Add, () => Count++, MaterialFab.ExtendedFabSize.Medium,
                () => Extended)).Gap(12)));
}
