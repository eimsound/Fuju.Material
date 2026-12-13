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

/// <summary>The classic dropdown menu and the expressive menu group, in its standard and vibrant colours.</summary>
sealed partial class MenusPage : Component
{
    [State] private partial string Selection { get; set; } = "No action selected";
    [State] private partial bool Grid { get; set; } = true;
    [State] private partial int Density { get; set; }

    protected override Node Build() => Sections(
        Example("Dropdown menu",
            Column(
                MaterialMenus.Attach(
                    MaterialUI.OutlinedButton("More actions", static () => { }, Icons.MoreVert),
                    () =>
                    [
                        MaterialUI.MenuItem("Edit", () => Selection = "Edited", Icons.Edit),
                        MaterialUI.MenuItem("Duplicate", () => Selection = "Duplicated", Icons.ContentCopy),
                        MaterialUI.MenuSeparator(),
                        MaterialUI.MenuItem("Archive", () => Selection = "Archived", Icons.Archive),
                        MaterialUI.MenuItem("Delete", () => Selection = "Deleted", Icons.Delete, static () => false),
                    ]),
                Text(() => Selection)).Gap(12).AlignItems(Align.Start)),
        Example("Expressive vibrant menu",
            Column(
                MaterialMenus.Attach(
                    MaterialUI.FilledButton("More actions", static () => { }, Icons.MoreVert),
                    () =>
                    [
                        MaterialUI.MenuItem("Rename", () => Selection = "Renamed", Icons.Edit),
                        MaterialUI.MenuItem("Share", () => Selection = "Shared", Icons.ContentCopy),
                        MaterialUI.MenuSeparator(),
                        MaterialUI.MenuItem("Delete", () => Selection = "Deleted", Icons.Delete),
                    ], MaterialMenus.Variant.Vibrant),
                Text(() => Selection)).Gap(12).AlignItems(Align.Start)),
        Example("Items with a second line and a trailing hint",
            Column(
                MaterialMenus.Attach(
                    MaterialUI.OutlinedButton("Export options", static () => { }, Icons.ContentCopy),
                    () =>
                    [
                        MaterialUI.MenuItem("Copy link", () => Selection = "Link copied", Icons.ContentCopy,
                            trailing: "Ctrl+L", supporting: "Copies a shareable link to this document"),
                        MaterialUI.MenuItem("Download", () => Selection = "Downloaded", Icons.Archive,
                            trailing: "Ctrl+D", supporting: "Saves every row as a comma separated file"),
                        MaterialUI.MenuSeparator(),
                        MaterialUI.MenuItem("Print", () => Selection = "Printed", Icons.Edit, trailing: "Ctrl+P"),
                    ]),
                Text(() => Selection)).Gap(12).AlignItems(Align.Start)),
        Example("Expressive menu with a toggle and a choice",
            Column(
                MaterialMenus.Attach(
                    MaterialUI.FilledTonalButton("View", static () => { }, Icons.MoreVert),
                    () =>
                    [
                        MaterialUI.ToggleMenuItem("Show grid", () => Grid, value => Grid = value, Icons.ViewColumn),
                        MaterialUI.MenuSeparator(),
                        MaterialUI.RadioMenuItem("Comfortable", () => Density == 0, () => Density = 0),
                        MaterialUI.RadioMenuItem("Compact", () => Density == 1, () => Density = 1),
                        MaterialUI.MenuItem("Reset", () => { Grid = true; Density = 0; }, isEnabled: () => !Grid || Density != 0),
                    ], MaterialMenus.Variant.Standard),
                Text(() => $"Grid {Grid}, density {Density}")).Gap(12).AlignItems(Align.Start)),
        Example("Checkable rows in a dropdown menu",
            Column(
                MaterialMenus.Attach(
                    MaterialUI.OutlinedButton("View options", static () => { }, Icons.MoreVert),
                    () =>
                    [
                        MaterialUI.ToggleMenuItem("Show grid", () => Grid, value => Grid = value, Icons.ViewColumn),
                        MaterialUI.RadioMenuItem("Comfortable", () => Density == 0, () => Density = 0),
                        MaterialUI.RadioMenuItem("Compact", () => Density == 1, () => Density = 1),
                    ]),
                Text(() => $"Grid {Grid}, density {Density}")).Gap(12).AlignItems(Align.Start)));
}
