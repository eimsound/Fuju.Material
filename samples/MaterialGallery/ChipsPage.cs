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
                Wrap(MaterialChip.Assist("Download", () => Status = "Download requested.", Icons.Download),
                    MaterialChip.Suggestion("Try again", () => Status = "Retry requested.")).Gap(8),
                Text(() => Status)).Gap(12)),
        Example("Elevated chips", Wrap(
            MaterialChip.ElevatedAssist("Add to note", () => { }, Icons.Add),
            MaterialChip.ElevatedFilter("Elevated filter", () => !Filtered, value => Filtered = value),
            MaterialChip.ElevatedSuggestion("Try a suggestion", () => { })).Gap(8)),
        Example("Filter and removable input chips",
            Wrap(MaterialChip.Filter("Unread", () => Filtered, value => Filtered = value),
                Show(() => HasInput,
                    () => MaterialChip.Input("Alex", () => InputSelected, value => InputSelected = value, () => HasInput = false, Icons.Close),
                    () => MaterialChip.Suggestion("Restore Alex", () => HasInput = true))).Gap(8)));
}
