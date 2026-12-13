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

sealed partial class ChipsPage : Component
{
    [State] private partial bool Filtered { get; set; }
    [State] private partial bool InputSelected { get; set; }
    [State] private partial bool HasInput { get; set; } = true;
    [State] private partial string Status { get; set; } = "Choose an action.";

    protected override Node Build() => Sections(
        Example("Assist and suggestion chips",
            Column(
                Wrap(MaterialUI.AssistChip("Download", () => Status = "Download requested.", Icons.Download),
                    MaterialUI.SuggestionChip("Try again", () => Status = "Retry requested.")).Gap(8),
                Text(() => Status)).Gap(12)),
        Example("Elevated chips", Wrap(
            MaterialUI.ElevatedAssistChip("Add to note", () => { }, Icons.Add),
            MaterialUI.ElevatedFilterChip("Elevated filter", () => !Filtered, value => Filtered = value),
            MaterialUI.ElevatedSuggestionChip("Try a suggestion", () => { })).Gap(8)),
        Example("Disabled chips", Wrap(
            MaterialUI.AssistChip("Unavailable", () => { }, Icons.Download).Enabled(false),
            MaterialUI.ElevatedAssistChip("Adding to note", () => { }, Icons.Add).Enabled(false),
            MaterialUI.FilterChip("Unread", () => false, _ => { }).Enabled(false),
            MaterialUI.FilterChip("Selected", () => true, _ => { }).Enabled(false),
            MaterialUI.InputChip("Alex", () => false, _ => { }, () => { }, Icons.Close).Enabled(false)).Gap(8)),
        Example("Filter and removable input chips",
            Wrap(MaterialUI.FilterChip("Unread", () => Filtered, value => Filtered = value,
                    leadingIcon: Icons.Check, leadingIconWhenSelected: true),
                Show(() => HasInput,
                    () => MaterialUI.InputChip("Alex", () => InputSelected, value => InputSelected = value, () => HasInput = false, Icons.Close),
                    () => MaterialUI.SuggestionChip("Restore Alex", () => HasInput = true)),
                MaterialUI.InputChip("Sam", () => false, _ => { }, () => { }, Icons.Close,
                    avatar: Stack(Text("S").TextStyle(MaterialTypography.LabelMedium))
                        .Width(20).Height(20).Background(MaterialColors.Primary).Foreground(MaterialColors.OnPrimary)
                        .CornerRadius(MaterialCorners.Full).AlignItems(Align.Center))).Gap(8)));
}
