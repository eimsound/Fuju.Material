using System.Runtime.CompilerServices;
using System.Globalization;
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

sealed partial class BadgesPage : Component
{
    [State] private partial int Unread { get; set; } = 3;

    protected override Node Build() => Sections(
        Example("Standalone dot and count",
            Column(
                Row(MaterialBadge.Dot(), MaterialBadge.Content("New"), MaterialBadge.Content("12")).Gap(20).AlignItems(Align.Center),
                Text("A badge shows four characters at most: a count past 999 becomes 999+, and longer text keeps three characters and a plus.").Wrap(),
                Row(MaterialBadge.Number(1234), MaterialBadge.Number(() => Unread), MaterialBadge.Content("Pending"))
                    .Gap(20).AlignItems(Align.Center)).Gap(12).AlignItems(Align.Start)),
        Example("Badges attached to icon buttons",
            Row(
                MaterialBadge.Attached(
                    MaterialIconButton.Standard("Notifications", Icons.Notifications, () => Unread++), MaterialBadge.Dot()),
                MaterialBadge.Attached(
                    MaterialIconButton.Standard("Inbox", Icons.Inbox, () => Unread = 0),
                    MaterialBadge.Content(() => Unread.ToString())))
                .Gap(16).AlignItems(Align.Center)));
}

sealed partial class DividersPage : Component
{
    protected override Node Build() => Sections(
        Example("Horizontal and inset dividers",
            Column(
                Text("Account").TextStyle(MaterialTypography.TitleSmall),
                Text("Manage your profile and preferences."),
                MaterialDivider.Horizontal(),
                Text("Privacy").TextStyle(MaterialTypography.TitleSmall),
                Text("Review your privacy settings."),
                MaterialDivider.Horizontal(startInset: 24),
                Text("Notifications").TextStyle(MaterialTypography.TitleSmall))
                .Gap(8).AlignItems(Align.Stretch)),
        Example("Vertical dividers in a command row",
            Row(
                MaterialButton.Text("Bold", () => { }),
                MaterialButton.Text("Italic", () => { }),
                MaterialDivider.Vertical(topInset: 4, bottomInset: 4).Height(32),
                MaterialButton.Text("Copy", () => { }),
                MaterialButton.Text("Share", () => { }))
                .Gap(4).AlignItems(Align.Center)));
}

sealed partial class ListsPage : Component
{
    [State] private partial bool Selected { get; set; }
    [State] private partial int Density { get; set; }

    protected override Node Build() => Sections(
        Example("Single and multi-line slots",
            MaterialListItem.Group(false,
                MaterialListItem.Create(Text("Single-line item"), leading: Icon(Icons.Person).Width(24).Height(24), trailing: Text("›")),
                MaterialListItem.Create(Text("Two-line item"), supporting: Text("Supporting text explains the item."),
                    leading: Icon(Icons.Mail).Width(24).Height(24), trailing: Text("2")),
                MaterialListItem.Create(Text("Three-line item"), overline: Text("OVERLINE"),
                    supporting: Text("Supporting details can wrap when the page is narrow."), trailing: Text("Today")))),
        Example("Continuous selectable list with scrolling",
            ScrollView(MaterialListItem.Group(false,
                    MaterialListItem.Heading("Messages"),
                    MaterialListItem.Selectable(Text("Project update"), () => Selected, value => Selected = value,
                        supporting: Text("A new update is ready"), leading: Icon(Icons.Mail).Width(24).Height(24),
                        trailing: Text("9:41"), accessibleName: "Project update"),
                    MaterialDivider.Horizontal(startInset: 56),
                    MaterialListItem.Selectable(Text("Weekly summary"), () => false, static _ => { },
                        supporting: Text("Your weekly activity report"), leading: Icon(Icons.Description).Width(24).Height(24),
                        enabled: false, accessibleName: "Weekly summary"),
                    MaterialListItem.Create(Text("Archived"), supporting: Text("Older messages are available here."), trailing: Text("›")),
                    MaterialListItem.Create(Text("Drafts"), supporting: Text("Continue where you left off."), trailing: Text("3"))))
                .ScrollBars(true).Height(220).MaxWidth(480)),
        Example("Single choice list",
            MaterialListItem.Group(false,
                MaterialListItem.Radio(Text("Comfortable"), () => Density == 0, _ => Density = 0,
                    supporting: Text("More space between rows"), accessibleName: "Comfortable"),
                MaterialListItem.Radio(Text("Compact"), () => Density == 1, _ => Density = 1,
                    supporting: Text("More rows on the page"), accessibleName: "Compact"))),
        Example("Segmented list group",
            MaterialListItem.Group(true,
                MaterialListItem.Create(Text("Sound"), supporting: Text("Choose a notification sound."), segmented: true),
                MaterialListItem.Create(Text("Vibration"), supporting: Text("Control vibration patterns."), segmented: true),
                MaterialListItem.Create(Text("Do not disturb"), segmented: true, enabled: false))));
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
        Example("Sizes",
            Column(Wrap(
                MaterialButton.Filled("XS", () => Clicks++, size: MaterialButtonSize.XSmall),
                MaterialButton.Filled("Small", () => Clicks++, size: MaterialButtonSize.Small),
                MaterialButton.Filled("Medium", () => Clicks++, size: MaterialButtonSize.Medium),
                MaterialButton.Filled("Large", () => Clicks++, size: MaterialButtonSize.Large),
                MaterialButton.Filled("XL", () => Clicks++, size: MaterialButtonSize.XLarge)).Gap(8).AlignItems(Align.Center)).Gap(12)),
        Example("Square shape",
            Wrap(MaterialButton.Filled("Square", () => Clicks++, shape: MaterialButtonShape.Square),
                MaterialButton.Outlined("Square outlined", () => Clicks++, shape: MaterialButtonShape.Square)).Gap(8)),
        Example("Disabled button", MaterialButton.Filled("Disabled", static () => { }).Enabled(false).AlignSelf(Align.Start)),
        Example("Toggle button",
            Wrap(MaterialButton.FilledToggle("Favorite", () => Favorite, value => Favorite = value),
                MaterialButton.FilledTonalToggle("Favorite (tonal)", () => Favorite, value => Favorite = value),
                MaterialButton.OutlinedToggle("Favorite (outlined)", () => Favorite, value => Favorite = value)).Gap(8)));
}

sealed partial class ButtonGroupsPage : Component
{
    [State] private partial bool Bold { get; set; }
    [State] private partial bool Italic { get; set; }
    [State] private partial string LastAction { get; set; } = "Choose a format";

    protected override Node Build() => Sections(
        Example("Standard group",
            Column(StandardActions(),
                Text(() => LastAction)).Gap(12)),
        Example("Standard group at narrow width (overflow)",
            Column(Row(StandardActions().Width(180), Spacer().Grow()),
                Text(() => LastAction).Wrap()).Gap(12)),
        Example("Connected toggles",
            MaterialButtonGroup.ConnectedToggle(
                new MaterialButtonGroupItem(MaterialButton.FilledToggle("Bold", () => Bold, value => Bold = value), () => Bold),
                new MaterialButtonGroupItem(MaterialButton.FilledToggle("Italic", () => Italic, value => Italic = value), () => Italic))));

    private Node StandardActions() => MaterialButtonGroup.StandardWithOverflow(
        [
            new MaterialButtonGroupAction(MaterialButton.Filled("Copy", () => LastAction = "Copied"), "Copy", () => LastAction = "Copied"),
            new MaterialButtonGroupAction(MaterialButton.FilledTonal("Paste", () => LastAction = "Pasted"), "Paste", () => LastAction = "Pasted"),
            new MaterialButtonGroupAction(MaterialButton.Outlined("Cut", () => LastAction = "Cut"), "Cut", () => LastAction = "Cut"),
        ],
        Icons.MoreVert);
}

sealed partial class SplitButtonsPage : Component
{
    [State] private partial bool Expanded { get; set; }
    [State] private partial string LastAction { get; set; } = "No action yet";

    protected override Node Build() => Sections(
        Example("Primary action with a menu",
            Column(MaterialSplitButton.CreateMenu(MaterialButtonVariant.Filled, "Save", () => LastAction = "Saved",
                    "Save options", Icons.ExpandMore,
                    [MenuFlyoutItem("Save a copy", () => LastAction = "Copy saved"),
                     MenuFlyoutItem("Export", () => LastAction = "Exported")]),
                Text(() => LastAction)).Gap(12)),
        Example("Controlled trailing action",
            Column(MaterialSplitButton.Outlined("Share", () => LastAction = "Shared",
                    "Share options", Icons.ExpandMore, () => Expanded, value => Expanded = value),
                Show(() => Expanded, () => Text("Share options are open"))).Gap(12)),
        Example("Sizes",
            Wrap(Enumerable.Range(0, 5).Select(i => (MaterialButtonSize)i).Reverse()
                .Select(size => (Node)MaterialSplitButton.CreateMenu(MaterialButtonVariant.FilledTonal,
                    size.ToString(), () => LastAction = "Primary " + size, "Options", Icons.ExpandMore,
                    [MenuFlyoutItem("Option", () => LastAction = "Option")], size)).ToArray()).Gap(8).AlignItems(Align.Center)));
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
        Example("Sizes",
            Wrap(MaterialIconButton.Filled("XS", Icons.Add, () => Count++, MaterialIconButtonSize.XSmall),
                MaterialIconButton.Filled("Small", Icons.Add, () => Count++, MaterialIconButtonSize.Small),
                MaterialIconButton.Filled("Medium", Icons.Add, () => Count++, MaterialIconButtonSize.Medium),
                MaterialIconButton.Filled("Large", Icons.Add, () => Count++, MaterialIconButtonSize.Large),
                MaterialIconButton.Filled("XL", Icons.Add, () => Count++, MaterialIconButtonSize.XLarge))
                .Gap(8).AlignItems(Align.Center)),
        Example("Widths and square shape",
            Wrap(MaterialIconButton.Outlined("Narrow", Icons.Add, () => Count++, width: MaterialIconButtonWidth.Narrow),
                MaterialIconButton.Outlined("Uniform", Icons.Add, () => Count++),
                MaterialIconButton.Outlined("Wide", Icons.Add, () => Count++, width: MaterialIconButtonWidth.Wide),
                MaterialIconButton.Outlined("Square", Icons.Add, () => Count++, shape: MaterialIconButtonShape.Square))
                .Gap(8)),
        Example("Toggle icon",
            Wrap(MaterialIconButton.FilledTonalToggle("Pin item", Icons.Keep, () => Pinned, value => Pinned = value),
                MaterialIconButton.OutlinedToggle("Pin (outlined)", Icons.Keep, () => Pinned, value => Pinned = value)).Gap(8)));
}

sealed partial class FabPage : Component
{
    [State] private partial int Count { get; set; }
    [State] private partial bool Extended { get; set; } = true;

    protected override Node Build() => Sections(
        Example("Small, standard and large FABs",
            Column(
                Wrap(MaterialFab.Small("Add (small)", Icons.Add, () => Count++),
                    MaterialFab.Standard("Add", Icons.Add, () => Count++),
                    MaterialFab.Large("Add (large)", Icons.Add, () => Count++)).Gap(16).AlignItems(Align.Center),
                Text(() => $"Items added: {Count}")).Gap(12)),
        Example("Medium and preset FABs", Wrap(
            MaterialFab.Medium("Add (medium)", Icons.Add, () => Count++),
            MaterialFab.Standard("Secondary", Icons.Add, () => Count++, MaterialFab.ColorPreset.Secondary),
            MaterialFab.Standard("Tertiary", Icons.Add, () => Count++, MaterialFab.ColorPreset.Tertiary)).Gap(12)),
        Example("Extended FAB sizes", Wrap(
            MaterialFab.Extended("Create small", Icons.Add, () => Count++, MaterialFab.ExtendedFabSize.Small),
            MaterialFab.Extended("Create medium", Icons.Add, () => Count++, MaterialFab.ExtendedFabSize.Medium),
            MaterialFab.Extended("Create large", Icons.Add, () => Count++, MaterialFab.ExtendedFabSize.Large)).Gap(12)),
        Example("Extended FAB collapse", Column(
            MaterialButton.FilledTonalToggle("Extended", () => Extended, value => Extended = value),
            MaterialFab.Extended("Create", Icons.Add, () => Count++, MaterialFab.ExtendedFabSize.Medium,
                () => Extended)).Gap(12)));
}

sealed partial class FabMenuPage : Component
{
    [State] private partial bool Expanded { get; set; }
    [State] private partial string LastAction { get; set; } = "Choose an action";

    protected override Node Build() => Sections(
        Example("Expandable FAB menu",
            Column(MaterialFabMenu.Create(() => Expanded, value => Expanded = value, "More actions",
                    Icons.Add, Icons.Close,
                    MaterialFabMenu.Item("Create note", Icons.Add, () => LastAction = "Created a note"),
                    MaterialFabMenu.Item("Copy link", Icons.ContentCopy, () => LastAction = "Copied a link"),
                    MaterialFabMenu.Item("Archive", Icons.Archive, () => LastAction = "Archived item")),
                Text(() => LastAction)).Gap(12).AlignItems(Align.Start)),
        Example("Controlled open state",
            Column(MaterialButton.Outlined("Open menu", () => Expanded = true),
                Text(() => Expanded ? "Menu is open" : "Menu is closed")).Gap(12).AlignItems(Align.Start)));
}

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
            .CornerRadius(MaterialShapes.Medium);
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

sealed partial class SegmentedButtonsPage : Component
{
    [State] private partial int Period { get; set; }
    private readonly Signal<HashSet<int>> _formats = new([0]);

    protected override Node Build() => Sections(
        Example("Single choice",
            MaterialSegmentedButton.SingleChoice(() => Period, value => Period = value,
                new("Day"), new("Week"), new("Month")).AccessibleName("Time period")),
        Example("Multiple choices",
            MaterialSegmentedButton.MultiChoice(() => _formats.Value, SetFormat,
                new("Bold", icon: Icons.FormatBold), new("Italic", icon: Icons.FormatItalic),
                new("Line", enabled: false)).AccessibleName("Text formatting")));

    private void SetFormat(int index, bool selected)
    {
        var next = new HashSet<int>(_formats.Value);
        if (selected)
            next.Add(index);
        else
            next.Remove(index);
        _formats.Value = next;
    }
}

sealed partial class FieldsPage : Component
{
    private static readonly string[] RepeatOptions = ["Never", "Daily", "Weekly", "Monthly"];
    [State] private partial string Name { get; set; } = "";
    [State] private partial string Notes { get; set; } = "";
    [State] private partial string Handle { get; set; } = "";
    [State] private partial string Above { get; set; } = "";
    [State] private partial string Password { get; set; } = "";
    [State] private partial int Repeat { get; set; }

    protected override Node Build() => Sections(
        Example("Filled text field",
            MaterialTextField.Filled(() => Name, value => Name = value).Label("Your name")
                .Supporting("Enter the name you want to display.").MaxWidth(480)),
        Example("Outlined with adornments",
            MaterialTextField.Outlined("").Label("Website").Placeholder("example.com").Prefix("https://").Suffix("↗")
                .Rounded().Tonal().MaxWidth(480)),
        Example("Error message",
            MaterialTextField.Outlined("not-an-email").Label("Email").Error("Enter a valid email address").MaxWidth(480)),
        Example("Multiline, read-only and counter", Column(
            MaterialTextField.Outlined(() => Notes, value => Notes = value, multiline: true)
                .Label("Notes").MaxWidth(480).MinHeight(120),
            MaterialTextField.Filled("Read-only value").Label("Identifier").ReadOnly(true).MaxWidth(480),
            MaterialTextField.Outlined(() => Handle, value => Handle = value).Label("Handle").MaxLength(12).MaxWidth(480))
            .Gap(12).AlignItems(Align.Start)),
        Example("Label above the container", Column(
            MaterialTextField.Outlined(() => Above, value => Above = value)
                .Label("Label above", MaterialTextFieldLabelPosition.Above).MaxWidth(480),
            MaterialTextField.Filled(() => Above, value => Above = value).LabelAbove().MaxWidth(480))
            .Gap(16).AlignItems(Align.Start)),
        Example("Secure field", Column(
            MaterialTextField.OutlinedPassword(() => Password, value => Password = value)
                .Label("Password").MaxWidth(480),
            Text(() => Password.Length == 0 ? "Hold the reveal button to read it" : $"Reveal length {Password.Length}")
                .TextStyle(MaterialTypography.BodySmall)).Gap(12).AlignItems(Align.Start)),
        Example("Exposed dropdown",
            Column(
                MaterialExposedDropdownMenu.Outlined(() => Repeat, value => Repeat = value, RepeatOptions, "Repeat")
                    .MaxWidth(480).TestId("fields-exposed-dropdown"),
                Text(() => "Repeats " + RepeatOptions[Repeat].ToLowerInvariant()).TextStyle(MaterialTypography.BodyMedium))
                .Gap(8).AlignItems(Align.Start)));
}

sealed partial class TimePickerPage : Component
{
    [State] private partial bool Use24Hour { get; set; }
    [State] private partial string Result { get; set; } = "No time confirmed";
    private readonly CultureInfo _culture = CultureInfo.CurrentCulture;
    private readonly MaterialTimePickerState _state12 = new(new TimeOnly(9, 30)) { Mode = MaterialTimePickerDisplayMode.Input };
    private readonly MaterialTimePickerState _state24 = new(new TimeOnly(9, 30), use24HourClock: true) { Mode = MaterialTimePickerDisplayMode.Input };
    private MaterialTimePickerState ActiveState => Use24Hour ? _state24 : _state12;

    private void SetHourFormat(bool use24Hour)
    {
        if (Use24Hour == use24Hour)
            return;

        MaterialTimePickerState current = ActiveState;
        MaterialTimePickerState next = use24Hour ? _state24 : _state12;
        next.SetTime(current.Time);
        next.Mode = current.Mode;
        next.Segment = current.Segment;
        Use24Hour = use24Hour;
    }

    private void OpenDialog()
    {
        WindowHost host = WindowHost.Current ?? throw new InvalidOperationException("The time picker needs an active window.");
        MaterialTimePickerDialog.Show(host, ActiveState,
            value => Result = "Confirmed: " + value.ToString("t", _culture),
            () => Result = "Cancelled", "Select time");
    }

    protected override Node Build() => Sections(
        Example("Clock and keyboard input", Column(
            Row(
                MaterialButton.FilledTonalToggle("12 hour", () => !Use24Hour, value => SetHourFormat(!value)),
                MaterialButton.FilledTonalToggle("24 hour", () => Use24Hour, value => SetHourFormat(value)))
                .Gap(8).AlignItems(Align.Center),
            Show(() => Use24Hour,
                () => MaterialTimePicker.Create(_state24).TestId("time-picker-inline"),
                () => MaterialTimePicker.Create(_state12).TestId("time-picker-inline")),
            Text(() => "Selected: " + ActiveState.Time.ToString("t", _culture)).TextStyle(MaterialTypography.BodyLarge))
            .Gap(12).AlignItems(Align.Start)),
        Example("Confirm or cancel a dialog draft", Column(
            MaterialButton.FilledTonal("Open time picker dialog", OpenDialog, Icons.Schedule),
            Text(() => Result).TestId("time-picker-result"))
            .Gap(12).AlignItems(Align.Start)));
}

sealed partial class DatePickerPage : Component
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.Today);
    private static readonly DateOnly Initial = new(Today.Year, Today.Month, Today.Day == 15 ? 16 : 15);
    private readonly MaterialDatePickerState _single = new(Initial);
    private readonly MaterialDateRangePickerState _range = CreateRange();
    private readonly MaterialDatePickerState _docked = new(Initial);
    private readonly MaterialDatePickerState _modal = new(Initial);
    [State] private partial bool DockedOpen { get; set; }
    [State] private partial bool RightToLeft { get; set; }
    [State] private partial string Result { get; set; } = "Initial date: " + Initial.ToString("D");
    [State] private partial string SingleSelection { get; set; } = "Selected: " + Initial.ToString("D");
    [State] private partial string RangeSelection { get; set; } = $"Range: {Today.AddDays(-3).ToString("d")} – {Today.AddDays(4).ToString("d")}";

    public DatePickerPage()
    {
        _single.SelectionChanged += date => SingleSelection = "Selected: " + (date?.ToString("D", _single.DateFormat) ?? "none");
        _range.SelectionChanged += (start, end) => RangeSelection = $"Range: {start?.ToString("d", _range.DateFormat) ?? "—"} – {end?.ToString("d", _range.DateFormat) ?? "choose end"}";
        _modal.SelectionChanged += date => Result = date == Initial
            ? "Cancelled: draft restored"
            : "Draft: " + (date?.ToString("D", _modal.DateFormat) ?? "none");
        _docked.SelectionChanged += date => Result = date == Initial
            ? "Cancelled: draft restored"
            : "Draft: " + (date?.ToString("D", _docked.DateFormat) ?? "none");
    }

    private static MaterialDateRangePickerState CreateRange()
        => Reactive.Untracked(() =>
        {
            var state = new MaterialDateRangePickerState(Today.AddDays(-3), Today.AddDays(4));
            state.DisplayedMonth = Today;
            return state;
        });

    private void OpenModal()
    {
        WindowHost host = WindowHost.Current ?? throw new InvalidOperationException("The date picker needs an active window.");
        MaterialDatePickerDialog.Show(host, _modal,
            value => Result = value is { } date ? "Confirmed: " + date.ToString("D", _modal.DateFormat) : "Confirmed without a date",
            () => Result = "Cancelled");
    }

    protected override Node Build()
    {
        Node anchor = MaterialButton.FilledTonal("Choose a date", () => DockedOpen = !DockedOpen, Icons.CalendarToday)
            .TestId("date-docked-anchor");
        MaterialDatePickerDocked.Create(anchor, () => DockedOpen, () => DockedOpen = false, _docked,
            value => Result = value is { } date ? "Docked: " + date.ToString("D", _docked.DateFormat) : "Docked: none");
        return Sections(
            Example("Single date and text input", Column(
                MaterialButton.FilledTonalToggle("Right to left", () => RightToLeft, value => RightToLeft = value),
                MaterialDatePicker.Create(_single).Direction(() => RightToLeft ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight),
                Text(() => SingleSelection)
                    .TextStyle(MaterialTypography.BodyLarge).TestId("date-single-selection"))
                .Gap(8).AlignItems(Align.Start)),
            Example("Date range", Column(
                MaterialDateRangePicker.Create(_range).Direction(() => RightToLeft ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight),
                Text(() => RangeSelection)
                    .TextStyle(MaterialTypography.BodyLarge).TestId("date-range-selection"))
                .Gap(8).AlignItems(Align.Start)),
            Example("Docked picker with commit or cancel", Column(anchor,
                Text(() => Result).TestId("date-docked-result")).Gap(8).AlignItems(Align.Start)),
            Example("Modal picker draft", Column(
                MaterialButton.FilledTonal("Open date picker dialog", OpenModal, Icons.CalendarToday)
                    .TestId("open-date-picker-dialog"),
                Text(() => Result).TestId("date-picker-dialog-result"))
                .Gap(8).AlignItems(Align.Start)));
    }
}

sealed partial class LoadingIndicatorPage : Component
{
    [State] private partial double Progress { get; set; } = 0.35;
    [State] private partial bool RightToLeft { get; set; }

    protected override Node Build() => Sections(
        Example("Determinate progress", Column(
            Row(MaterialButton.Text("− 10%", () => Progress = Math.Max(0, Progress - .1)),
                MaterialButton.Text("+ 10%", () => Progress = Math.Min(1, Progress + .1)),
                Text(() => $"{Progress:P0}")).Gap(8).AlignItems(Align.Center),
            Row(MaterialLoadingIndicator.Determinate(() => Progress).TestId("loading-determinate-uncontained"),
                MaterialLoadingIndicator.ContainedDeterminate(() => Progress).TestId("loading-determinate-contained")).Gap(16),
            Row(MaterialButton.FilledTonalToggle("Right to left", () => RightToLeft, value => RightToLeft = value))
                .Direction(() => RightToLeft ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight))
            .Gap(8).AlignItems(Align.Start)),
        Example("Indeterminate morph and rotation", Row(
            MaterialLoadingIndicator.Indeterminate().TestId("loading-indeterminate-uncontained"),
            MaterialLoadingIndicator.ContainedIndeterminate().TestId("loading-indeterminate-contained"))
            .Gap(16).AlignItems(Align.Center)));
}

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

sealed partial class SlidersPage : Component
{
    [State] private partial double Level { get; set; } = 0.35;
    [State] private partial double Step { get; set; } = 0.5;
    [State] private partial double Start { get; set; } = 0.25;
    [State] private partial double End { get; set; } = 0.75;
    [State] private partial double Upright { get; set; } = 0.4;
    [State] private partial double Balance { get; set; }
    [State] private partial double HandleLength { get; set; } = 52;
    [State] private partial double TrackHeight { get; set; } = 40;

    private Node GeometryProbe(string label, Func<double> value, Action<double> setValue, double minimum,
        double maximum) =>
        Row(Text(label).Width(150).TextStyle(MaterialTypography.LabelMedium),
                MaterialSlider.Create(value, setValue, minimum, maximum, name: label).Grow(),
                Text(() => $"{value():0} dp").Width(56).TextStyle(MaterialTypography.LabelMedium))
            .Gap(12).AlignItems(Align.Center);

    private Node Geometry(string label, MaterialSliderMetrics metrics) =>
        Row(Text(label).Width(150).TextStyle(MaterialTypography.LabelMedium),
                MaterialSlider.Create(() => Level, value => Level = value, name: label, metrics: metrics)
                    .TestId($"slider-geometry-{metrics.HandleLength}-{metrics.TrackHeight}").Grow())
            .Gap(12).AlignItems(Align.Center);

    private static Node Sized(double value, MaterialSliderSize size, string label) =>
        Row(Text(label).Width(28).TextStyle(MaterialTypography.LabelMedium),
            MaterialSlider.Create(() => value, static _ => { }, name: $"{label} slider", size: size).Grow())
            .Gap(12).AlignItems(Align.Center);

    protected override Node Build() => Sections(
        Example("Continuous",
            Column(MaterialSlider.Create(() => Level, value => Level = value, name: "Volume"), Text(() => $"{Level:P0}"))
                .MaxWidth(560).Gap(8)),
        Example("Discrete",
            Column(MaterialSlider.Create(() => Step, value => Step = value, steps: 3, name: "Brightness"), Text(() => $"{Step:P0}"))
                .MaxWidth(560).Gap(8)),
        Example("Range",
            Column(MaterialSlider.Range(() => Start, value => Start = value, () => End, value => End = value),
                Text(() => $"{Start:P0} – {End:P0}")).MaxWidth(560).Gap(8)),
        Example("A geometry of the caller's own", Column(
            Text("A size gives a whole set of measurements; a slider can take that set and change one. Drag the two probes: "
                + "the handle's length and the track's thickness move independently, and every other measurement stays the "
                + "Medium set's.").Wrap(),
            GeometryProbe("Handle height", () => HandleLength, value => HandleLength = value, 44, 88),
            GeometryProbe("Track height", () => TrackHeight, value => TrackHeight = value, 16, 56),
            Dynamic(() => Column(
                Geometry("Medium (the size)", MaterialSliderMetrics.For(MaterialSliderSize.Medium)),
                Geometry($"Medium, handle {(int)HandleLength}",
                    MaterialSliderMetrics.For(MaterialSliderSize.Medium).With(handleLength: (float)HandleLength)),
                Geometry($"Medium, track {(int)TrackHeight}",
                    MaterialSliderMetrics.For(MaterialSliderSize.Medium).With(trackHeight: (float)TrackHeight,
                        trackCorner: MathF.Min(12f, (float)TrackHeight / 2))))
                .Gap(10))).MaxWidth(460).Gap(12)),
        Example("Inset icon and value label", Column(
            Text("The icon reports the stage the value is in: muted, low or high, 16 dp in from the track's end."),
            MaterialSlider.Create(() => Level, value => Level = value, name: "Volume", size: MaterialSliderSize.Medium)
                .InsetIconForValue(value => value <= 0.001 ? Icons.VolumeOff : value < 0.5 ? Icons.VolumeDown : Icons.VolumeUp),
            MaterialSlider.Create(() => Level, value => Level = value, name: "Volume with label", size: MaterialSliderSize.Large)
                .InsetIconForValue(value => value <= 0.001 ? Icons.VolumeOff : value < 0.5 ? Icons.VolumeDown : Icons.VolumeUp)
                .ValueLabel(() => $"{Level:P0}")).MaxWidth(560).Gap(16)),
        Example("Sizes", Column(
            Sized(0.6, MaterialSliderSize.XSmall, "XS"),
            Sized(0.6, MaterialSliderSize.Small, "S"),
            Sized(0.6, MaterialSliderSize.Medium, "M"),
            Sized(0.6, MaterialSliderSize.Large, "L"),
            Sized(0.6, MaterialSliderSize.XLarge, "XL")).MaxWidth(560).Gap(4)),
        Example("Disabled", Column(
            Text("A disabled slider keeps its shape and takes no input. Its active track and handle take the 38 percent "
                + "disabled role, its inactive track and stop marks 12 percent, and its inset icon the disabled content ink "
                + "rather than a track's fainter one.").Wrap(),
            MaterialSlider.Create(() => Level, static _ => { }, name: "Disabled volume", size: MaterialSliderSize.Medium)
                .InsetIconForValue(value => value <= 0.001 ? Icons.VolumeOff : value < 0.5 ? Icons.VolumeDown : Icons.VolumeUp)
                .Enabled(false).TestId("slider-disabled-icon"),
            MaterialSlider.Create(() => Step, static _ => { }, steps: 3, name: "Disabled brightness").Enabled(false),
            MaterialSlider.Range(() => Start, static _ => { }, () => End, static _ => { },
                    startName: "Disabled range start", endName: "Disabled range end").Enabled(false),
            MaterialSlider.Centered(() => Balance, static _ => { }, name: "Disabled balance").Enabled(false),
            Text("The values above are fixed: a disabled slider ignores the pointer and the keyboard."))
            .MaxWidth(560).Gap(12).AlignItems(Align.Stretch)),
        Example("Centered", Column(
            MaterialSlider.Centered(() => Balance, value => Balance = value, name: "Balance"),
            Text(() => Balance.ToString("0.00", CultureInfo.CurrentCulture))).MaxWidth(560).Gap(8)),
        Example("Vertical",
            Row(
                Column(MaterialSlider.CreateVertical(() => Upright, value => Upright = value, name: "Height").Height(160),
                    Text(() => $"{Upright:P0}")).Gap(8),
                Column(MaterialSlider.CreateVertical(() => Upright, value => Upright = value, 0, 1, 0, "Inverted height",
                    topToBottom: false).Height(160), Text(() => $"{Upright:P0}")).Gap(8)).Gap(32)));
}

sealed partial class SearchPage : Component
{
    private static readonly string[] Topics = ["Buttons", "Cards", "Chips", "Progress", "Sliders", "Switches"];
    [State] private partial string Query { get; set; } = "";
    [State] private partial string Selected { get; set; } = "";

    private MaterialFullScreenSearchSession? _fullScreenSession;
    private MaterialFullScreenSearchSession? _containedSession;
    private readonly MaterialSearchBarState _searchState = new();

    /// <summary>
    /// The rows every bar on this page shows, filtered by the query, with a row closing whichever search opened it.
    /// </summary>
    private Node Results(Action? picked = null) => Dynamic(() =>
    {
        string[] matches = Topics.Where(name => name.Contains(Query, StringComparison.OrdinalIgnoreCase)).ToArray();
        // The reference never leaves an empty table: a search with no matches says so.
        if (matches.Length == 0)
        {
            return Text($"No matches for \"{Query}\".").Wrap().Padding(16)
                .Foreground(MaterialColors.OnSurfaceVariant);
        }

        return Column(matches.Select(name => MaterialListItem.Create(
                Text(name).TextStyle(MaterialTypography.BodyLarge),
                leading: Stack().Width(40).Height(40).CornerRadius(8).Background(MaterialColors.SecondaryContainer),
                supporting: Text("Topic"),
                trailing: Text("Open").TextStyle(MaterialTypography.LabelMedium)
                    .Foreground(MaterialColors.OnSurfaceVariant))
            .Clickable(() =>
            {
                Selected = name;
                picked?.Invoke();
            })).ToArray());
    });

    private static Node Note(string text) => Text(text).Wrap().Foreground(MaterialColors.OnSurfaceVariant);

    protected override Node Build() => Sections(
        Example("SearchBar",
            Column(
                Note("The bar in the page: click it and the field itself grows into a search view that fills the window, "
                    + "squaring off from its 28 dp corner, and shrinks back into the page when you press Escape or Back. It "
                    + "is one field the whole time, so what you type while it opens stays typed. Open, it is laid out as the "
                    + "full-screen search is — Back in a 48 dp slot, the field 16 dp in — because it is the same search view; "
                    + "what differs is that this one lives in the page and grows out of its own field."),
                MaterialSearchBar.SearchBar(() => Query, value => Query = value, "Search", value => Selected = value,
                        () => Results())
                    .Width(320).AlignSelf(Align.Start),
                Text(() => Selected.Length == 0 ? "Click the field to search." : $"Selected: {Selected}"))
                .Gap(12).AlignItems(Align.Stretch)),

        Example("DockedSearchBar",
            Column(
                Note("The bar that stays put: field, divider and a bounded table inside one container. The table runs from "
                    + "240 dp to two thirds of the window, and the bar from 360 to 720 dp wide."),
                MaterialSearchBar.DockedSearchBar(() => Query, value => Query = value, "Search", value => Selected = value,
                        () => Results())
                    .AlignSelf(Align.Start),
                Text(() => Selected.Length == 0 ? "Type to filter topics." : $"Selected: {Selected}"))
                .Gap(12).AlignItems(Align.Stretch)),

        Example("DockedSearchBarWithGap",
            Column(
                Note("The field with its own surface and a separate table hanging 2 dp below it, cornered 12 dp rather than "
                    + "28, and never taller than half the window."),
                MaterialSearchBar.DockedSearchBarWithGap(() => Query, value => Query = value, "Search",
                        value => Selected = value, () => Results())
                    .Width(320).AlignSelf(Align.Start),
                Text(() => Selected.Length == 0 ? "Type to filter topics." : $"Selected: {Selected}"))
                .Gap(12).AlignItems(Align.Stretch)),

        Example("TopSearchBar",
            Column(
                Note("A search field in an app bar row, with the bar's own navigation and actions beside it. It is a bar rather "
                    + "than a dropdown: pressing the field opens the search view over the window."),
                MaterialSearchBar.TopSearchBar(() => Query, value => Query = value, "Search",
                    () => Results(),
                    navigation: MaterialIconButton.Standard("Back", Icons.ArrowBack, static () => { }),
                    actions: Row(
                        MaterialIconButton.Standard("Voice", Icons.Mic, static () => { }),
                        MaterialIconButton.Standard("More", Icons.MoreVert, static () => { })).Gap(4))
                    .AlignSelf(Align.Stretch),
                Text(() => Selected.Length == 0 ? "Type to filter topics." : $"Selected: {Selected}"))
                .Gap(12).AlignItems(Align.Stretch)),

        Example("Expansion as a fraction",
            Column(
                Note("A bar's expansion belongs to its caller: Expand, Collapse and Toggle move it, and SnapTo takes a "
                    + "fraction — a bar rests on whichever value the fraction is nearest, as the reference's does."),
                Row(
                    MaterialButton.FilledTonal("Expand", () => _searchState.Expand()).TestId("search-expand"),
                    MaterialButton.Outlined("Collapse", () => _searchState.Collapse()).TestId("search-collapse"),
                    MaterialButton.Text("Toggle", () => _searchState.Toggle()).TestId("search-toggle"),
                    MaterialButton.Text("Half way", () => _searchState.SnapTo(0.5f)).TestId("search-half"))
                    .Gap(8),
                MaterialSearchBar.DockedSearchBar(() => Query, value => Query = value, "Search", value => Selected = value,
                        () => Results(), _searchState)
                    .Width(420).AlignSelf(Align.Start),
                Text(() => $"{_searchState.CurrentValue}{(_searchState.IsAnimating ? ", moving" : "")}"))
                .Gap(12).AlignItems(Align.Stretch)),

        Example("Contained search",
            Column(
                Note("The same search view, opened as an overlay rather than grown from a field: it keeps the window's margins, "
                    + "sits in a rounded container over the dimmed page, and closes back to where you were."),
                MaterialButton.Outlined("Open contained search", () =>
                {
                    if (_containedSession is { IsOpen: true })
                        return;
                    _containedSession = MaterialFullScreenSearch.Show(WindowHost.Current!, () => Query, value => Query = value,
                        () => Results(() => _containedSession?.Close()),
                        MaterialFullScreenSearch.Expansion.Contained);
                }).TestId("open-contained-search")).Gap(12).AlignItems(Align.Start)),

        Example("Full-screen search",
            Column(
                Note("The same overlay with no margins at all, covering the window until Escape or a result closes it. Nothing "
                    + "grows here: it appears, and it goes away."),
                MaterialButton.Filled("Open full-screen search", () =>
                {
                    if (_fullScreenSession is { IsOpen: true })
                        return;
                    _fullScreenSession = MaterialFullScreenSearch.Show(WindowHost.Current!, () => Query, value => Query = value,
                        () => Results(() => _fullScreenSession?.Close()));
                }).TestId("open-full-search")).Gap(12).AlignItems(Align.Start)));
}

sealed partial class RailPage : Component
{
    [State] private partial int Selection { get; set; }
    [State] private partial bool RailExpanded { get; set; }
    private MaterialModalNavigationRailSession? _modalRail;
    private readonly MaterialWideNavigationRailState _wideRail = new();

    private static readonly MaterialNavigationRailEntry[] Entries =
    [
        MaterialNavigationRailEntry.Destination("Inbox", Icons.Inbox),
        MaterialNavigationRailEntry.Destination("Archive", Icons.Archive),
        MaterialNavigationRailEntry.Destination("Drafts", Icons.Edit),
    ];

    protected override Node Build() => Sections(
        Example("Collapsed rail",
            Row(MaterialNavigationRail.Create(() => Selection, value => Selection = value, Entries).Height(300).Padding(0),
                Text(() => Entries[Selection].Label).Wrap().Grow())
                .Gap(12).AlignItems(Align.Center)),
        Example("Animated rail", Column(
            MaterialButton.FilledTonalToggle("Expanded", () => RailExpanded, value => RailExpanded = value),
            Row(MaterialNavigationRail.CreateAnimated(() => RailExpanded, () => Selection, value => Selection = value,
                    Entries).Height(300).Padding(0),
                Text(() => Entries[Selection].Label).Wrap().Grow()).Gap(12).AlignItems(Align.Center))),
        Example("Wide rail with a state", Column(
            Row(
                MaterialButton.FilledTonal("Expand", () => _wideRail.Expand()).TestId("wide-rail-expand"),
                MaterialButton.Outlined("Collapse", () => _wideRail.Collapse()).TestId("wide-rail-collapse"),
                MaterialButton.Text("Toggle", () => _wideRail.Toggle()).TestId("wide-rail-toggle")).Gap(8),
            Text("The reference's wide rail follows a state object: 96 dp on the surface role when collapsed, 220 to 360 dp "
                + "on the surface container with a 16 dp corner once expanded.").Wrap(),
            Row(MaterialNavigationRail.Wide(_wideRail, () => Selection, value => Selection = value, Entries)
                    .Height(300).Padding(0).TestId("wide-rail"),
                Text(() => Entries[Selection].Label).Wrap().Grow()).Gap(12).AlignItems(Align.Center))),
        Example("Expanded rail",
            Row(MaterialNavigationRail.Create(() => Selection, value => Selection = value, Entries,
                    MaterialNavigationRailMode.Expanded).Height(280).Padding(0),
                Text(() => Entries[Selection].Label).Wrap().Grow())
                .Gap(12).AlignItems(Align.Center)),
        Example("Modal expanded rail", MaterialButton.FilledTonal("Open modal rail", () =>
        {
            if (_modalRail is not { IsOpen: true })
                _modalRail = MaterialNavigationRail.ShowModal(WindowHost.Current!, () => Selection,
                    value => Selection = value, Entries);
        }, Icons.Menu)));
}

sealed partial class NavigationBarPage : Component
{
    [State] private partial int Selection { get; set; }
    [State] private partial bool Short { get; set; }
    [State] private partial bool Start { get; set; }
    [State] private partial bool Centered { get; set; }
    [State] private partial bool Narrow { get; set; }
    [State] private partial bool Rtl { get; set; }

    private static readonly MaterialNavigationEntry[] Entries =
    [
        MaterialNavigationEntry.Destination("Home", Icons.Home),
        MaterialNavigationEntry.Destination("Search", Icons.Search),
        MaterialNavigationEntry.Destination("Saved", Icons.Bookmark),
        MaterialNavigationEntry.Destination("Profile", Icons.Person),
        MaterialNavigationEntry.Destination("Disabled", Icons.Block, isEnabled: false),
    ];

    private Node Bar(float width)
    {
        MaterialNavigationEntry[] centeredEntries = Entries[..3];
        Node ShortAt(MaterialNavigationIconPosition position, MaterialShortNavigationArrangement arrangement,
            MaterialNavigationEntry[] entries) => MaterialNavigationBar.CreateShort(
                () => Selection, value => Selection = value, entries, position, arrangement)
            .Direction(() => Rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight)
            .Width(width);
        Node ShortArrangement(MaterialNavigationIconPosition position) => Show(() => Centered,
            () => ShortAt(position, MaterialShortNavigationArrangement.Centered, centeredEntries),
            () => ShortAt(position, MaterialShortNavigationArrangement.EqualWeight, Entries));
        Node ShortBar() => Show(() => Start,
            () => ShortArrangement(MaterialNavigationIconPosition.Start),
            () => ShortArrangement(MaterialNavigationIconPosition.Top));

        return Show(() => Short,
            ShortBar,
            () => MaterialNavigationBar.Create(() => Selection, value => Selection = value, Entries)
                .Direction(() => Rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight)
                .Width(width));
    }

    protected override Node Build() => Sections(
        Example("Standard and short navigation bars", Column(
            Column(
                Row(
                    MaterialButton.FilledTonalToggle("Short", () => Short, value => Short = value),
                    MaterialButton.FilledTonalToggle("Icon at start", () => Start, value => Start = value).Enabled(() => Short),
                    MaterialButton.FilledTonalToggle("Centered", () => Centered, value => Centered = value).Enabled(() => Short))
                    .Gap(4).AlignItems(Align.Center),
                Row(
                    MaterialButton.FilledTonalToggle("Narrow width", () => Narrow, value => Narrow = value),
                    MaterialButton.FilledTonalToggle("Right to left", () => Rtl, value => Rtl = value))
                    .Gap(4).AlignItems(Align.Center))
                .Gap(4).AlignItems(Align.Start),
            Show(() => Narrow, () => Bar(320), () => Bar(420)),
            Column(
                Text(() => "Selected destination: " + Entries[Selection].Label).TestId("navigation-bar-selection"),
                MaterialButton.Text("Set selection to Saved", () => Selection = 2))
                .Gap(6).AlignItems(Align.Start))
            .Gap(12).AlignItems(Align.Start)),
        Example("Labels shown for the selection only", Column(
            MaterialNavigationBar.Create(() => Selection, value => Selection = value, Entries, alwaysShowLabel: false)
                .Width(420),
            Text(() => "Selected destination: " + Entries[Selection].Label))
            .Gap(12).AlignItems(Align.Start)));
}

sealed partial class NavigationDrawerPage : Component
{
    [State] private partial int Selection { get; set; }
    [State] private partial bool Open { get; set; }
    [State] private partial bool DismissibleOpen { get; set; }

    private static readonly MaterialNavigationEntry[] Entries =
    [
        MaterialNavigationEntry.Destination("Inbox", Icons.Inbox),
        MaterialNavigationEntry.Destination("Archive", Icons.Archive),
        MaterialNavigationEntry.Destination("Drafts", Icons.Edit),
        MaterialNavigationEntry.Destination("Disabled", Icons.Block, isEnabled: false),
    ];

    private Node CurrentContent() => Column(
        Text(() => Entries[Selection].Label).TextStyle(MaterialTypography.TitleLarge).Heading(3),
        Text("This page changes when you select a destination.").Wrap(),
        MaterialButton.Outlined("Close drawer", () => Open = false).AlignSelf(Align.Start))
        .Gap(12).Padding(16).AlignItems(Align.Start);

    protected override Node Build() => Sections(
        Example("Permanent drawer", MaterialNavigationDrawer.CreatePermanent(
            () => Selection, value => Selection = value, Entries, CurrentContent(),
            header: Text("Mail").TextStyle(MaterialTypography.TitleMedium))),
        Example("Dismissible drawer", Column(
            MaterialButton.FilledTonalToggle("Drawer open", () => DismissibleOpen, value => DismissibleOpen = value),
            MaterialNavigationDrawer.CreateDismissible(() => DismissibleOpen, value => DismissibleOpen = value,
                () => Selection, value => Selection = value, Entries,
                Column(Text(() => "Current page: " + Entries[Selection].Label),
                    MaterialButton.Text("Page action", () => Selection = (Selection + 1) % 3)
                        .TestId("dismissible-page-action"))
                    .Gap(12).Padding(16),
                header: Text("Mail").TextStyle(MaterialTypography.TitleMedium))
                .TestId("dismissible-navigation-drawer"))
            .Gap(12).AlignItems(Align.Start)),
        Example("Modal drawer", Column(
            MaterialButton.FilledTonal("Open navigation", () => Open = true, Icons.Menu)
                .TestId("open-navigation-drawer"),
            MaterialNavigationDrawer.CreateModal(() => Open, value => Open = value,
                () => Selection, value => Selection = value, Entries,
                Column(Text(() => "Current page: " + Entries[Selection].Label),
                    MaterialButton.Text("Close drawer", () => Open = false)).Gap(12).Padding(16),
                header: Text("Mail").TextStyle(MaterialTypography.TitleMedium))
                .TestId("modal-navigation-drawer"))
            .Gap(12).AlignItems(Align.Start)));
}

sealed partial class AppBarsPage : Component
{
    [State] private partial int Saves { get; set; }

    protected override Node Build()
    {
        var behavior = new MaterialAppBarScrollBehavior();
        return Sections(
            Example("Small app bar",
                Column(MaterialAppBar.Small(Text("Inbox").TextStyle(MaterialTypography.TitleLarge),
                    actions: MaterialButton.Text("Save", () => Saves++)), Text(() => $"Saved: {Saves}"))),
            Example("Centred small app bar",
                Column(
                    Text("The title is centred in the bar; the navigation icon and the actions flank it, and a wider slot "
                        + "narrows the title instead of moving it.").Wrap(),
                    MaterialAppBar.SmallCentered(Text("Inbox").TextStyle(MaterialTypography.TitleLarge),
                        navigation: MaterialIconButton.Standard("Back", Icons.ArrowBack, () => { }),
                        actions: Row(
                            MaterialIconButton.Standard("More", Icons.MoreVert, () => { }),
                            MaterialIconButton.Standard("Save", Icons.ArrowBack, () => Saves++)).Gap(4)),
                    Text(() => $"Saved: {Saves}")).Gap(12).AlignItems(Align.Stretch)),
            Example("Medium flexible app bar with two title slots",
                Column(MaterialAppBar.MediumFlexibleWithTitles(
                        Text("Library collection").TextStyle(MaterialTypography.HeadlineSmall),
                        Text("Library").TextStyle(MaterialTypography.TitleLarge),
                        navigation: MaterialIconButton.Standard("Back", Icons.ArrowBack, () => { }),
                        actions: MaterialIconButton.Standard("More", Icons.MoreVert, () => { }),
                        subtitle: Text("Scroll the list to collapse the bar."), scrollBehavior: behavior),
                    behavior.Bind(ScrollView(Column(Enumerable.Range(1, 12)
                        .Select(i => Text($"Collection {i}").Padding(16, 8)).ToArray())).Height(140)))
                    .AlignItems(Align.Stretch)),
            Example("Adaptive action row",
                Column(
                    Text("The actions sit in the bar while they fit; the ones that do not are gathered behind the overflow "
                        + "indicator, which offers them in a menu. Give the row less width and it overflows sooner.").Wrap(),
                    MaterialAppBar.Small(Text("Inbox").TextStyle(MaterialTypography.TitleLarge),
                        navigation: MaterialIconButton.Standard("Back", Icons.ArrowBack, () => { }),
                        actions: MaterialAppBarRow.Row(
                        [
                            MaterialAppBarItem.Action("Archive", Icons.Archive, () => { }),
                            MaterialAppBarItem.Action("Delete", Icons.Delete, () => { }),
                            MaterialAppBarItem.Action("Share", Icons.ContentCopy, () => { }),
                            MaterialAppBarItem.Action("Edit", Icons.Edit, () => { }),
                        ])),
                    MaterialAppBarRow.Row(
                    [
                        MaterialAppBarItem.Action("Archive", Icons.Archive, () => { }),
                        MaterialAppBarItem.Action("Delete", Icons.Delete, () => { }),
                        MaterialAppBarItem.Action("Share", Icons.ContentCopy, () => { }),
                        MaterialAppBarItem.Action("Edit", Icons.Edit, () => { }),
                    ]).Width(160).AlignSelf(Align.Start)).Gap(12).AlignItems(Align.Stretch)),
            Example("Large flexible app bar",
                MaterialAppBar.LargeFlexible(Text("Explore").TextStyle(MaterialTypography.HeadlineLarge),
                    subtitle: Text("Browse your collections"))),
            Example("Search app bar",
                MaterialAppBar.Search(TextField("").Placeholder("Search messages").AccessibleName("Search messages"))));
    }
}

sealed partial class TabsPage : Component
{
    [State] private partial int Primary { get; set; }
    [State] private partial int Secondary { get; set; }

    protected override Node Build() => Sections(
        Example("Fixed primary tabs",
            MaterialTabRow.Create(() => Primary, value => Primary = value,
                [new("Overview"), new("Activity"), new("Details")])),
        Example("Scrollable secondary tabs",
            Column(MaterialTabRow.Create(() => Secondary, value => Secondary = value,
                    [new("Recent"), new("Collections"), new("Favorites"), new("Archived"), new("Unavailable", IsEnabled: false)],
                    MaterialTabKind.Secondary, MaterialTabLayout.Scrollable).Width(320))
                .AlignItems(Align.Start)),
        Example("Icon and label tabs",
            MaterialTabRow.Create(() => Primary, value => Primary = value,
                [new("Photos", Icon(Icons.Image)), new("Audio", Icon(Icons.MusicNote)),
                 new("Files", Icon(Icons.Description)), new("Off", Icon(Icons.Block), IsEnabled: false)])));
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
        Example("Track thickness",
            Column(
                Text("A flat indicator's stroke, its stop mark and the space before it follow the thickness it is given; a circular indicator's stroke does too.").Wrap(),
                MaterialProgress.Linear(() => Progress).SetThickness(8).AccessibleName("Thick linear progress"),
                Wrap(MaterialProgress.Circular(() => Progress).SetThickness(6).AccessibleName("Thick circular progress")).Gap(16))
                .Gap(12).AlignItems(Align.Start)),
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
