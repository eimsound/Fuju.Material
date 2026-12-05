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
            MaterialTextField.Filled(() => Name, value => Name = value).Label("Your name")
                .Supporting("Enter the name you want to display.").MaxWidth(480)),
        Example("Outlined with adornments",
            MaterialTextField.Outlined("").Label("Website").Placeholder("example.com").Prefix("https://").Suffix("↗")
                .Rounded().Tonal().MaxWidth(480)),
        Example("Error message",
            MaterialTextField.Outlined("not-an-email").Label("Email").Error("Enter a valid email address").MaxWidth(480)),
        Example("Multiline, read-only and counter", Column(
            MaterialTextField.Outlined(() => Notes, value => Notes = value, multiline: true)
                .Label("Notes").MaxWidth(480).MinHeight(120),
            MaterialTextField.Filled("Read-only value").Label("Identifier").ReadOnly(true).MaxWidth(480),
            MaterialTextField.Outlined(() => Handle, value => Handle = value).Label("Handle").MaxLength(12).MaxWidth(480))
            .Gap(12).AlignItems(Align.Start)),
        Example("Label above the container", Column(
            MaterialTextField.Outlined(() => Above, value => Above = value)
                .Label("Label above", MaterialTextFieldLabelPosition.Above).MaxWidth(480),
            MaterialTextField.Filled(() => Above, value => Above = value).LabelAbove().MaxWidth(480))
            .Gap(16).AlignItems(Align.Start)),
        Example("Secure field", Column(
            MaterialTextField.OutlinedPassword(() => Password, value => Password = value)
                .Label("Password").MaxWidth(480),
            Text(() => Password.Length == 0 ? "Hold the reveal button to read it" : $"Reveal length {Password.Length}")
                .TextStyle(MaterialTypography.BodySmall)).Gap(12).AlignItems(Align.Start)),
        Example("Exposed dropdown",
            Column(
                MaterialExposedDropdownMenu.Outlined(() => Repeat, value => Repeat = value, RepeatOptions, "Repeat")
                    .MaxWidth(480).TestId("fields-exposed-dropdown"),
                Text(() => "Repeats " + RepeatOptions[Repeat].ToLowerInvariant()).TextStyle(MaterialTypography.BodyMedium))
                .Gap(8).AlignItems(Align.Start)));
}
