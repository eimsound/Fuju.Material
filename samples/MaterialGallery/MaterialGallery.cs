using Fuju;
using Fuju.Accessibility;
using Fuju.Input;
using Fuju.Material;
using Fuju.Platform;
using Fuju.Theming;
using static Fuju.UI;
using static MaterialGallery.Examples;
using Icons = Fuju.MaterialIcons.Outlined;

namespace MaterialGallery;

[Main]
sealed class MaterialGalleryApp : App
{
    protected override Window MainWindow()
    {
        MaterialDesign.Install();
        AppTheme.Light = Gallery.MaterialLight;
        AppTheme.Dark = Gallery.MaterialDark;
        AppTheme.HighContrast = MaterialTheme.HighContrast;
        AppTheme.Mode = ThemeMode.System;
        return new Window("Material Gallery", new Size(1160, 780), () => new Gallery())
        {
            TitleBar = TitleBarStyle.Custom,
            MinSize = new Size(392, 480),
        };
    }
}

sealed partial class Gallery : Component
{
    private static readonly CatalogPage Home = new("home", "Material Gallery", "Overview",
        "Explore Material 3 Expressive controls for Fuju. Each page includes interactive examples and C# usage.", () => Icons.Home);
    private static readonly CatalogPage Settings = new("settings", "Settings", "Settings",
        "Configure the gallery's appearance and examples.", () => Icons.Settings);

    private static readonly CatalogPage[] Components =
    [
        new("foundations", "Foundations", "Overview", "Colour roles, the type scale and the icon set the rest of the gallery draws with.", () => Icons.Palette, () => new FoundationsPage(), "colour color roles type typography icons symbols tokens"),
        new("badges", "Badges", "Feedback", "Small status dots and reactive counts, shown alone or attached to an icon.", () => Icons.Notifications, () => new BadgesPage(), "badge dot notification count status anchor attached"),
        new("buttons", "Buttons", "Actions", "Five button treatments and buttons that toggle a selected state.", () => Icons.SmartButton, () => new ButtonsPage()),
        new("button-groups", "Button groups", "Actions", "Related actions with either press-driven width or connected corners.", () => Icons.GroupWork, () => new ButtonGroupsPage()),
        new("split-buttons", "Split buttons", "Actions", "A primary action paired with an independently operable trailing action.", () => Icons.ExpandMore, () => new SplitButtonsPage()),
        new("icon-buttons", "Icon buttons", "Actions", "Compact actions and toggles represented by an icon.", () => Icons.TouchApp, () => new IconButtonsPage()),
        new("fab", "Floating action buttons", "Actions", "Icon and extended buttons for a screen's primary action.", () => Icons.Add, () => new FabPage(), "fab extended toggle edit animate show hide"),
        new("fab-menu", "FAB menu", "Actions", "A floating action button that expands into selectable actions.", () => Icons.ExpandMore, () => new FabMenuPage(), "fab menu floating action button"),
        new("menus", "Menus", "Actions", "Classic and Expressive menus with actions, toggles and single-choice groups.", () => Icons.MoreVert, () => new MenusPage(), "menu dropdown popup action separator disabled"),
        new("dialogs", "Dialogs", "Surfaces", "Confirm an action, show a notice or build a custom dialog with keyboard focus and dismissal.", () => Icons.Chat, () => DialogsPage.Create(), "dialog modal confirmation full screen escape focus alert custom surface offline"),
        new("carousel", "Carousel", "Surfaces", "Multi-browse, centered hero and uncontained carousels laid out by keylines, with settling and keyboard navigation.", () => Icons.ViewColumn, () => new CarouselPage(), "carousel horizontal snap cards"),
        new("bottom-sheet", "Bottom sheet", "Surfaces", "A standard sheet with a top bar and snackbar, and a modal sheet with scrollable content.", () => Icons.ExpandMore, () => new BottomSheetPage(), "bottom sheet scaffold snackbar modal scrim escape"),
        new("side-sheet", "Side sheet", "Surfaces", "Standard and modal side sheets alongside or over primary content.", () => Icons.WebAsset, () => new SideSheetsPage(), "side sheet standard modal"),
        new("floating-toolbar", "Floating toolbar", "Actions", "Floating action toolbars in horizontal and vertical layouts, with optional FABs and scroll collapse.", () => Icons.ContentCopy, () => new FloatingToolbarPage(), "floating toolbar with fab vibrant emphasis scroll collapse expand docked flexible bottom app bar"),
        new("segmented", "Segmented buttons", "Selection", "Connected buttons for exclusive or independent choices.", () => Icons.ViewColumn, () => new SegmentedButtonsPage()),
        new("time-picker", "Time picker", "Selection", "Choose a time with a clock dial or validated text input, then confirm or cancel a dialog draft.", () => Icons.Schedule, () => new TimePickerPage(), "time clock input 12 hour 24 hour am pm dialog wheel scroll vibrant alarm confirm cancel"),
        new("date-picker", "Date picker", "Selection", "Choose and confirm a single date or date range with calendar, text input, docked and modal pickers.", () => Icons.CalendarToday, () => new DatePickerPage(), "date calendar range input docked dialog modal confirm cancel"),
        new("checkbox", "Checkboxes", "Selection", "Independent choices with checked, unchecked and mixed states.", () => Icons.CheckBox, () => new CheckboxPage(), "selection controls"),
        new("radio", "Radio buttons", "Selection", "Select one option from a group.", () => Icons.RadioButtonChecked, () => new RadioPage(), "selection controls"),
        new("switch", "Switches", "Selection", "Turn a setting on or off.", () => Icons.ToggleOn, () => new SwitchPage(), "selection controls toggle switch"),
        new("chips", "Chips", "Selection", "Compact suggestions, filters, and removable inputs.", () => Icons.FilterList, () => new ChipsPage()),
        new("slider", "Sliders", "Selection", "Choose a continuous value, discrete value or range.", () => Icons.Tune, () => new SlidersPage()),
        new("fields", "Text fields", "Text and search", "Filled and outlined editors with floating labels, supporting text and editable or read-only exposed dropdowns.", () => Icons.TextFields, () => new FieldsPage(), "autocomplete filter options select menu expressive dropdown"),
        new("search", "Search bar", "Text and search", "Find a component in a full-screen search, a docked list or a scrolling app bar.", () => Icons.Search, () => new SearchPage(), "suggestions contained dropdown input field search results"),
        new("rail", "Navigation rail", "Navigation", "Collapsed, animated, expanded and baseline rails, plus both modal rails.", () => Icons.Menu, () => new RailPage(), "modal expanded rail escape focus"),
        new("navigation-bar", "Navigation bar", "Navigation", "Standard and short bars with keyboard selection, external state, and responsive arrangements.", () => Icons.Tab, () => new NavigationBarPage(), "bottom navigation equal weight centered top start rtl selection indicator"),
        new("navigation-drawer", "Navigation drawer", "Navigation", "Permanent, dismissible and modal drawers with selection and dismissal.", () => Icons.Menu, () => new NavigationDrawerPage(), "modal permanent dismissible scrim escape focus overlay"),
        new("scaffold", "Scaffold", "Navigation", "An app bar, content, a bottom bar, a floating action button and a snackbar placed over them.", () => Icons.Dashboard, () => new ScaffoldPage(), "scaffold app bar bottom bar fab snackbar layout"),
        new("app-bars", "App bars", "Navigation", "Top bars with navigation, actions, search and scroll-linked collapse.", () => Icons.WebAsset, () => new AppBarsPage()),
        new("tabs", "Tabs", "Navigation", "Fixed and scrollable tabs with a moving selection indicator.", () => Icons.Tab, () => new TabsPage()),
        new("drag-handle", "Drag handle", "Navigation", "Resize two panes with a vertical handle and see the width as you drag.", () => Icons.ViewColumn, () => new DragHandlePage(), "vertical drag handle pane splitter resize label keyboard"),
        new("dividers", "Dividers", "Navigation", "Horizontal and vertical rules with optional logical insets.", () => Icons.LinearScale, () => new DividersPage(), "divider horizontal vertical inset indented separator"),
        new("lists", "Lists", "Selection", "A lazy list of 100,000 rows, selectable items, groups and swipe actions.", () => Icons.ViewList, () => new ListsPage(), "lazylist lazy list lazycolumn virtual list virtualized list list item single line multi line leading trailing supporting continuous segmented selectable disabled scroll swipe to dismiss"),
        new("data-views", "Data views", "Selection", "The core's lists, trees, tables, grids and selection indicator in Material's colours, shapes and state layers.", () => Icons.Dashboard, () => new DataViewsPage(), "listview list view treeview tree table tableview grid gridview data hierarchy selection indicator sort reorder check box"),
        new("surfaces", "Surfaces", "Surfaces", "The surface node: fill and content roles, shape, tonal elevation, border, and the clickable and selectable forms.", () => Icons.WebAsset, () => new SurfacePage(), "surface fill tonal elevation border shape clickable selectable"),
        new("shapes", "Shapes", "Surfaces", "The thirty-five rounded polygons, morphing between two of them, and a surface drawn as one.", () => Icons.Category, () => new ShapesPage(), "shape polygon morph cookie burst heart pill clover"),
        new("cards", "Cards", "Surfaces", "Elevated, filled, outlined and interactive surfaces.", () => Icons.ViewAgenda, () => new CardsPage()),
        new("progress", "Progress indicators", "Feedback", "Linear and circular progress in straight and wavy styles.", () => Icons.LinearScale, () => new ProgressPage()),
        new("scrollbars", "Scrollbars", "Feedback", "Follow a virtual list or a horizontal row with a visual scroll indicator.", () => Icons.ViewList, () => new ScrollbarsPage(), "scroll bar scroll position thumb track scrollbar fading noninteractive"),
        new("pull-to-refresh", "Pull to refresh", "Feedback", "Pull down to refresh a scrollable list with a circular arrow or an Expressive loading indicator.", () => Icons.Refresh, () => new PullToRefreshPage(), "pull-to-refresh drag refresh inbox"),
        new("loading-indicator", "Loading indicators", "Feedback", "Contained and uncontained shape-morphing indicators with determinate progress or continuous motion.", () => Icons.Refresh, () => new LoadingIndicatorPage(), "loading progress indeterminate determinate shape morph rotate"),
        new("tooltips", "Tooltips", "Feedback", "Plain labels for icon actions and rich tooltips with context and one action.", () => Icons.Info, () => new TooltipsPage(), "tooltip plain rich hover escape dismiss caret placement long press"),
        new("snackbar", "Snackbar", "Feedback", "Temporary messages with an optional action and dismiss button.", () => Icons.Notifications, () => new SnackbarPage()),
    ];

    [State] private partial string Current { get; set; } = "home";
    [State] private partial string Query { get; set; } = "";
    [State] private partial bool Dark { get; set; }
    [State] private partial bool FollowsSystem { get; set; } = true;
    [State] private partial bool DynamicColor { get; set; } = true;
    [State] private partial bool Expanded { get; set; } = true;
    [State] private partial bool ShowsCode { get; set; } = true;
    [State] private partial bool CanGoBack { get; set; }

    internal static readonly ContextKey<Func<bool>> ShowCode = new(() => true);
    internal static readonly ContextKey<Action<string>?> OpenPage = new(null);
    internal static IReadOnlyList<CatalogPage> ComponentPages => Components;

    private readonly Stack<string> _history = new();
    private TextEditorNode _search = null!;
    private Node[] _compactMatches = [];

    /// <summary>
    /// Material 3's baseline primary, carried as the installed themes' accent: a desktop whose system publishes no accent
    /// colour — the Linux platforms, and any system the user has not chosen one on — then seeds dynamic colour with
    /// Material's own colour instead of the accent the core's Fluent themes fall back to (Windows' blue).
    /// </summary>
    internal static readonly Color Seed = Color.Hex(0x6750A4);

    internal static readonly Theme MaterialLight = MaterialTheme.Light.WithAccent(Seed);
    internal static readonly Theme MaterialDark = MaterialTheme.Dark.WithAccent(Seed);

    /// <summary>The seed the dynamic themes were last generated from, so that they are made once per accent.</summary>
    private static Color? s_dynamicSeed;

    /// <summary>
    /// Puts the settings into <see cref="AppTheme"/>: whether the window follows the system's light or dark appearance,
    /// and whether its Material themes are generated from the system's accent colour instead of the baseline palette.
    /// Reading the window's theme here follows the system: it carries the variant and the accent the platform reports.
    /// </summary>
    private void ApplyTheme()
    {
        Theme window = AppWindow.Current.Theme;
        if (DynamicColor)
        {
            Color seed = window.Accent;
            if (s_dynamicSeed != seed)
            {
                AppTheme.Light = MaterialTheme.Dynamic(seed, ThemeVariant.Light);
                AppTheme.Dark = MaterialTheme.Dynamic(seed, ThemeVariant.Dark);
                s_dynamicSeed = seed;
            }
        }
        else if (s_dynamicSeed is not null)
        {
            AppTheme.Light = MaterialLight;
            AppTheme.Dark = MaterialDark;
            s_dynamicSeed = null;
        }

        AppTheme.Mode = FollowsSystem ? ThemeMode.System : Dark ? ThemeMode.Dark : ThemeMode.Light;
    }

    private Scope? _themeScope;

    /// <summary>
    /// Applies the theme from an effect of its own, started on the first build and living as long as the gallery does:
    /// reading it from Build would read the settings once and never again, since Build runs once, and a subtree that
    /// rebuilds on the switch that toggled it leaves the switch landing on its target instead of animating there.
    /// </summary>
    private void StartThemeEffect()
    {
        if (_themeScope is not null)
            return;
        _themeScope = new Scope(Scope.Current, this);
        _themeScope.Run(() => Effect.Start(ApplyTheme));
        _themeScope.Run(() => Effect.Start(ShowPage));
    }

    protected override void OnUnmount()
    {
        _compactMatches = [];
        _themeScope?.Dispose();
        _themeScope = null;
        base.OnUnmount();
    }

    protected override Node Build()
    {
        StartThemeEffect();
        _search = TextField(() => Query, value => Query = value)
            .InputPurpose(TextInputPurpose.Search).Role(SemanticRole.SearchInput)
            .Placeholder("Search controls")
            .AccessibleName("Search controls")
            .ClearButton(true)
            .Background(Color.Transparent)
            .Foreground(MaterialColors.OnSurface)
            .CornerRadius(0)
            .Border(0, Color.Transparent)
            .TextStyle(MaterialTypography.BodyMedium)
            .Padding(0, 10).Height(44).MinHeight(44).Grow()
            .TestId("search");
        _search.OnControlKeyDown(OnSearchKey, first: true);

        Node page = _pageHost.Grow().AlignItems(Align.Stretch).Clip().TestId("page-host")
            .Visible(() => !SearchingCompact());
        Node scaffold = MaterialUI.Scaffold(
                Stack(page, Dynamic(CompactResults))
                    .AlignItems(Align.Stretch).Grow())
            .WithTopBar(AppBar())
            .Background(MaterialColors.SurfaceContainer)
            .Grow();

        return Row(
                // Ours: a compact window gives the page the whole width. Keep the scaffold and its
                // editor mounted across a resize. The rail owns its own expand/collapse animation.
                Show(() => !Compact(), () => Dynamic(() =>
                {
                    string query = Query;
                    return Reactive.Untracked(() => Navigation(query));
                })),
                scaffold)
            .AlignItems(Align.Stretch).Grow()
            .Background(MaterialColors.SurfaceContainer)
            .Foreground(MaterialColors.OnSurface)
            .Provide(ShowCode, () => ShowsCode)
            .Provide(OpenPage, Navigate)
            .Shortcut(new KeyChord(Key.FromCodePoint('f'), KeyModifiers.Primary), () => _search.Focus())
            .Shortcut(new KeyChord(NamedKey.BrowserBack), GoBack)
            .Shortcut(new KeyChord(NamedKey.ArrowLeft, KeyModifiers.Alt), GoBack)
            .TestId("gallery-shell");
    }

    private const float CaptionButtonWidth = 38;

    private Node AppBar()
    {
        AppWindow window = AppWindow.Current;
        // Ours: allow for the platform's reserved strip or our own three caption buttons. Leave
        // room for the search field even with the rail expanded. Settings also offers the theme.
        // A rail already keeps the start of the bar clear of the window controls above it.
        float StartInset() => Compact() ? window.TitleBarInsets.Start
            : MathF.Max(0, window.TitleBarInsets.Start - MaterialNavigationRail.CollapsedWidth);
        float AvailableWidth() => window.Size.Width - StartInset() - window.TitleBarInsets.End
            - (window.SystemDrawsWindowButtons ? 0 : 3 * CaptionButtonWidth);

        Node navigation = Row(
                MaterialUI.IconButton("Back", Icons.ArrowBack, GoBack).Enabled(() => CanGoBack),
                Show(() => WindowWidth() < WideRailBreakpoint, CompactMenu,
                    () => MaterialUI.IconButton("Toggle navigation", Icons.Menu, () => Expanded = !Expanded)))
            .Gap(4);
        Node wordmark = Row(
                Icon(Icons.Widgets).Width(22).Height(22).Color(MaterialColors.Primary),
                Text("Material Gallery").TextStyle(MaterialTypography.TitleMedium).MaxLines(1))
            .Gap(8).AlignItems(Align.Center).MaxWidth(180);
        Node title = Row(
                wordmark.Visible(() => AvailableWidth() >= 800),
                Stack(SearchPill()).AlignItems(Align.Center).Grow())
            .Gap(12).AlignItems(Align.Center);
        Node actions = Row(
                Show(() => AvailableWidth() >= 320, () => Show(() => window.Theme.IsDark,
                    () => MaterialUI.IconButton("Use light theme", Icons.LightMode, ToggleTheme)
                        .ToolTip("Use light theme"),
                    () => MaterialUI.IconButton("Use dark theme", Icons.DarkMode, ToggleTheme)
                        .ToolTip("Use dark theme"))),
                Show(() => !window.SystemDrawsWindowButtons, () => Row(
                    CaptionButton(() => Icons.Minimize, "Minimize", FrameHit.MinimizeButton),
                    CaptionButton(() => window.State == WindowState.Maximized ? Icons.CloseFullscreen : Icons.OpenInFull,
                        "Maximize or restore", FrameHit.MaximizeButton),
                    CaptionButton(() => Icons.Close, "Close", FrameHit.CloseButton))))
            .Gap(4).AlignItems(Align.Center);

        return Row(
                MaterialUI.SmallAppBar(title, navigation, actions, accessibleName: "Material Gallery")
                    .WindowDrag().Background(MaterialColors.SurfaceContainer).Grow())
            .Padding(() => new Insets(StartInset(), 0, window.TitleBarInsets.End, 0))
            .Grow()
            .TestId("title-bar");
    }

    private Node SearchPill() =>
        MaterialUI.Surface(
                Row(
                        Icon(Icons.Search).Width(18).Height(18).Color(MaterialColors.OnSurfaceVariant),
                        _search.MinWidth(0).Grow())
                    .Gap(8).Padding(new Insets(14, 0, 10, 0)).AlignItems(Align.Center))
            .Fill(MaterialColors.SurfaceContainerHighest)
            .Corner(MaterialCorners.Full)
            .Height(44).MaxWidth(340);

    private static Node CaptionButton(Func<VectorPath> icon, string label, FrameHit role) =>
        Stack(Icon(icon).Width(17).Height(17)).Width(CaptionButtonWidth).Height(40)
            .AlignItems(Align.Center).CornerRadius(MaterialCorners.Medium)
            .Hover(s => s.Background(MaterialColors.SurfaceContainerHighest))
            .WindowButton(role).AccessibleName(label);

    // Source: Material 3 window size classes, compact width is below 600 dp.
    private static bool Compact() => WindowWidth() < 600;

    private bool SearchingCompact() => Compact() && !string.IsNullOrWhiteSpace(Query);

    // Ours: a 256 px rail beside a page leaves too little room for examples below 720 px.
    private const float WideRailBreakpoint = 720;

    /// <summary>The window's content width, tracked: a resize lays the navigation out again.</summary>
    private static float WindowWidth() => AppWindow.Current.Size.Width;

    // Ours: the catalog has many destinations. Keep them in a scrolling modal drawer, close it on
    // selection and leave the page's own horizontal drag gestures to its examples.
    private Node CompactMenu()
    {
        var open = new Signal<bool>(false);
        CatalogPage[] pages = [Home, .. Components, Settings];
        var entries = pages.Select(page => MaterialNavigationEntry.Destination(page.Title, page.Icon())).ToArray();
        Node trigger = MaterialUI.IconButton("Open navigation", Icons.Menu, () => open.Value = true)
            .TestId("open-catalog");
        Node heading = Row(
                Text("Gallery pages").TextStyle(MaterialTypography.TitleMedium).Grow(),
                MaterialUI.IconButton("Close navigation", Icons.Close, () => open.Value = false))
            .AlignItems(Align.Center);
        return MaterialUI.ModalNavigationDrawer(() => open.Value, value => open.Value = value,
            () => Array.FindIndex(pages, page => page.Id == Current),
            index =>
            {
                open.Value = false;
                Navigate(pages[index].Id);
            }, entries, trigger, header: heading, accessibleName: "Gallery pages")
            .Width(48).Height(48).TestId("catalog-drawer");
    }

    private Node? CompactResults()
    {
        _compactMatches = [];
        if (!SearchingCompact())
            return null;
        string term = Query.Trim();
        Node[] matches = Matches(term, includeHomeAndSettings: true)
            .Select(page => MaterialUI.ListItem(Text(page.Title),
                leading: Icon(page.Icon()).Width(24).Height(24), supporting: Text(page.Group),
                onClick: () => Navigate(page.Id)).AccessibleName(page.Title))
            .ToArray();
        _compactMatches = matches;
        return ScrollView(matches.Length != 0
                ? Column(matches).AlignItems(Align.Stretch).Role(SemanticRole.List)
                : Text($"No components match “{term}”.").Wrap().Padding(16))
            .OnControlKeyDown(OnResultKey, first: true).TestId("catalog-results");
    }

    // Source: SearchBar.kt, SearchBarDefaults.InputField. Down enters the list and Up can return
    // to the editor without changing the query. Enter belongs to the focused row.
    private void OnResultKey(KeyEventArgs e)
    {
        if (e.Handled || _search.IsComposing || e.Kind != KeyEventKind.Down)
            return;
        if (e.Key.Named == NamedKey.Escape)
        {
            _search.Focus();
            Query = "";
            e.Handled = true;
            return;
        }
        if (e.Key.Named is not (NamedKey.ArrowDown or NamedKey.ArrowUp))
            return;
        int index = Array.FindIndex(_compactMatches, static row => row.IsFocused);
        if (index < 0)
            return;
        int next = index + (e.Key.Named == NamedKey.ArrowUp ? -1 : 1);
        if (next < 0)
            _search.Focus();
        else if (next < _compactMatches.Length)
            _compactMatches[next].Focus();
        e.Handled = true;
    }

    private Node Navigation(string query)
    {
        string filter = query.Trim();
        bool isSearching = filter.Length != 0;
        CatalogPage[] pages = isSearching ? [.. Matches(filter, includeHomeAndSettings: true)] : [Home, .. Components];
        var entries = new List<MaterialNavigationRailEntry>();
        foreach (CatalogPage page in pages)
            entries.Add(MaterialNavigationRailEntry.Destination(page.Title, page.Icon()));

        bool Wide() => Expanded && AppWindow.Of(this).Size.Width >= WideRailBreakpoint;
        Node footer = MaterialUI.IconButton("Settings", Icons.Settings, () => Navigate(Settings.Id))
            .ToolTip("Settings");
        return MaterialUI.AnimatedNavigationRail(
                Wide,
                () => Array.FindIndex(pages, page => page.Id == Current),
                index => Navigate(pages[index].Id), entries.ToArray(),
                expandedWidth: 256, footer: footer, accessibleName: "Gallery pages",
                containerColor: MaterialColors.SurfaceContainer)
            .Padding(0).TestId("navigation");
    }

    /// <summary>
    /// The page host and the pages made so far: a page is made on its first visit, kept, and put into the host, so it
    /// keeps its state, its scroll position and its controls' nodes. The host is part of <see cref="Build"/>, and the
    /// pages are made by the effect below, never inside a Dynamic run, whose nodes are disposed with that run.
    /// </summary>
    private readonly StackLayout _pageHost = Stack().AlignItems(Align.Stretch);
    private readonly Dictionary<string, Node> _pages = new();
    private Node? _shownPage;

    private Node PageFor(string id) =>
        _pages.TryGetValue(id, out Node? page) ? page : _pages[id] = PageView(FindPage(id));

    /// <summary>Puts the page for the current route into the host, when the route changes.</summary>
    private void ShowPage()
    {
        string route = Current;
        Node page = PageFor(route);
        if (ReferenceEquals(page, _shownPage))
            return;
        _pageHost.ReplaceChildren([page]);
        _shownPage = page;
    }

    private Node PageView(CatalogPage page)
    {
        Node body = page.Id switch
        {
            "home" => CatalogHome(),
            "settings" => SettingsView(),
            _ => Column(
                    PageHeader(page.Group, page.Title, page.Description),
                    page.Create!(),
                    PageFooter())
                .Gap(24).AlignItems(Align.Stretch),
        };
        return ScrollView(Column(body)
                .Gap(24).Padding(() => Compact() ? new Insets(16, 16) : new Insets(28, 28, 32, 32))
            .MaxWidth(1110).AlignItems(Align.Stretch))
            .ScrollBars(true).TestId("page:" + page.Id);
    }

    private Node SettingsView() =>
        Column(
            PageHeader("Settings", "Settings", "Configure how the gallery resolves its Material theme."),
            MaterialUI.OutlinedCard(Column(
                    Row(
                        MaterialUI.Surface(Stack(Icon(Icons.Palette).Width(22).Height(22)).AlignItems(Align.Center))
                            .Width(40).Height(40).Fill(MaterialColors.PrimaryContainer).Corner(MaterialCorners.Full),
                        Column(
                            Text("Appearance").TextStyle(MaterialTypography.TitleMedium),
                            Text("The gallery follows the system by default; these switches pin it.")
                                .TextStyle(MaterialTypography.BodySmall).Color(MaterialColors.OnSurfaceVariant).Wrap())
                            .Gap(2).Grow())
                        .Gap(12).AlignItems(Align.Center),
                    MaterialUI.HorizontalDivider(),
                    MaterialUI.Switch(() => FollowsSystem, value => FollowsSystem = value, "Follow the system appearance"),
                    MaterialUI.Switch(() => Dark, value => Dark = value, "Dark palette").Enabled(() => !FollowsSystem),
                    MaterialUI.Switch(() => DynamicColor, value => DynamicColor = value, "Dynamic colour from the system accent"),
                    MaterialUI.Switch(() => ShowsCode, value => ShowsCode = value, "Show source by default"))
                    .Gap(14).Padding(20).AlignItems(Align.Stretch)),
            MaterialUI.Surface(
                    Row(
                        Icon(Icons.Info).Width(20).Height(20).Color(MaterialColors.OnSurfaceVariant),
                        Text(() => Appearance()).TextStyle(MaterialTypography.BodyMedium)
                            .Color(MaterialColors.OnSurfaceVariant).Wrap().Grow())
                        .Gap(10).AlignItems(Align.Center).Padding(16))
                .Fill(MaterialColors.SurfaceContainerHigh).Corner(MaterialCorners.Large),
            PageFooter())
            .Gap(20).AlignItems(Align.Stretch);

    private static Node PageFooter() =>
        Column(
            MaterialUI.HorizontalDivider(),
            Text("Material 3 Expressive · Fuju").TextStyle(MaterialTypography.LabelSmall)
                .Color(MaterialColors.OnSurfaceVariant))
            .Gap(12).AlignItems(Align.Start);

    private Node CatalogHome()
    {
        int pages = Components.Length;
        return Column(
            Hero(),
            Wrap(
                    Stat(pages.ToString(), "component pages", Icons.GridView),
                    Stat("3", "appearance modes", Icons.Palette),
                    Stat("48", "colour roles", Icons.AutoAwesome))
                .Gap(12, 12),
            Section("Browse by category", "Every page pairs an interactive example with the C# that builds it.", Categories()))
            .Gap(28).AlignItems(Align.Stretch);
    }

    private Node Hero()
    {
        Node text = Column(
                Text("MATERIAL 3 EXPRESSIVE").TextStyle(MaterialTypography.LabelLarge).Color(MaterialColors.Primary),
                Text("Build interfaces that move like Material.").TextStyle(MaterialTypography.DisplaySmall)
                    .Heading(1).Wrap(),
                Text("Colour roles, a type scale, Expressive shapes and motion, and the controls that use them, "
                        + "all ready for Fuju's native renderer.").TextStyle(MaterialTypography.BodyLarge)
                    .Color(MaterialColors.OnSurfaceVariant).Wrap(),
                Wrap(
                        MaterialUI.FilledButton("Browse components", () => Navigate("buttons"), Icons.GridView),
                        MaterialUI.OutlinedButton("Foundations", () => Navigate("foundations"), Icons.Palette),
                        MaterialUI.TextButton("Settings", () => Navigate("settings"), Icons.Settings))
                    .Gap(8))
            .Gap(12).MaxWidth(480);
        return MaterialUI.Surface(
                Wrap(text, ShapeCluster()).Gap(24, 24).AlignItems(Align.Center)
                    .Padding(() => Compact() ? new Insets(16, 16) : new Insets(28, 28)))
            .Fill(MaterialColors.SurfaceContainerLow)
            .Border(1, MaterialColors.OutlineVariant)
            .Corner(MaterialCorners.ExtraLarge);
    }

    private static Node ShapeCluster() =>
        Row(
                MaterialUI.Surface(Stack()).Width(108).Height(108)
                    .Fill(MaterialColors.PrimaryContainer).Shape(MaterialShapes.Sunny),
                MaterialUI.Surface(Stack()).Width(78).Height(78)
                    .Fill(MaterialColors.SecondaryContainer).Shape(MaterialShapes.Cookie9Sided),
                MaterialUI.Surface(Stack()).Width(60).Height(60)
                    .Fill(MaterialColors.TertiaryContainer).Shape(MaterialShapes.Flower))
            .Gap(10).AlignItems(Align.Center);

    private static Node Stat(string value, string label, VectorPath icon) =>
        MaterialUI.Surface(
                Row(
                        MaterialUI.Surface(Stack(Icon(icon).Width(20).Height(20)).AlignItems(Align.Center))
                            .Width(36).Height(36).Fill(MaterialColors.SecondaryContainer).Corner(MaterialCorners.Full),
                        Column(
                            Text(value).TextStyle(MaterialTypography.HeadlineSmall),
                            Text(label).TextStyle(MaterialTypography.LabelMedium)
                                .Color(MaterialColors.OnSurfaceVariant))
                            .Gap(0).Grow())
                    .Gap(12).AlignItems(Align.Center).Padding(14))
            .Fill(MaterialColors.SurfaceContainerHigh).Corner(MaterialCorners.Large).Width(260);

    private Node Categories() =>
        Column(Components.GroupBy(page => page.Group).Select(group =>
                Column(
                        Row(
                                Text(group.Key).TextStyle(MaterialTypography.TitleMedium).Heading(3),
                                Spacer().Grow(),
                                Text(group.Count() == 1 ? "1 page" : $"{group.Count()} pages")
                                    .TextStyle(MaterialTypography.LabelMedium).Color(MaterialColors.OnSurfaceVariant))
                            .AlignItems(Align.Center),
                        Wrap(group.Select(ComponentCard).ToArray()).Gap(12, 12))
                    .Gap(12).AlignItems(Align.Stretch))
                .ToArray())
            .Gap(28).AlignItems(Align.Stretch);

    private Node ComponentCard(CatalogPage page) =>
        MaterialUI.FilledCard(
                Row(
                        MaterialUI.Surface(Stack(Icon(page.Icon()).Width(22).Height(22)).AlignItems(Align.Center))
                            .Width(40).Height(40).Fill(MaterialColors.PrimaryContainer).Corner(MaterialCorners.Full),
                        Column(
                                Text(page.Title).TextStyle(MaterialTypography.TitleSmall),
                                Text(page.Description).TextStyle(MaterialTypography.BodySmall)
                                    .Color(MaterialColors.OnSurfaceVariant).MaxLines(2))
                            .Gap(2).Grow(),
                        Icon(Icons.ArrowForward).Width(18).Height(18).Color(MaterialColors.OnSurfaceVariant))
                    .Gap(12).AlignItems(Align.Center).Padding(14),
                () => Navigate(page.Id), page.Title)
            .Width(288);

    /// <summary>What the settings resolve to now, for the settings page to show.</summary>
    private string Appearance()
    {
        Theme window = AppWindow.Current.Theme;
        string variant = window.IsDark ? "dark" : "light";
        Color accent = window.Accent;
        string from = accent == Seed ? "Material's seed" : "the system accent";
        string color = DynamicColor
            ? $"dynamic, from {from} #{(byte)MathF.Round(accent.R * 255):X2}{(byte)MathF.Round(accent.G * 255):X2}{(byte)MathF.Round(accent.B * 255):X2}"
            : "baseline palette";
        return $"Now {(FollowsSystem ? "following the system" : "fixed")}: {variant}, {color}.";
    }

    private static CatalogPage FindPage(string id) =>
        id == Settings.Id ? Settings : Components.FirstOrDefault(page => page.Id == id) ?? Home;

    // Ours: the first result is also the destination of Enter. Rank a title above a category
    // or keyword, while keeping catalog order among equally good matches.
    internal static IEnumerable<CatalogPage> Matches(string query, bool includeHomeAndSettings = false)
    {
        IEnumerable<CatalogPage> pages = includeHomeAndSettings ? Components.Prepend(Home).Append(Settings) : Components;
        if (query.Length == 0)
            return pages;
        return pages.Where(page => page.Matches(query))
            .OrderByDescending(page => page.Title.Equals(query, StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(page => page.Title.StartsWith(query, StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(page => page.Title.Contains(query, StringComparison.OrdinalIgnoreCase));
    }

    private void ToggleTheme()
    {
        FollowsSystem = false;
        Dark = !AppWindow.Current.Theme.IsDark;
    }

    private void OnSearchKey(KeyEventArgs e)
    {
        if (_search.IsComposing || Query.Length == 0)
            return;
        if (e.Key.Named == NamedKey.ArrowDown && _compactMatches.Length != 0)
            _compactMatches[0].Focus();
        else if (e.Key == Key.Escape)
            Query = "";
        else if (e.Key == Key.Enter && Query.Trim() is { Length: > 0 } term &&
            Matches(term, includeHomeAndSettings: true).FirstOrDefault() is { } first)
            Navigate(first.Id);
        else
            return;
        e.Handled = true;
    }

    private void Navigate(string id)
    {
        if (Current != id)
        {
            _history.Push(Current);
            Current = id;
            CanGoBack = true;
        }
        Query = "";
    }

    private void GoBack()
    {
        if (_history.TryPop(out string? previous))
        {
            Current = previous;
            CanGoBack = _history.Count != 0;
            Query = "";
        }
    }

    internal sealed record CatalogPage(string Id, string Title, string Group, string Description,
        Func<VectorPath> Icon, Func<Node>? Create = null, string Keywords = "")
    {
        public bool Matches(string query) =>
            Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            Group.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            Keywords.Contains(query, StringComparison.OrdinalIgnoreCase);
    }
}
