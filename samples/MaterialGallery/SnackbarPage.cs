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
                    withDismissAction: true)),
                MaterialUI.OutlinedButton("Show two lines", () => _ = _host.Show(
                    "The connection was lost while the archive was uploading, and the upload will start again when it returns",
                    "Retry")),
                MaterialUI.OutlinedButton("Show action on a new line", () => _ = _host.Show(
                    "The archive could not be uploaded", "Try again", withDismissAction: true, actionOnNewLine: true))).Gap(8),
            Stack(_host).AlignItems(Align.Stretch).Height(140)).Gap(12));
}
