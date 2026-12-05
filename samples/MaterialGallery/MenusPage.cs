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

/// <summary>Baseline and expressive menu examples.</summary>
sealed partial class MenusPage : Component
{
    [State] private partial string Selection { get; set; } = "No action selected";
    [State] private partial bool Grid { get; set; } = true;
    [State] private partial int Density { get; set; }

    protected override Node Build() => Sections(
        Example("Baseline dropdown menu",
            Column(
                MaterialMenus.Attach(
                    MaterialButton.Outlined("More actions", static () => { }, Icons.MoreVert),
                    () =>
                    [
                        MaterialMenus.Item("Edit", () => Selection = "Edited", Icons.Edit),
                        MaterialMenus.Item("Duplicate", () => Selection = "Duplicated", Icons.ContentCopy),
                        MaterialMenus.Separator(),
                        MaterialMenus.Item("Archive", () => Selection = "Archived", Icons.Archive),
                        MaterialMenus.Item("Delete", () => Selection = "Deleted", Icons.Delete, static () => false),
                    ]),
                Text(() => Selection)).Gap(12).AlignItems(Align.Start)),
        Example("Expressive vibrant menu",
            Column(
                MaterialMenus.Attach(
                    MaterialButton.Filled("More actions", static () => { }, Icons.MoreVert),
                    () =>
                    [
                        MaterialMenus.Item("Rename", () => Selection = "Renamed", Icons.Edit),
                        MaterialMenus.Item("Share", () => Selection = "Shared", Icons.ContentCopy),
                        MaterialMenus.Separator(),
                        MaterialMenus.Item("Delete", () => Selection = "Deleted", Icons.Delete),
                    ], MaterialMenus.Variant.Vibrant),
                Text(() => Selection)).Gap(12).AlignItems(Align.Start)),
        Example("Items with a second line and a trailing hint",
            Column(
                MaterialMenus.Attach(
                    MaterialButton.Outlined("Export options", static () => { }, Icons.ContentCopy),
                    () =>
                    [
                        MaterialMenus.Item("Copy link", () => Selection = "Link copied", Icons.ContentCopy,
                            trailing: "Ctrl+L", supporting: "Copies a shareable link to this document"),
                        MaterialMenus.Item("Download", () => Selection = "Downloaded", Icons.Archive,
                            trailing: "Ctrl+D", supporting: "Saves every row as a comma separated file"),
                        MaterialMenus.Separator(),
                        MaterialMenus.Item("Print", () => Selection = "Printed", Icons.Edit, trailing: "Ctrl+P"),
                    ]),
                Text(() => Selection)).Gap(12).AlignItems(Align.Start)),
        Example("Checkable rows",
            Column(
                MaterialMenus.Attach(
                    MaterialButton.Outlined("View options", static () => { }, Icons.MoreVert),
                    () =>
                    [
                        MaterialMenus.Toggle("Show grid", () => Grid, value => Grid = value, Icons.ViewColumn),
                        MaterialMenus.Radio("Comfortable", () => Density == 0, () => Density = 0),
                        MaterialMenus.Radio("Compact", () => Density == 1, () => Density = 1),
                    ]),
                Text(() => $"Grid {Grid}, density {Density}")).Gap(12).AlignItems(Align.Start)));
}
