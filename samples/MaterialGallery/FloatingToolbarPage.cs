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

sealed partial class FloatingToolbarPage : Component
{
    [State] private partial bool Expanded { get; set; } = true;
    [State] private partial string LastAction { get; set; } = "Scroll the document to try the toolbar behavior.";

    protected override Node Build()
    {
        var toolbar = MaterialFloatingToolbar.Create(() => Expanded, value => Expanded = value,
            "More editing actions", Icons.Add, Icons.Close,
            vertical: false, vibrant: false,
            after => MaterialIconButton.Standard("Undo", Icons.ContentCopy, () => { LastAction = "Undo"; after(); }),
            after => MaterialIconButton.Standard("Add", Icons.Add, () => { LastAction = "Added item"; after(); }));
        ScrollViewNode document = ScrollView(Column(Enumerable.Range(1, 18)
                .Select(i => Text($"Document paragraph {i}. Scroll here to collapse or reveal the toolbar.")
                    .Wrap().Padding(12, 10)).ToArray()).Gap(4), ScrollAxes.Vertical)
            .ScrollBars(true).Height(180).Grow().Background(MaterialColors.SurfaceContainerLow)
            .CornerRadius(MaterialCorners.Medium);
        toolbar.BindScrollHost(document);

        return Sections(
            Example("Docked standard toolbar (scroll to more actions)", MaterialDockedToolbar.Standard(
                Enumerable.Range(1, 8).Select(i => MaterialIconButton.Standard($"Action {i}", i == 1 ? Icons.Add : Icons.ContentCopy,
                    () => LastAction = $"Standard action {i}")).ToArray()).Width(260)),
            Example("Docked vibrant toolbar (scroll to more actions)", MaterialDockedToolbar.Vibrant(
                Enumerable.Range(1, 8).Select(i => MaterialIconButton.Standard($"Action {i}", i == 1 ? Icons.Add : Icons.ContentCopy,
                    () => LastAction = $"Vibrant action {i}")).ToArray()).Width(260)),
            Example("Standard horizontal toolbar", MaterialFloatingToolbar.Horizontal(
                MaterialIconButton.Standard("Undo", Icons.ContentCopy, () => LastAction = "Undo"),
                MaterialIconButton.Standard("Add", Icons.Add, () => LastAction = "Added item"))),
            Example("Emphasized toolbar with FAB", MaterialFloatingToolbar.VibrantHorizontalWithFab(
                MaterialFab.Standard("Create", Icons.Add, () => LastAction = "Created item"),
                MaterialIconButton.Standard("Copy", Icons.ContentCopy, () => LastAction = "Copied"),
                MaterialIconButton.Standard("Archive", Icons.Archive, () => LastAction = "Archived"))),
            Example("Vertical toolbar", MaterialFloatingToolbar.Vertical(
                MaterialIconButton.Standard("Undo", Icons.ContentCopy, () => LastAction = "Undo"),
                MaterialIconButton.Standard("Add", Icons.Add, () => LastAction = "Added item"))),
            Example("Emphasized vertical toolbar with FAB", MaterialFloatingToolbar.VibrantVerticalWithFab(
                MaterialFab.Standard("Create", Icons.Add, () => LastAction = "Created item"),
                MaterialIconButton.Standard("Copy", Icons.ContentCopy, () => LastAction = "Copied"),
                MaterialIconButton.Standard("Archive", Icons.Archive, () => LastAction = "Archived"))),
            Example("Scroll to collapse and expand", Column(
                Text("Scroll down in the document to collapse the action slots. Scroll up to reveal them again."),
                Row(toolbar, document).Gap(16).AlignItems(Align.Start).Height(200),
                Text(() => LastAction)).Gap(12).AlignItems(Align.Start)));
    }
}
