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

sealed class SnackbarPage : Component
{
    private readonly MaterialSnackbarHost _host = new();

    protected override Node Build() => Example("Queue a message or an undo action",
        Column(
            Wrap(MaterialUI.FilledButton("Show message", () => _ = _host.Show("Changes saved")),
                MaterialUI.OutlinedButton("Show undo action", () => _ = _host.Show("Item archived", "Undo",
                    withDismissAction: true))).Gap(8),
            Stack(_host).AlignItems(Align.Stretch).Height(116)).Gap(12));
}
