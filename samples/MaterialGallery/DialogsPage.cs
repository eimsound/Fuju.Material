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
        Node basicTrigger = MaterialButton.Filled("Open basic dialog", () =>
        {
            Node confirm = MaterialButton.Text("Confirm", () => { status.Value = "Basic dialog confirmed."; basic?.Close(); });
            Node cancel = MaterialButton.Text("Cancel", () => { status.Value = "Basic dialog cancelled."; basic?.Close(); });
            basic = MaterialDialog.Show(WindowHost.Current!, "Delete draft?", Text("This action removes the saved draft."), confirm, cancel,
                onDismiss: () => status.Value = "Basic dialog dismissed.");
        });
        Node fullTrigger = MaterialButton.FilledTonal("Open full-screen dialog", () =>
        {
            Node confirm = MaterialButton.Text("Save", () => { status.Value = "Full-screen dialog saved."; full?.Close(); });
            Node cancel = MaterialButton.Text("Cancel", () => { status.Value = "Full-screen dialog cancelled."; full?.Close(); });
            Node fields = Column(Text("Edit profile").TextStyle(MaterialTypography.TitleMedium),
                MaterialTextField.Outlined("Avery").Label("Name"),
                MaterialTextField.Outlined("Example notes").Label("Notes")).Gap(16);
            full = MaterialDialog.ShowFullScreen(WindowHost.Current!, "Edit profile", fields, confirm, cancel,
                onDismiss: () => status.Value = "Full-screen dialog dismissed.");
        });
        return Column(Text("Dialogs").TextStyle(MaterialTypography.HeadlineSmall),
            Text("Basic and full-screen modal examples. Confirm and Cancel are caller-built actions."),
            Row(basicTrigger, fullTrigger).Gap(12), Text(() => status.Value).TestId("dialogs-page-status"))
            .Gap(16).Padding(24).Background(MaterialColors.Surface);
    }
}
