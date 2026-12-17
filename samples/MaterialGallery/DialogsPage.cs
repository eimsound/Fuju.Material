using Fuju;
using Fuju.Material;
using Fuju.Theming;
using Icons = Fuju.MaterialIcons.Outlined;
using static Fuju.UI;
using static MaterialGallery.Examples;

namespace MaterialGallery;

/// <summary>Alerts, a caller-designed surface and a full-screen editor.</summary>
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
                Text("This draft will be removed from all your devices.").Wrap(),
                confirm, cancel, icon: Icon(Icons.Delete).Width(24).Height(24),
                onDismiss: () => status.Value = "Icon dialog dismissed.");
        });
        Node stackedTrigger = MaterialUI.OutlinedButton("Open dialog with long actions", () =>
        {
            Node confirm = MaterialUI.TextButton("Turn on location accuracy for this device", () => { status.Value = "Turned on."; stacked?.Close(); });
            Node cancel = MaterialUI.TextButton("No thanks, keep the current location setting", () => { status.Value = "Declined."; stacked?.Close(); });
            stacked = MaterialUI.Dialog(WindowHost.Current!, "Use location accuracy?",
                Text("Wi-Fi and mobile networks can improve your location estimate.").Wrap(),
                confirm, cancel, onDismiss: () => status.Value = "Stacked dialog dismissed.");
        });
        Node fullTrigger = MaterialUI.FilledTonalButton("Open full-screen dialog", () =>
        {
            Node confirm = MaterialUI.TextButton("Save", () => { status.Value = "Full-screen dialog saved."; full?.Close(); });
            Node cancel = MaterialUI.TextButton("Cancel", () => { status.Value = "Full-screen dialog cancelled."; full?.Close(); });
            Node fields = Column(
                MaterialUI.OutlinedTextField("Avery").Label("Name"),
                MaterialUI.OutlinedTextField("Example notes").Label("Notes")).Gap(16);
            full = MaterialUI.FullScreenDialog(WindowHost.Current!, "Edit profile", fields, confirm, cancel,
                onDismiss: () => status.Value = "Full-screen dialog dismissed.");
        });
        MaterialDialogSession? notice = null;
        Node noticeTrigger = MaterialUI.OutlinedButton("Show notice", () =>
        {
            notice = MaterialUI.AlertDialog(WindowHost.Current!, "Reading list",
                MaterialUI.TextButton("Got it", () => notice?.Close()),
                text: Text("All eight articles are ready to read offline.").Wrap());
        }).TestId("dialog-notice");

        Node customTrigger = MaterialUI.FilledTonalButton("Offline reading", () => OfflineReading(status), Icons.Download)
            .TestId("dialog-offline");

        return Sections(
            Example("Alert dialogs", Column(
                Wrap(basicTrigger, iconTrigger, stackedTrigger, noticeTrigger).Gap(12, 12),
                Text(() => status.Value).Wrap().TestId("dialogs-page-status")).Gap(16),
                "Try a confirmation, an icon, two long actions or a notice without a heading.",
                source: """
                    MaterialDialogSession? notice = null;
                    notice = MaterialUI.AlertDialog(WindowHost.Current!, "Reading list",
                        MaterialUI.TextButton("Got it", () => notice?.Close()),
                        text: Text("All eight articles are ready to read offline.").Wrap());
                    """),
            Example("Custom surface", Stack(customTrigger),
                "The application supplies the entire surface. Escape discards the draft.",
                source: """
                    var outline = MaterialUI.Surface(content)
                        .Fill(MaterialColors.SurfaceContainerHigh)
                        .Corner(MaterialCorners.ExtraLarge);
                    MaterialUI.BasicAlertDialog(WindowHost.Current!, "Offline reading", outline);
                    """),
            Example("Full-screen editor", Stack(fullTrigger),
                "The title and actions stay in place while the form scrolls.",
                source: """
                    MaterialUI.FullScreenDialog(WindowHost.Current!, "Edit profile", fields, save, cancel);
                    """));
    }

    private static void OfflineReading(Signal<string> status)
    {
        MaterialDialogSession? dialog = null;
        var wifi = new Signal<bool>(true);
        Node download = MaterialUI.FilledButton("Download", () =>
        {
            status.Value = wifi.Value ? "Waiting for Wi-Fi." : "Download queued.";
            dialog?.Close();
        }).TestId("dialog-download");
        Node settings = Column(
            MaterialUI.Surface(Icon(Icons.Download).Width(28).Height(28))
                .Fill(MaterialColors.TertiaryContainer).Content(MaterialColors.OnTertiaryContainer)
                .Padding(new Insets(18, 12)).Corner(MaterialCorners.Full).AlignSelf(Align.Start),
            Text("Offline reading").TextStyle(MaterialTypography.HeadlineSmall).Wrap(),
            Text("Save 8 articles from your reading list on this device.")
                .TextStyle(MaterialTypography.BodyMedium).Color(MaterialColors.OnSurfaceVariant).Wrap(),
            MaterialUI.Checkbox(() => wifi.Value, value => wifi.Value = value, "Only use Wi-Fi"),
            Wrap(MaterialUI.TextButton("Cancel", () => dialog?.Close()), download).Gap(8).AlignSelf(Align.End))
            .Gap(12).Padding(24).AlignItems(Align.Stretch);
        Node panel = MaterialUI.Surface(ScrollView(settings).ScrollBars(false).TabStop(false))
            .Fill(MaterialColors.SurfaceContainerHigh).Content(MaterialColors.OnSurface)
            .Corner(MaterialCorners.ExtraLarge).Shadow(MaterialElevation.Level3Shadow).Width(360);
        dialog = MaterialUI.BasicAlertDialog(WindowHost.Current!, "Offline reading", panel,
            onDismiss: () => status.Value = "Left the articles online.");
    }
}
