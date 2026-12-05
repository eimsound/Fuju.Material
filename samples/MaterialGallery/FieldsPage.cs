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

sealed partial class FieldsPage : Component
{
    private static readonly string[] RepeatOptions = ["Never", "Daily", "Weekly", "Monthly"];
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
        Example("Outlined with adornments",
            MaterialUI.OutlinedTextField("").Label("Website").Placeholder("example.com").Prefix("https://").Suffix("↗")
                .Rounded().Tonal().MaxWidth(480)),
        Example("Error message",
            MaterialUI.OutlinedTextField("not-an-email").Label("Email").Error("Enter a valid email address").MaxWidth(480)),
        Example("Multiline, read-only and counter", Column(
            MaterialUI.OutlinedTextField(() => Notes, value => Notes = value, multiline: true)
                .Label("Notes").MaxWidth(480).MinHeight(120),
            MaterialUI.FilledTextField("Read-only value").Label("Identifier").ReadOnly(true).MaxWidth(480),
            MaterialUI.OutlinedTextField(() => Handle, value => Handle = value).Label("Handle").MaxLength(12).MaxWidth(480))
            .Gap(12).AlignItems(Align.Start)),
        Example("Label above the container", Column(
            MaterialUI.OutlinedTextField(() => Above, value => Above = value)
                .Label("Label above", MaterialTextFieldLabelPosition.Above).MaxWidth(480),
            MaterialUI.FilledTextField(() => Above, value => Above = value).LabelAbove().MaxWidth(480))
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
                .Gap(8).AlignItems(Align.Start)));
}
