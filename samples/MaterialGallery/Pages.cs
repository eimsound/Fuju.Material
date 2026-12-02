using System.Runtime.CompilerServices;
using Fuju;
using Fuju.Accessibility;
using Fuju.Material;
using Fuju.Theming;
using static Fuju.UI;
using static MaterialGallery.Examples;
using Icons = Fuju.MaterialIcons.Outlined;

namespace MaterialGallery;

static class Examples
{
    private static readonly FontFamily CodeFont = new("Cascadia Mono", "Menlo", "DejaVu Sans Mono");

    public static Node Example(string title, Node demo, [CallerArgumentExpression(nameof(demo))] string source = "")
    {
        source = FormatSource(source);
        var showSource = new Signal<bool>(Gallery.ShowCode.Get()());
        Node copy = MaterialButton.Text("Copy", static () => { }, Icons.ContentCopy).Clickable(async () =>
        {
            AppWindow window = AppWindow.Current;
            if (window.Clipboard is { } clipboard && await clipboard.SetTextAsync(source))
                window.Announce("Code copied");
        });
        return Column(
                Text(title).TextStyle(MaterialTypography.TitleMedium).Heading(2).Wrap(),
                Column(
                    Stack(demo).AlignItems(Align.Stretch).Padding(16)
                        .Background(MaterialColors.SurfaceContainerLowest),
                    Column(
                        Row(
                            MaterialButton.FilledTonalToggle("Code", () => showSource.Value, value => showSource.Value = value, Icons.Code)
                                .AccessibleName("Show code"),
                            Spacer().Grow(), copy)
                            .AlignItems(Align.Center).Padding(8, 4),
                        Show(() => showSource.Value, () =>
                            ScrollView(Text(source).Font(CodeFont).FontSize(13).Selectable()
                                    .AccessibleName("Example source code"), ScrollAxes.Horizontal)
                                .ScrollBars(true).Padding(16, 0, 16, 12)
                                .Direction(LayoutDirection.LeftToRight)))
                        .AlignItems(Align.Stretch)
                        .Background(MaterialColors.SurfaceContainerLow)
                        .Border(new Insets(0, 1, 0, 0), MaterialColors.OutlineVariant))
                    .AlignItems(Align.Stretch)
                    .Border(1, MaterialColors.OutlineVariant).CornerRadius(MaterialShapes.Medium).Clip())
            .AlignItems(Align.Stretch).Gap(8);
    }

    public static ColumnLayout Sections(params Node[] sections) =>
        Column(sections).AlignItems(Align.Stretch).Gap(24);

    private static string FormatSource(string source)
    {
        string[] lines = source.ReplaceLineEndings("\n").Split('\n');
        if (lines.Length == 1)
            return source;

        // CallerArgumentExpression starts at the first token, but preserves the call site's indent on later lines.
        string last = lines[^1];
        int indent = Math.Max(0, last.Length - last.TrimStart().Length);
        for (int i = 1; i < lines.Length; i++)
        {
            int leading = lines[i].Length - lines[i].TrimStart().Length;
            lines[i] = lines[i][Math.Min(indent, leading)..];
        }
        return string.Join('\n', lines);
    }
}

sealed partial class ButtonsPage : Component
{
    [State] private partial int Clicks { get; set; }
    [State] private partial bool Favorite { get; set; }

    protected override Node Build() => Sections(
        Example("Button treatments",
            Column(
                Wrap(MaterialButton.Elevated("Elevated", () => Clicks++),
                    MaterialButton.Filled("Filled", () => Clicks++),
                    MaterialButton.FilledTonal("Tonal", () => Clicks++),
                    MaterialButton.Outlined("Outlined", () => Clicks++),
                    MaterialButton.Text("Text", () => Clicks++)).Gap(8),
                Text(() => $"Button actions: {Clicks}")).Gap(12)),
        Example("Disabled button", MaterialButton.Filled("Disabled", static () => { }).Enabled(false).AlignSelf(Align.Start)),
        Example("Toggle button", MaterialButton.FilledToggle("Favorite", () => Favorite, value => Favorite = value).AlignSelf(Align.Start)));
}

sealed partial class IconButtonsPage : Component
{
    [State] private partial int Count { get; set; }
    [State] private partial bool Pinned { get; set; }

    protected override Node Build() => Sections(
        Example("Icon actions",
            Column(
                Wrap(MaterialIconButton.Standard("Add item", Icons.Add, () => Count++),
                    MaterialIconButton.Filled("Add item (filled)", Icons.Add, () => Count++),
                    MaterialIconButton.Outlined("Add item (outlined)", Icons.Add, () => Count++)).Gap(8),
                Text(() => $"Items added: {Count}")).Gap(12)),
        Example("Toggle icon",
            MaterialIconButton.FilledTonalToggle("Pin item", Icons.Keep, () => Pinned, value => Pinned = value)
                .AlignSelf(Align.Start)));
}

sealed partial class FabPage : Component
{
    [State] private partial int Count { get; set; }

    protected override Node Build() => Sections(
        Example("Small, standard and large FABs",
            Column(
                Wrap(MaterialFab.Small("Add (small)", Icons.Add, () => Count++),
                    MaterialFab.Standard("Add", Icons.Add, () => Count++),
                    MaterialFab.Large("Add (large)", Icons.Add, () => Count++)).Gap(16).AlignItems(Align.Center),
                Text(() => $"Items added: {Count}")).Gap(12)),
        Example("Extended FAB", MaterialFab.Extended("Create", Icons.Add, () => Count++).AlignSelf(Align.Start)));
}

sealed partial class FieldsPage : Component
{
    [State] private partial string Name { get; set; } = "";

    protected override Node Build() => Sections(
        Example("Filled text field",
            MaterialTextField.Filled(() => Name, value => Name = value).Label("Your name")
                .Supporting("Enter the name you want to display.").MaxWidth(320)),
        Example("Outlined with adornments",
            MaterialTextField.Outlined("").Label("Website").Placeholder("example.com").Prefix("https://").Suffix("↗")
                .Rounded().Tonal().MaxWidth(320)),
        Example("Error message",
            MaterialTextField.Outlined("not-an-email").Label("Email").Error("Enter a valid email address").MaxWidth(320)));
}

sealed partial class CheckboxPage : Component
{
    [State] private partial bool? AllTasks { get; set; }
    [State] private partial bool IncludeArchived { get; set; }

    protected override Node Build() => Sections(
        Example("Two-state checkbox", MaterialCheckbox.Create(() => IncludeArchived, value => IncludeArchived = value, "Include archived items")),
        Example("Mixed and disabled states",
            Column(
                MaterialCheckbox.Create(() => AllTasks, value => AllTasks = value, "Select all tasks"),
                Text(() => AllTasks switch { true => "All selected", false => "None selected", null => "Some selected" }),
                MaterialCheckbox.Create(() => false, static _ => { }, "Locked option").Enabled(false))
                .AlignItems(Align.Start).Gap(8)));
}

sealed partial class RadioPage : Component
{
    [State] private partial int Delivery { get; set; }

    protected override Node Build()
    {
        var group = new RadioGroup();
        return Example("Delivery method",
            Column(
                MaterialRadioButton.Add(group, () => Delivery == 0, () => Delivery = 0, "Email"),
                MaterialRadioButton.Add(group, () => Delivery == 1, () => Delivery = 1, "Text message"),
                MaterialRadioButton.Add(group, () => Delivery == 2, () => Delivery = 2, "Courier", () => false))
                .Gap(8).Role(SemanticRole.RadioGroup).AccessibleName("Delivery method"));
    }
}

sealed partial class SwitchPage : Component
{
    [State] private partial bool WiFi { get; set; }
    [State] private partial bool Bluetooth { get; set; } = true;

    protected override Node Build() => Sections(
        Example("Standard switch", MaterialSwitch.Create(() => WiFi, value => WiFi = value, "Wi-Fi")),
        Example("Switch with selected icon", MaterialSwitch.WithIcon(() => Bluetooth, value => Bluetooth = value, "Bluetooth")),
        Example("Disabled switch", MaterialSwitch.Create(() => false, static _ => { }, "Location services").Enabled(false)));
}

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
        Example("Filter and removable input chips",
            Wrap(MaterialChip.Filter("Unread", () => Filtered, value => Filtered = value),
                Show(() => HasInput,
                    () => MaterialChip.Input("Alex", () => InputSelected, value => InputSelected = value, () => HasInput = false, Icons.Close),
                    () => MaterialChip.Suggestion("Restore Alex", () => HasInput = true))).Gap(8)));
}

sealed partial class SlidersPage : Component
{
    [State] private partial double Level { get; set; } = 0.35;
    [State] private partial double Step { get; set; } = 0.5;
    [State] private partial double Start { get; set; } = 0.25;
    [State] private partial double End { get; set; } = 0.75;

    protected override Node Build() => Sections(
        Example("Continuous",
            Column(MaterialSlider.Create(() => Level, value => Level = value, name: "Volume"), Text(() => $"{Level:P0}"))
                .MaxWidth(380).Gap(8)),
        Example("Discrete",
            Column(MaterialSlider.Create(() => Step, value => Step = value, steps: 3, name: "Brightness"), Text(() => $"{Step:P0}"))
                .MaxWidth(380).Gap(8)),
        Example("Range",
            Column(MaterialSlider.Range(() => Start, value => Start = value, () => End, value => End = value),
                Text(() => $"{Start:P0} – {End:P0}")).MaxWidth(380).Gap(8)));
}

sealed partial class SearchPage : Component
{
    private static readonly string[] Topics = ["Buttons", "Cards", "Chips", "Progress", "Sliders", "Switches"];
    [State] private partial string Query { get; set; } = "";
    [State] private partial string Selected { get; set; } = "";

    protected override Node Build() => Example("Docked suggestions",
        Column(MaterialSearchBar.Create(() => Query, value => Query = value, "Search example", value => Selected = value,
                () => Dynamic(() => Column(Topics.Where(name => name.Contains(Query, StringComparison.OrdinalIgnoreCase))
                    .Select(name => MaterialButton.Text(name, () => Selected = name)).ToArray())))
                .MaxWidth(320),
            Text(() => Selected.Length == 0 ? "Type to filter topics." : $"Selected: {Selected}")).Gap(12));
}

sealed partial class RailPage : Component
{
    [State] private partial int Selection { get; set; }

    protected override Node Build() => Example("Expanded rail",
        Row(MaterialNavigationRail.Create(() => Selection, value => Selection = value,
                [MaterialNavigationRailEntry.Destination("Inbox", Icons.Inbox),
                 MaterialNavigationRailEntry.Destination("Archive", Icons.Archive)],
                MaterialNavigationRailMode.Expanded).Height(180).Padding(0),
            Text(() => Selection == 0 ? "Inbox" : "Archive").Wrap().Grow())
            .Gap(12).AlignItems(Align.Center));
}

sealed partial class CardsPage : Component
{
    [State] private partial int CardActions { get; set; }
    [State] private partial int ChildActions { get; set; }

    protected override Node Build() => Sections(
        Example("Card treatments",
            Wrap(MaterialCard.Elevated(Text("Elevated").Padding(16)),
                MaterialCard.Filled(Text("Filled").Padding(16)),
                MaterialCard.Outlined(Text("Outlined").Padding(16))).Gap(12)),
        Example("Clickable card with a child action",
            Column(
                MaterialCard.Filled(Column(Text("Open details"),
                        MaterialButton.Text("Child action", () => ChildActions++)).Gap(8).Padding(16),
                    () => CardActions++, "Open details").AlignSelf(Align.Start),
                Text(() => $"Card actions: {CardActions} · Child actions: {ChildActions}")).Gap(12)));
}

sealed partial class ProgressPage : Component
{
    [State] private partial double Progress { get; set; } = 0.35;

    protected override Node Build() => Sections(
        Example("Determinate indicators",
            Column(
                MaterialButton.Text("Advance progress", () => Progress = Progress >= 1 ? 0 : Math.Min(1, Progress + 0.2))
                    .AlignSelf(Align.Start),
                Text(() => $"{Progress:P0}"),
                MaterialProgress.Linear(() => Progress).AccessibleName("Linear progress"),
                MaterialProgress.LinearWavy(() => Progress).AccessibleName("Wavy linear progress"),
                Wrap(MaterialProgress.Circular(() => Progress).AccessibleName("Circular progress"),
                    MaterialProgress.CircularWavy(() => Progress).AccessibleName("Wavy circular progress")).Gap(16)).Gap(12)),
        Example("Indeterminate indicators",
            Column(
                MaterialProgress.Linear().AccessibleName("Indeterminate linear progress"),
                MaterialProgress.LinearWavy().AccessibleName("Indeterminate wavy linear progress"),
                Wrap(MaterialProgress.Circular().AccessibleName("Indeterminate circular progress"),
                    MaterialProgress.CircularWavy().AccessibleName("Indeterminate wavy circular progress")).Gap(16)).Gap(12)));
}

sealed class SnackbarPage : Component
{
    private readonly MaterialSnackbarHost _host = new();

    protected override Node Build() => Example("Queue a message or an undo action",
        Column(
            Wrap(MaterialButton.Filled("Show message", () => _ = _host.Show("Changes saved")),
                MaterialButton.Outlined("Show undo action", () => _ = _host.Show("Item archived", "Undo",
                    withDismissAction: true))).Gap(8),
            Stack(_host).AlignItems(Align.Stretch).Height(116)).Gap(12));
}
