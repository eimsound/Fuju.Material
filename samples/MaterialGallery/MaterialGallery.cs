using Fuju;
using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Material;
using Fuju.Theming;
using static Fuju.UI;
using static MaterialGallery.PageContent;

namespace MaterialGallery;

[Main]
sealed class MaterialGalleryApp : App
{
    protected override Window MainWindow()
    {
        MaterialDesign.Install();
        return Window("Material 3 Expressive Gallery", () => new Gallery());
    }
}

sealed partial class Gallery : Component
{
    private static readonly CatalogPage[] Pages =
    [
        new("home", "Home", "Start"),
        new("buttons", "Buttons", "Actions"),
        new("icon-buttons", "Icon buttons", "Actions"),
        new("fields", "Text fields", "Inputs"),
        new("selection", "Selection controls", "Inputs"),
        new("cards", "Cards", "Surfaces"),
        new("progress", "Progress", "Feedback"),
    ];

    [State] public partial string Current { get; set; } = "home";
    [State] public partial string Query { get; set; } = "";
    [State] public partial bool Dark { get; set; }
    [State] public partial bool Expanded { get; set; }

    private MaterialSearchBarNode _search = null!;

    protected override Node Build()
    {
        _search = MaterialSearchBar.Create(() => Query, value => Query = value, "Search gallery",
            SubmitSearch, () => Dynamic(SearchResults)).Width(360).MinWidth(120);
        Node MakeRail(MaterialNavigationRailMode mode) => MaterialNavigationRail.Create(
            () => Math.Max(0, Array.FindIndex(Pages, p => p.Id == Current)),
            index => Navigate(Pages[index].Id), Entries(), mode,
            header: Column(
                Show(() => Expanded, () => MaterialButton.Text("Compact", () => Expanded = false).AccessibleName("Toggle navigation width"),
                    () => MaterialButton.Text("Expand", () => Expanded = true).AccessibleName("Toggle navigation width")),
                Show(() => Dark, () => MaterialButton.Text("Light", () => Dark = false).AccessibleName("Switch to light palette"),
                    () => MaterialButton.Text("Dark", () => Dark = true).AccessibleName("Switch to dark palette")))
                .Gap(4), accessibleName: "Gallery pages");
        Node rail = Show(() => Expanded, () => MakeRail(MaterialNavigationRailMode.Expanded),
            () => MakeRail(MaterialNavigationRailMode.Collapsed));

        return Column(
            Row(Text("Material 3 Expressive").TextStyle(MaterialTypography.TitleLarge).MaxLines(1), Spacer(), _search)
                .AlignItems(Align.Center).Gap(16).Padding(20),
            Row(rail, Dynamic(() => Scroll(Column(ActivePage()).Padding(28).Gap(20).AlignItems(Align.Stretch))
                    .ScrollBars(true))
                    .Grow().Background(MaterialColors.Surface).Foreground(MaterialColors.OnSurface))
                .Grow().AlignItems(Align.Stretch))
            .AlignItems(Align.Stretch)
            .Theme(() => Dark ? MaterialTheme.Dark : MaterialTheme.Light)
            .Shortcut(new KeyChord(Key.FromCodePoint('f'), KeyModifiers.Primary), () => _search.Field.Focus());
    }

    private static MaterialNavigationRailEntry[] Entries()
    {
        var entries = new List<MaterialNavigationRailEntry>();
        string? group = null;
        foreach (CatalogPage page in Pages)
        {
            if (page.Group != group)
            {
                group = page.Group;
                if (group is not null) entries.Add(MaterialNavigationRailEntry.GroupHeading(group));
            }
            entries.Add(MaterialNavigationRailEntry.Destination(page.Title));
        }
        return entries.ToArray();
    }

    private Node SearchResults()
    {
        string query = Query.Trim();
        CatalogPage[] matches = Pages.Where(p => query.Length == 0 ||
            p.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            (p.Group?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false)).ToArray();
        return Column(matches.Length == 0 ? [Text("No matching pages").Padding(12)] : matches.Select(p =>
            MaterialButton.Text($"{p.Title}  ·  {p.Group ?? "Gallery"}", () => Navigate(p.Id))
                .AccessibleName($"Open {p.Title}")).ToArray()).Gap(4).AlignItems(Align.Stretch);
    }

    private void SubmitSearch(string query)
    {
        CatalogPage? match = Pages.FirstOrDefault(p => p.Title.Contains(query.Trim(), StringComparison.OrdinalIgnoreCase) ||
            (p.Group?.Contains(query.Trim(), StringComparison.OrdinalIgnoreCase) ?? false));
        if (match is not null) Navigate(match.Id);
    }

    private void Navigate(string id)
    {
        Current = id;
        Query = "";
        _search.Collapse();
    }

    private Node ActivePage() => Current switch
    {
        "buttons" => new ButtonsPage(),
        "icon-buttons" => new IconButtonsPage(),
        "fields" => new FieldsPage(),
        "selection" => new SelectionPage(),
        "cards" => new CardsPage(),
        "progress" => new ProgressPage(),
        _ => new HomePage(Navigate),
    };
}

sealed record CatalogPage(string Id, string Title, string? Group);

sealed class HomePage(Action<string> navigate) : Component
{
    protected override Node Build() => Column(
        Text("Explore the Material 3 Expressive controls").TextStyle(MaterialTypography.HeadlineMedium),
        Text("A catalog of buttons, inputs, surfaces and feedback. Use the navigation rail or search to open a page."),
        Wrap(
            PageCard("Buttons", "Five button treatments and toggle buttons", "buttons"),
            PageCard("Icon buttons", "Named icon actions", "icon-buttons"),
            PageCard("Text fields", "Filled, outlined and decorated fields", "fields"),
            PageCard("Selection controls", "Checkboxes, radio buttons and switches", "selection"),
            PageCard("Cards", "Elevated, filled and outlined surfaces", "cards"),
            PageCard("Progress", "Determinate and indeterminate indicators", "progress"))
        .Gap(12)).Gap(20).AlignItems(Align.Stretch);

    private Node PageCard(string title, string body, string id) => MaterialCard.Outlined(
        Column(Text(title).TextStyle(MaterialTypography.TitleMedium), Text(body),
            MaterialButton.Text("Open page", () => navigate(id))).Gap(12).Padding(18));
}

sealed partial class ButtonsPage : Component
{
    [State] public partial int Clicks { get; set; }
    [State] public partial bool Favorite { get; set; }
    protected override Node Build() => Column(
        PageHeading("Buttons", "Actions with five Material button treatments and selected states."),
        Text("Button treatments").TextStyle(MaterialTypography.TitleMedium),
        Wrap(MaterialButton.Elevated("Elevated", () => Clicks++), MaterialButton.Filled("Filled", () => Clicks++),
            MaterialButton.FilledTonal("Tonal", () => Clicks++), MaterialButton.Outlined("Outlined", () => Clicks++),
            MaterialButton.Text("Text", () => Clicks++), MaterialButton.Filled("Disabled", () => { }).Enabled(false)).Gap(10),
        Text(() => $"Button actions: {Clicks}"),
        Text("Toggle buttons").TextStyle(MaterialTypography.TitleMedium),
        Wrap(MaterialButton.FilledToggle("Favorite", () => Favorite, v => Favorite = v),
            MaterialButton.OutlinedToggle("Notifications", () => Favorite, v => Favorite = v)).Gap(10))
        .Gap(18).AlignItems(Align.Stretch);
}

sealed partial class IconButtonsPage : Component
{
    private static readonly VectorPath Add = new PathBuilder { ViewBox = new Rect(0, 0, 24, 24) }
        .MoveTo(11, 5).LineTo(13, 5).LineTo(13, 11).LineTo(19, 11).LineTo(19, 13).LineTo(13, 13)
        .LineTo(13, 19).LineTo(11, 19).LineTo(11, 13).LineTo(5, 13).LineTo(5, 11).LineTo(11, 11).Close().ToPath();
    private static readonly VectorPath Pin = new PathBuilder { ViewBox = new Rect(0, 0, 24, 24) }
        .MoveTo(7, 4).LineTo(17, 4).LineTo(15, 10).LineTo(19, 14).LineTo(13, 14).LineTo(13, 20)
        .LineTo(11, 20).LineTo(11, 14).LineTo(5, 14).LineTo(9, 10).Close().ToPath();
    [State] public partial int Count { get; set; }
    [State] public partial bool Pinned { get; set; }
    protected override Node Build() => Column(PageHeading("Icon buttons", "Compact actions with accessible names."),
        Row(MaterialIconButton.Filled("Add item", Add, () => Count++),
            MaterialIconButton.FilledTonalToggle("Pin item", Pin, () => Pinned, value => Pinned = value)).Gap(12),
        Text(() => $"Items added: {Count}; pinned: {Pinned}")) .Gap(18).AlignItems(Align.Stretch);
}

sealed partial class FieldsPage : Component
{
    [State] public partial string Name { get; set; } = "";
    protected override Node Build() => Column(PageHeading("Text fields", "Editable fields with supporting, error and adornment examples."),
        MaterialTextField.Filled(() => Name, v => Name = v).Label("Your name").Supporting("Type here; this field is editable").Width(360),
        MaterialTextField.Outlined("").Label("Website").Placeholder("example.com").Prefix("https://").Suffix("↗").Rounded().Tonal().Width(360),
        MaterialTextField.Outlined("not-an-email").Label("Email").Error("Enter a valid email address").Width(360))
        .Gap(18).AlignItems(Align.Start);
}

sealed partial class SelectionPage : Component
{
    [State] public partial bool? AllTasks { get; set; } = null;
    [State] public partial bool IncludeArchived { get; set; }
    [State] public partial int Delivery { get; set; }
    [State] public partial bool WiFi { get; set; }
    [State] public partial bool Bluetooth { get; set; } = true;
    protected override Node Build()
    {
        var group = new RadioGroup();
        return Column(PageHeading("Selection controls", "Checkboxes, mutually exclusive radio options and switches."),
            MaterialCheckbox.Create(() => AllTasks, v => AllTasks = v, "Select all tasks"),
            Text(() => $"Task selection: {AllTasks switch { true => "all selected", false => "none selected", null => "mixed" }}"),
            MaterialCheckbox.Create(() => IncludeArchived, v => IncludeArchived = v, "Include archived items"),
            MaterialCheckbox.Create(() => false, _ => { }, "Locked by your administrator").Enabled(false),
            Column(MaterialRadioButton.Add(group, () => Delivery == 0, () => Delivery = 0, "Email"),
                MaterialRadioButton.Add(group, () => Delivery == 1, () => Delivery = 1, "Text message"),
                MaterialRadioButton.Add(group, () => Delivery == 2, () => Delivery = 2, "Courier (unavailable)", () => false))
                .Role(SemanticRole.RadioGroup).AccessibleName("Delivery method"),
            Text(() => $"Delivery method: {Delivery switch { 0 => "Email", 1 => "Text message", _ => "Courier" }}"),
            MaterialSwitch.Create(() => WiFi, v => WiFi = v, "Wi-Fi"),
            MaterialSwitch.WithIcon(() => Bluetooth, v => Bluetooth = v, "Bluetooth with selected icon"),
            MaterialSwitch.Create(() => false, _ => { }, "Location services (unavailable)").Enabled(false))
            .Gap(12).AlignItems(Align.Start);
    }
}

sealed partial class CardsPage : Component
{
    [State] public partial int CardActions { get; set; }
    [State] public partial int ChildActions { get; set; }
    protected override Node Build() => Column(PageHeading("Cards", "Material surfaces can contain content or act as a named action."),
        Wrap(MaterialCard.Elevated(Text("Elevated card").Padding(16)), MaterialCard.Filled(Text("Filled card").Padding(16)),
            MaterialCard.Outlined(Text("Outlined card").Padding(16)),
            MaterialCard.Filled(Column(Text("Open details card"), MaterialButton.Text("Child action", () => ChildActions++)).Gap(8).Padding(16),
                () => CardActions++, "Open details")).Gap(12),
        Text(() => $"Card actions: {CardActions}; child actions: {ChildActions}")) .Gap(18).AlignItems(Align.Stretch);
}

sealed partial class ProgressPage : Component
{
    [State] public partial double Progress { get; set; } = 0.35;
    protected override Node Build() => Column(PageHeading("Progress", "Determinate and indeterminate linear, wavy and circular indicators."),
        Wrap(MaterialButton.Text("Advance progress", () => Progress = Progress >= 1 ? 0 : Math.Min(1, Progress + 0.2)),
            MaterialProgress.Linear(() => Progress).AccessibleName("Linear progress"), Text(() => $"{Progress:P0}")).Gap(12),
        Wrap(MaterialProgress.Linear().AccessibleName("Indeterminate linear progress"),
            MaterialProgress.LinearWavy(() => Progress).AccessibleName("Wavy linear progress"),
            MaterialProgress.LinearWavy().AccessibleName("Indeterminate wavy linear progress"),
            MaterialProgress.Circular(() => Progress).AccessibleName("Circular progress"),
            MaterialProgress.Circular().AccessibleName("Indeterminate circular progress"),
            MaterialProgress.CircularWavy().AccessibleName("Indeterminate circular progress")).Gap(18))
        .Gap(20).AlignItems(Align.Stretch);
}

static class PageContent
{
public static Node PageHeading(string title, string description) => Column(
    Text(title).TextStyle(MaterialTypography.HeadlineMedium).Role(SemanticRole.Heading).Heading(1),
    Text(description).TextStyle(MaterialTypography.BodyLarge).Foreground(MaterialColors.OnSurfaceVariant)).Gap(6);
}
