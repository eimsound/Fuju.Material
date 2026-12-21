using System.Globalization;
using System.Runtime.CompilerServices;
using Fuju;
using Fuju.Accessibility;
using Fuju.Material;
using Fuju.Platform;
using Fuju.Theming;
using Icons = Fuju.MaterialIcons.Outlined;
using static Fuju.UI;
using static MaterialGallery.Examples;

namespace MaterialGallery;

sealed partial class FieldsPage : Component
{
    private static readonly string[] RepeatOptions = ["Never", "Daily", "Weekly", "Monthly"];
    [State] private partial string Destination { get; set; } = "";
    [State] private partial string Name { get; set; } = "";
    [State] private partial string Notes { get; set; } = "";
    [State] private partial string Handle { get; set; } = "";
    [State] private partial string Above { get; set; } = "";
    [State] private partial string Password { get; set; } = "";
    [State] private partial int Repeat { get; set; }

    protected override Node Build() => Sections(
        Example("Filled text field",
            MaterialUI.FilledTextField(() => Name, value => Name = value).Label("Your name")
                .Supporting("Enter the name you want to display.").MaxWidth(480)),
        Example("Recipients", Recipients(),
            "Type between the chips, tap a name to select it or use its close button to remove it. Undo restores the recipient."),
        Example("Outlined with adornments",
            MaterialUI.OutlinedTextField("").InputPurpose(TextInputPurpose.Url).Label("Website")
                .Placeholder("example.com").Prefix("https://").Suffix("↗").Rounded().Tonal().MaxWidth(480)),
        Example("Adjustable type",
            MaterialUI.OutlinedTextField("").InputPurpose(TextInputPurpose.Number)
                .Label("Weekly exercise goal").LeadingIcon(Icons.Schedule)
                .Suffix("minutes").Placeholder("150").MaxWidth(480)
                .Theme(theme => theme.With(b => b
                    .Set(MaterialTypography.BodyLarge, theme.Get(MaterialTypography.BodyLarge) with
                        { Size = 20, LineHeight = 32 })
                    .Set(MaterialTypography.BodySmall, theme.Get(MaterialTypography.BodySmall) with
                        { Size = 14, LineHeight = 24, Weight = 600 }))),
            "Focus the field to move its label above the icon. The text and its unit stay on the same line."),
        Example("Editable exposed dropdown",
            MaterialUI.FilledExposedDropdownMenu(() => Destination, value => Destination = value,
                ["Amsterdam", "Berlin", "Kyoto", "London", "Melbourne", "Mexico City", "Montréal",
                 "Mountain View", "Oslo", "Paris", "Singapore", "Tokyo", "Zürich"],
                "Destination", testId: "fields-editable-dropdown").MaxWidth(480),
            "Type mt to find Montréal and Mountain View. Use the arrow keys and Enter to choose, or keep your own text."),
        Example("Error message",
            MaterialUI.OutlinedTextField("not-an-email").InputPurpose(TextInputPurpose.Email).Label("Email")
                .Error("Enter a valid email address").MaxWidth(480)),
        Example("Multiline, read-only and counter", Column(
            MaterialUI.OutlinedTextField(() => Notes, value => Notes = value, multiline: true)
                .Label("Notes").MaxWidth(480).MinHeight(120),
            MaterialUI.FilledTextField("Read-only value").Label("Identifier").ReadOnly(true).MaxWidth(480),
            // Compose has no counter slot: its samples write "length / limit" in the supporting text.
            MaterialUI.OutlinedTextField(() => Handle, value => Handle = value).Label("Handle").MaxLength(12)
                .Supporting(() => $"{Handle.Length} / 12").MaxWidth(480))
            .Gap(12).AlignItems(Align.Start)),
        Example("Label above the container", Column(
            MaterialUI.OutlinedTextField(() => Above, value => Above = value)
                .Label("Label above", MaterialTextFieldLabelPosition.Above).Placeholder("Placeholder").MaxWidth(480),
            MaterialUI.FilledTextField(() => Above, value => Above = value).InputPurpose(TextInputPurpose.Number)
                .Label("Amount").LabelAbove().Placeholder("0.00").Prefix("$").Suffix("USD").MaxWidth(480),
            MaterialUI.FilledTextField("").Label("Always minimized").LabelAlwaysMinimized()
                .Placeholder("Placeholder beside the label").MaxWidth(480))
            .Gap(16).AlignItems(Align.Start)),
        Example("Secure field", Column(
            MaterialUI.OutlinedPasswordTextField(() => Password, value => Password = value)
                .Label("Password").MaxWidth(480),
            Text(() => Password.Length == 0 ? "Hold the reveal button to read it" : $"Reveal length {Password.Length}")
                .TextStyle(MaterialTypography.BodySmall)).Gap(12).AlignItems(Align.Start)),
        Example("Exposed dropdown",
            Column(
                MaterialUI.OutlinedExposedDropdownMenu(() => Repeat, value => Repeat = value, RepeatOptions, "Repeat")
                    .MaxWidth(480).TestId("fields-exposed-dropdown"),
                Text(() => "Repeats " + RepeatOptions[Repeat].ToLowerInvariant()).TextStyle(MaterialTypography.BodyMedium))
                .Gap(8).AlignItems(Align.Start)),
        Example("Expressive exposed dropdowns",
            Wrap(
                MaterialUI.FilledExposedDropdownMenu(MaterialMenus.Variant.Standard,
                    () => Repeat, index => Repeat = index, RepeatOptions, "Repeat · Standard", testId: "repeat-standard"),
                MaterialUI.OutlinedExposedDropdownMenu(MaterialMenus.Variant.Vibrant,
                    () => Repeat, index => Repeat = index, RepeatOptions, "Repeat · Vibrant", testId: "repeat-vibrant"))
                .Gap(16).AlignItems(Align.End),
            "Choose a frequency in either field. Both menus mark the same choice with a check."));

    private static Node Recipients()
    {
        var draft = new InlineDocument(singleLine: true);
        var ada = new InlineToken("ada@example.org", "Ada");
        var sam = new InlineToken("sam@example.org", "Sam");
        draft.TryReset(new InlineFragment(InlineSegment.FromToken(ada)));

        MaterialTextFieldNode field = MaterialUI.OutlinedTextField(draft, item =>
        {
            var selected = new Signal<bool>(false);
            return MaterialUI.InputChip(item.Token.AlternativeText, () => selected.Value, value => selected.Value = value,
                () => item.TryRemove(), Icons.Close).Enabled(() => item.CanRemove);
        }).Label("To");

        void Add(InlineToken recipient)
        {
            if (field.Editor.TryReplaceToken(draft.Length, draft.Length, recipient))
                field.Editor.Focus();
        }

        return Column(field.MaxWidth(480),
            Row(MaterialUI.TextButton("Add Ada", () => Add(ada)), MaterialUI.TextButton("Add Sam", () => Add(sam))).Gap(8))
            .AlignItems(Align.Start);
    }
}
