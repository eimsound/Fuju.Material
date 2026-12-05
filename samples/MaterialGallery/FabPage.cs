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
    [State] private partial int Count { get; set; }
    [State] private partial bool Extended { get; set; } = true;

    protected override Node Build() => Sections(
        Example("Small, standard and large FABs",
            Column(
                Wrap(MaterialUI.SmallFab("Add (small)", Icons.Add, () => Count++),
                    MaterialUI.Fab("Add", Icons.Add, () => Count++),
                    MaterialUI.LargeFab("Add (large)", Icons.Add, () => Count++)).Gap(16).AlignItems(Align.Center),
                Text(() => $"Items added: {Count}")).Gap(12)),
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
