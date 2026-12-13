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

/// <summary>Standalone dialog examples; the shared Gallery catalog can register this page later.</summary>
public static class DialogsPage
{
    public static Node Create()
    {
        var status = new Signal<string>("Choose an example.");
        MaterialDialogSession? basic = null, full = null;
        Node basicTrigger = MaterialUI.FilledButton("Open basic dialog", () =>
        {
            Node confirm = MaterialUI.TextButton("Confirm", () => { status.Value = "Basic dialog confirmed."; basic?.Close(); });
            Node cancel = MaterialUI.TextButton("Cancel", () => { status.Value = "Basic dialog cancelled."; basic?.Close(); });
            basic = MaterialUI.Dialog(WindowHost.Current!, "Delete draft?", Text("This action removes the saved draft."), confirm, cancel,
                onDismiss: () => status.Value = "Basic dialog dismissed.");
        });
        MaterialDialogSession? withIcon = null, stacked = null;
        Node iconTrigger = MaterialUI.OutlinedButton("Open dialog with an icon", () =>
        {
            Node confirm = MaterialUI.TextButton("Delete", () => { status.Value = "Deleted."; withIcon?.Close(); });
            Node cancel = MaterialUI.TextButton("Cancel", () => { status.Value = "Kept."; withIcon?.Close(); });
            withIcon = MaterialUI.Dialog(WindowHost.Current!, "Delete draft?",
                Text("The icon is centred above a centred title, in the Secondary role; the text is BodyMedium in OnSurfaceVariant.").Wrap(),
                confirm, cancel, icon: Icon(Icons.Delete).Width(24).Height(24),
                onDismiss: () => status.Value = "Icon dialog dismissed.");
        });
        Node stackedTrigger = MaterialUI.OutlinedButton("Open dialog with long actions", () =>
        {
            Node confirm = MaterialUI.TextButton("Turn on location accuracy for this device", () => { status.Value = "Turned on."; stacked?.Close(); });
            Node cancel = MaterialUI.TextButton("No thanks, keep the current location setting", () => { status.Value = "Declined."; stacked?.Close(); });
            stacked = MaterialUI.Dialog(WindowHost.Current!, "Use location accuracy?",
                Text("Buttons that do not fit side by side stack at the end, the confirming one first.").Wrap(),
                confirm, cancel, onDismiss: () => status.Value = "Stacked dialog dismissed.");
        });
        Node fullTrigger = MaterialUI.FilledTonalButton("Open full-screen dialog", () =>
        {
            Node confirm = MaterialUI.TextButton("Save", () => { status.Value = "Full-screen dialog saved."; full?.Close(); });
            Node cancel = MaterialUI.TextButton("Cancel", () => { status.Value = "Full-screen dialog cancelled."; full?.Close(); });
            Node fields = Column(Text("Edit profile").TextStyle(MaterialTypography.TitleMedium),
                MaterialUI.OutlinedTextField("Avery").Label("Name"),
                MaterialUI.OutlinedTextField("Example notes").Label("Notes")).Gap(16);
            full = MaterialUI.FullScreenDialog(WindowHost.Current!, "Edit profile", fields, confirm, cancel,
                onDismiss: () => status.Value = "Full-screen dialog dismissed.");
        });
        return Column(Text("Dialogs").TextStyle(MaterialTypography.HeadlineSmall),
            Text("Basic and full-screen modal examples. Confirm and Cancel are caller-built actions."),
            Wrap(basicTrigger, iconTrigger, stackedTrigger, fullTrigger).Gap(12, 12), Text(() => status.Value).TestId("dialogs-page-status"))
            .Gap(16).Padding(24).Background(MaterialColors.Surface);
    }
}
