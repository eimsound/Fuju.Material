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

sealed partial class CheckboxPage : Component
{
    [State] private partial bool? AllTasks { get; set; }
    [State] private partial bool IncludeArchived { get; set; }
    [State] private partial bool Accept { get; set; }

    protected override Node Build() => Sections(
        Example("Two-state checkbox", MaterialCheckbox.Create(() => IncludeArchived, value => IncludeArchived = value, "Include archived items")),
        Example("Mixed and disabled states",
            Column(
                MaterialCheckbox.Create(() => AllTasks, value => AllTasks = value, "Select all tasks"),
                Text(() => AllTasks switch { true => "All selected", false => "None selected", null => "Some selected" }),
                MaterialCheckbox.Create(() => false, static _ => { }, "Locked option").Enabled(false))
                .AlignItems(Align.Start).Gap(8)),
        Example("Invalid state",
            Column(
                Text("An invalid checkbox draws its box and mark in the error roles and is announced as invalid.").Wrap(),
                MaterialCheckbox.Create(() => Accept, value => Accept = value, "Accept the terms").Invalid()).Gap(12).AlignItems(Align.Start)));
}
