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
    [State] private partial string BarAction { get; set; } = "Choose an action";
    [State] private partial string LastAction { get; set; } = "Scroll the document to try the toolbar behavior.";

    protected override Node Build()
    {
        var toolbar = MaterialUI.FloatingToolbar(() => Expanded, value => Expanded = value,
            "More editing actions", Icons.Edit, Icons.Close,
            vertical: true, vibrant: false,
            after => MaterialUI.IconButton("Undo", Icons.Undo, () => { LastAction = "Undo"; after(); }),
            after => MaterialUI.IconButton("Copy", Icons.ContentCopy, () => { LastAction = "Copied"; after(); }),
            after => MaterialUI.IconButton("Add", Icons.Add, () => { LastAction = "Added item"; after(); }));
        ScrollViewNode document = ScrollView(Column(Enumerable.Range(1, 40)
                .Select(i => Text($"Document paragraph {i}. Scroll here to collapse or reveal the toolbar.")
                    .Wrap().Padding(12, 10)).ToArray()).Gap(4), ScrollAxes.Vertical)
            .ScrollBars(true).Height(280).Grow().Background(MaterialColors.SurfaceContainerLow)
            .CornerRadius(MaterialCorners.Medium);
        toolbar.BindScrollHost(document);

        return Sections(
            Example("Docked standard toolbar", MaterialUI.DockedToolbar(
                Enumerable.Range(1, 4).Select(i => MaterialUI.IconButton($"Action {i}", i == 1 ? Icons.Add : Icons.ContentCopy,
                    () => LastAction = $"Standard action {i}")).ToArray()).Width(360)),
            Example("Flexible bottom app bar",
                Column(
                    MaterialUI.FlexibleBottomAppBar(
                        [
                            MaterialUI.IconButton("Undo", Icons.Undo, () => BarAction = "Undo"),
                            MaterialUI.IconButton("Copy", Icons.ContentCopy, () => BarAction = "Copied"),
                            MaterialUI.IconButton("Add", Icons.Add, () => BarAction = "Added item"),
                            MaterialUI.IconButton("Archive", Icons.Archive, () => BarAction = "Archived"),
                        ],
                        MaterialDockedToolbarArrangement.Fixed, expandedHeight: 80, fixedSpacing: 16,
                        contentPadding: new Insets(20, 8), containerColor: MaterialColors.TertiaryContainer),
                    Text(() => BarAction).TextStyle(MaterialTypography.BodyMedium).Wrap())
                    .Gap(12).AlignItems(Align.Stretch),
                "Four actions sit 16 pixels apart in a taller bar. Scroll sideways if they do not fit."),
            Example("Docked vibrant toolbar (scroll to more actions)", MaterialUI.VibrantDockedToolbar(
                Enumerable.Range(1, 8).Select(i => MaterialUI.IconButton($"Action {i}", i == 1 ? Icons.Add : Icons.ContentCopy,
                    () => LastAction = $"Vibrant action {i}")).ToArray()).Width(260)),
            Example("Standard horizontal toolbar", MaterialUI.HorizontalFloatingToolbar(
                MaterialUI.IconButton("Undo", Icons.Undo, () => LastAction = "Undo"),
                MaterialUI.IconButton("Copy", Icons.ContentCopy, () => LastAction = "Copied"),
                MaterialUI.IconButton("Add", Icons.Add, () => LastAction = "Added item"))),
            Example("Standard toolbar with FAB", MaterialUI.HorizontalFloatingToolbarWithFab(
                MaterialUI.FloatingToolbarFab("Create", Icons.Add, () => LastAction = "Created item"),
                MaterialUI.IconButton("Copy", Icons.ContentCopy, () => LastAction = "Copied"),
                MaterialUI.IconButton("Archive", Icons.Archive, () => LastAction = "Archived"))),
            Example("Vibrant toolbar with FAB", MaterialUI.VibrantHorizontalFloatingToolbarWithFab(
                MaterialUI.VibrantFloatingToolbarFab("Create", Icons.Add, () => LastAction = "Created item"),
                MaterialUI.IconButton("Copy", Icons.ContentCopy, () => LastAction = "Copied"),
                MaterialUI.IconButton("Archive", Icons.Archive, () => LastAction = "Archived"))),
            Example("Vertical toolbar", MaterialUI.VerticalFloatingToolbar(
                MaterialUI.IconButton("Undo", Icons.Undo, () => LastAction = "Undo"),
                MaterialUI.IconButton("Add", Icons.Add, () => LastAction = "Added item"))),
            Example("Vibrant vertical toolbar with FAB", MaterialUI.VibrantVerticalFloatingToolbarWithFab(
                MaterialUI.VibrantFloatingToolbarFab("Create", Icons.Add, () => LastAction = "Created item"),
                MaterialUI.IconButton("Copy", Icons.ContentCopy, () => LastAction = "Copied"),
                MaterialUI.IconButton("Archive", Icons.Archive, () => LastAction = "Archived"))),
            Example("Collapse and expand: scroll 40 down or up, or press the FAB", Column(
                Text("The toolbar keeps its place while it collapses toward the FAB, and the FAB grows from 56 to 80."),
                Row(document, toolbar).Gap(16).AlignItems(Align.End).Height(280),
                Text(() => LastAction)).Gap(12).AlignItems(Align.Stretch)));
    }
}
