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
    [State] private partial bool Drafts { get; set; }
    [State] private partial bool Sent { get; set; }
    [State] private partial bool IncludeArchived { get; set; }
    [State] private partial bool Accept { get; set; }

    protected override Node Build() => Sections(
        Example("Two-state checkbox", MaterialUI.Checkbox(() => IncludeArchived, value => IncludeArchived = value, "Include archived items")),
        Example("A parent checkbox and disabled states",
            Column(
                // The parent shows what its children are, and its click sets them all: on unless all are on already.
                MaterialUI.TriStateCheckbox(() => Drafts == Sent ? Drafts : null, () =>
                {
                    bool all = !(Drafts && Sent);
                    Drafts = all;
                    Sent = all;
                }, "Select all folders"),
                Column(
                    MaterialUI.Checkbox(() => Drafts, value => Drafts = value, "Drafts"),
                    MaterialUI.Checkbox(() => Sent, value => Sent = value, "Sent")).Padding(start: 24).AlignItems(Align.Start),
                MaterialUI.Checkbox(() => false, static _ => { }, "Locked option").Enabled(false),
                MaterialUI.Checkbox(() => true, static _ => { }, "Locked on").Enabled(false))
                .AlignItems(Align.Start).Gap(8)),
        Example("Invalid state",
            Column(
                Text("An invalid checkbox draws its box and mark in the error roles and is announced as invalid.").Wrap(),
                MaterialUI.Checkbox(() => Accept, value => Accept = value, "Accept the terms").Invalid()).Gap(12).AlignItems(Align.Start)));
}
