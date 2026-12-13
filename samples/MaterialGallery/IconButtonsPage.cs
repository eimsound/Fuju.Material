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
                Wrap(MaterialUI.IconButton("Add item", Icons.Add, () => Count++),
                    MaterialUI.FilledIconButton("Add item (filled)", Icons.Add, () => Count++),
                    MaterialUI.FilledTonalIconButton("Add item (tonal)", Icons.Add, () => Count++),
                    MaterialUI.OutlinedIconButton("Add item (outlined)", Icons.Add, () => Count++)).Gap(8),
                Text(() => $"Items added: {Count}")).Gap(12)),
        Example("Content colour from the container",
            Row(MaterialUI.IconButton("Edit", Icons.Edit, () => Count++),
                MaterialUI.OutlinedIconButton("Share", Icons.Share, () => Count++))
                .Gap(8).Padding(8).CornerRadius(MaterialCorners.Large)
                .Background(MaterialColors.PrimaryContainer).Foreground(MaterialColors.OnPrimaryContainer),
            "A standard or outlined icon button draws its icon, outline and ripple in the content colour it inherits."),
        Example("Sizes",
            Wrap(MaterialUI.FilledIconButton("XS", Icons.Add, () => Count++, MaterialIconButtonSize.XSmall),
                MaterialUI.FilledIconButton("Small", Icons.Add, () => Count++, MaterialIconButtonSize.Small),
                MaterialUI.FilledIconButton("Medium", Icons.Add, () => Count++, MaterialIconButtonSize.Medium),
                MaterialUI.FilledIconButton("Large", Icons.Add, () => Count++, MaterialIconButtonSize.Large),
                MaterialUI.FilledIconButton("XL", Icons.Add, () => Count++, MaterialIconButtonSize.XLarge))
                .Gap(8).AlignItems(Align.Center)),
        Example("Widths and square shape",
            Wrap(MaterialUI.OutlinedIconButton("Narrow", Icons.Add, () => Count++, width: MaterialIconButtonWidth.Narrow),
                MaterialUI.OutlinedIconButton("Uniform", Icons.Add, () => Count++),
                MaterialUI.OutlinedIconButton("Wide", Icons.Add, () => Count++, width: MaterialIconButtonWidth.Wide),
                MaterialUI.OutlinedIconButton("Square", Icons.Add, () => Count++, shape: MaterialIconButtonShape.Square))
                .Gap(8)),
        Example("Toggle icon",
            Wrap(MaterialUI.FilledToggleIconButton("Pin item", Icons.Keep, () => Pinned, value => Pinned = value),
                MaterialUI.FilledTonalToggleIconButton("Pin (tonal)", Icons.Keep, () => Pinned, value => Pinned = value),
                MaterialUI.OutlinedToggleIconButton("Pin (outlined)", Icons.Keep, () => Pinned, value => Pinned = value)).Gap(8)));
}
