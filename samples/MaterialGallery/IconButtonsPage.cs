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

sealed partial class IconButtonsPage : Component
{
    [State] private partial int Count { get; set; }
    [State] private partial bool Pinned { get; set; }

    protected override Node Build() => Sections(
        Example("Icon actions",
            Column(
                Wrap(MaterialIconButton.Standard("Add item", Icons.Add, () => Count++),
                    MaterialIconButton.Filled("Add item (filled)", Icons.Add, () => Count++),
                    MaterialIconButton.Outlined("Add item (outlined)", Icons.Add, () => Count++)).Gap(8),
                Text(() => $"Items added: {Count}")).Gap(12)),
        Example("Sizes",
            Wrap(MaterialIconButton.Filled("XS", Icons.Add, () => Count++, MaterialIconButtonSize.XSmall),
                MaterialIconButton.Filled("Small", Icons.Add, () => Count++, MaterialIconButtonSize.Small),
                MaterialIconButton.Filled("Medium", Icons.Add, () => Count++, MaterialIconButtonSize.Medium),
                MaterialIconButton.Filled("Large", Icons.Add, () => Count++, MaterialIconButtonSize.Large),
                MaterialIconButton.Filled("XL", Icons.Add, () => Count++, MaterialIconButtonSize.XLarge))
                .Gap(8).AlignItems(Align.Center)),
        Example("Widths and square shape",
            Wrap(MaterialIconButton.Outlined("Narrow", Icons.Add, () => Count++, width: MaterialIconButtonWidth.Narrow),
                MaterialIconButton.Outlined("Uniform", Icons.Add, () => Count++),
                MaterialIconButton.Outlined("Wide", Icons.Add, () => Count++, width: MaterialIconButtonWidth.Wide),
                MaterialIconButton.Outlined("Square", Icons.Add, () => Count++, shape: MaterialIconButtonShape.Square))
                .Gap(8)),
        Example("Toggle icon",
            Wrap(MaterialIconButton.FilledTonalToggle("Pin item", Icons.Keep, () => Pinned, value => Pinned = value),
                MaterialIconButton.OutlinedToggle("Pin (outlined)", Icons.Keep, () => Pinned, value => Pinned = value)).Gap(8)));
}
