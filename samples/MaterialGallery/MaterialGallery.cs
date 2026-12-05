using Fuju;
using Fuju.Accessibility;
using Fuju.Input;
using Fuju.Material;
using Fuju.Theming;
using static Fuju.UI;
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
            MinSize = new Size(640, 480),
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
        new("badges", "Badges", "Feedback", "Small status dots and reactive counts, shown alone or attached to an icon.", () => Icons.Notifications, () => new BadgesPage(), "badge dot notification count status anchor attached"),
        new("buttons", "Buttons", "Actions", "Five button treatments and buttons that toggle a selected state.", () => Icons.SmartButton, () => new ButtonsPage()),
        new("button-groups", "Button groups", "Actions", "Related actions with either press-driven width or connected corners.", () => Icons.GroupWork, () => new ButtonGroupsPage()),
        new("split-buttons", "Split buttons", "Actions", "A primary action paired with an independently operable trailing action.", () => Icons.ExpandMore, () => new SplitButtonsPage()),
        new("icon-buttons", "Icon buttons", "Actions", "Compact actions and toggles represented by an icon.", () => Icons.TouchApp, () => new IconButtonsPage()),
        new("fab", "Floating action buttons", "Actions", "Icon and extended buttons for a screen's primary action.", () => Icons.Add, () => new FabPage(), "fab extended"),
        new("fab-menu", "FAB menu", "Actions", "A floating action button that expands into selectable actions.", () => Icons.ExpandMore, () => new FabMenuPage(), "fab menu floating action button"),
        new("menus", "Menus", "Actions", "Baseline dropdown menus with icon, separator and disabled action examples.", () => Icons.MoreVert, () => new MenusPage(), "menu dropdown popup action separator disabled"),
        new("dialogs", "Dialogs", "Surfaces", "Basic confirmation and full-screen editing dialogs with caller-built actions, modal focus, and dismissal.", () => Icons.Chat, () => DialogsPage.Create(), "dialog modal confirmation full screen escape focus"),
        new("carousel", "Carousel", "Surfaces", "Equal-width horizontally scrolling cards with snap points and keyboard navigation.", () => Icons.ViewColumn, () => new CarouselPage(), "carousel horizontal snap cards"),
        new("bottom-sheet", "Bottom sheet", "Surfaces", "Modal bottom sheet with scrollable content and dismissal behavior.", () => Icons.ExpandMore, () => new BottomSheetPage(), "bottom sheet modal scrim escape"),
        new("side-sheet", "Side sheet", "Surfaces", "Standard and modal side sheets alongside or over primary content.", () => Icons.WebAsset, () => new SideSheetsPage(), "side sheet standard modal"),
        new("floating-toolbar", "Floating toolbar", "Actions", "Floating action toolbars in horizontal and vertical layouts, with optional FABs and scroll collapse.", () => Icons.ContentCopy, () => new FloatingToolbarPage(), "floating toolbar with fab vibrant emphasis scroll collapse expand"),
        new("segmented", "Segmented buttons", "Selection", "Connected buttons for exclusive or independent choices.", () => Icons.ViewColumn, () => new SegmentedButtonsPage()),
        new("time-picker", "Time picker", "Selection", "Choose a time with a clock dial or validated text input, then confirm or cancel a dialog draft.", () => Icons.Schedule, () => new TimePickerPage(), "time clock input 12 hour 24 hour am pm dialog confirm cancel"),
        new("date-picker", "Date picker", "Selection", "Choose and confirm a single date or date range with calendar, text input, docked and modal pickers.", () => Icons.CalendarToday, () => new DatePickerPage(), "date calendar range input docked dialog modal confirm cancel"),
        new("checkbox", "Checkboxes", "Selection", "Independent choices with checked, unchecked and mixed states.", () => Icons.CheckBox, () => new CheckboxPage(), "selection controls"),
        new("radio", "Radio buttons", "Selection", "Select one option from a group.", () => Icons.RadioButtonChecked, () => new RadioPage(), "selection controls"),
        new("switch", "Switches", "Selection", "Turn a setting on or off.", () => Icons.ToggleOn, () => new SwitchPage(), "selection controls toggle switch"),
        new("chips", "Chips", "Selection", "Compact suggestions, filters, and removable inputs.", () => Icons.FilterList, () => new ChipsPage()),
        new("slider", "Sliders", "Selection", "Choose a continuous value, discrete value or range.", () => Icons.Tune, () => new SlidersPage()),
        new("fields", "Text fields", "Text and search", "Filled and outlined editors with floating labels, supporting text and an exposed dropdown select.", () => Icons.TextFields, () => new FieldsPage()),
        new("search", "Search bar", "Text and search", "A docked search field with keyboard-navigable suggestions.", () => Icons.Search, () => new SearchPage()),
        new("rail", "Navigation rail", "Navigation", "Collapsed, animated and expanded rails, plus a modal expanded rail.", () => Icons.Menu, () => new RailPage(), "modal expanded rail escape focus"),
        new("navigation-bar", "Navigation bar", "Navigation", "Standard and short bars with keyboard selection, external state, and responsive arrangements.", () => Icons.Tab, () => new NavigationBarPage(), "bottom navigation equal weight centered top start rtl selection indicator"),
        new("navigation-drawer", "Navigation drawer", "Navigation", "Permanent, dismissible and modal drawers with selection and dismissal.", () => Icons.Menu, () => new NavigationDrawerPage(), "modal permanent dismissible scrim escape focus overlay"),
        new("scaffold", "Scaffold", "Navigation", "An app bar, content, a bottom bar, a floating action button and a snackbar placed over them.", () => Icons.Dashboard, () => new ScaffoldPage(), "scaffold app bar bottom bar fab snackbar layout"),
        new("app-bars", "App bars", "Navigation", "Top bars with navigation, actions, search and scroll-linked collapse.", () => Icons.WebAsset, () => new AppBarsPage()),
        new("tabs", "Tabs", "Navigation", "Fixed and scrollable tabs with a moving selection indicator.", () => Icons.Tab, () => new TabsPage()),
        new("dividers", "Dividers", "Navigation", "Horizontal and vertical rules with optional logical insets.", () => Icons.LinearScale, () => new DividersPage(), "divider horizontal vertical inset indented separator"),
        new("lists", "Lists", "Selection", "One to three line items with supporting content, slots, selection, grouping and scrolling.", () => Icons.ViewList, () => new ListsPage(), "list item single line multi line leading trailing supporting continuous segmented selectable disabled scroll"),
        new("surfaces", "Surfaces", "Surfaces", "The surface node: fill and content roles, shape, tonal elevation, border, and the clickable and selectable forms.", () => Icons.WebAsset, () => new SurfacePage(), "surface fill tonal elevation border shape clickable selectable"),
        new("shapes", "Shapes", "Surfaces", "The thirty-five rounded polygons, morphing between two of them, and a surface drawn as one.", () => Icons.Category, () => new ShapesPage(), "shape polygon morph cookie burst heart pill clover"),
        new("cards", "Cards", "Surfaces", "Elevated, filled, outlined and interactive surfaces.", () => Icons.ViewAgenda, () => new CardsPage()),
        new("progress", "Progress indicators", "Feedback", "Linear and circular progress in straight and wavy styles.", () => Icons.LinearScale, () => new ProgressPage()),
        new("loading-indicator", "Loading indicators", "Feedback", "Contained and uncontained shape-morphing indicators with determinate progress or continuous motion.", () => Icons.Refresh, () => new LoadingIndicatorPage(), "loading progress indeterminate determinate shape morph rotate"),
        new("tooltips", "Tooltips", "Feedback", "Plain labels for icon actions and rich tooltips with context and one action.", () => Icons.Info, () => new TooltipsPage(), "tooltip plain rich hover escape dismiss"),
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

    private readonly Stack<string> _history = new();
    private TextEditorNode _search = null!;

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
                AppTheme.Light = MaterialTheme.Expressive(seed, ThemeVariant.Light);
                AppTheme.Dark = MaterialTheme.Expressive(seed, ThemeVariant.Dark);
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
        _themeScope?.Dispose();
        _themeScope = null;
        base.OnUnmount();
    }

    protected override Node Build()
    {
        StartThemeEffect();
        _search = TextField(() => Query, value => Query = value)
            .Placeholder("Search controls")
            .AccessibleName("Search controls")
            .ClearButton(true)
            .Background(MaterialColors.SurfaceContainerHighest)
            .Foreground(MaterialColors.OnSurface)
            .CornerRadius(MaterialCorners.Full)
            .TextStyle(MaterialTypography.BodyMedium)
            .Padding(14, 11).Height(44).MinHeight(44).MinWidth(96).MaxWidth(340).Grow()
            .TestId("search");
        _search.OnControlKeyDown(OnSearchKey, first: true);

        return Column(
                TitleBar(),
                Row(
                    // Composed keeps a permanent rail at expanded widths and collapses it on compact windows: a 256 px
                    // rail beside a page leaves too little room for the examples below about 720 px.
                    Dynamic(() => Navigation(Expanded && WindowWidth() >= CompactBreakpoint, Query)),
                    _pageHost.Grow()
                        .AlignItems(Align.Stretch).Clip()
                        .Background(MaterialColors.Surface)
                        .Border(new Insets(1, 1, 0, 0), MaterialColors.OutlineVariant)
                        .CornerRadius(new RelativeCornerRadii(20, 0, 0, 0))
                        .TestId("page-host"))
                    .AlignItems(Align.Stretch).Grow())
            .AlignItems(Align.Stretch)
            .Background(MaterialColors.SurfaceContainerLow).Foreground(MaterialColors.OnSurface)
            .Provide(ShowCode, () => ShowsCode)
            .Shortcut(new KeyChord(Key.FromCodePoint('f'), KeyModifiers.Primary), () => _search.Focus())
            .Shortcut(new KeyChord(NamedKey.BrowserBack), GoBack)
            .Shortcut(new KeyChord(NamedKey.ArrowLeft, KeyModifiers.Alt), GoBack);
    }

    private Node TitleBar()
    {
        AppWindow window = AppWindow.Current;
        return Row(
                Row(
                    MaterialIconButton.Standard("Back", Icons.ArrowBack, GoBack).Enabled(() => CanGoBack),
                    MaterialIconButton.Standard("Toggle navigation", Icons.Menu, () => Expanded = !Expanded),
                    // A compact window has no room for the wordmark beside the search field; the icon keeps the identity.
                    Show(() => WindowWidth() >= CompactBreakpoint, () => Icon(Icons.Widgets).Width(22).Height(22)
                        .Color(MaterialColors.Primary)),
                    Show(() => WindowWidth() >= CompactBreakpoint, () => Text("Material Gallery")
                        .TextStyle(MaterialTypography.TitleMedium).MaxLines(1)),
                    Spacer().MinWidth(8).Grow(),
                    _search,
                    Spacer().MinWidth(8).Grow())
                    .Grow().Gap(4).AlignItems(Align.Center)
                    .Padding(() => new Insets(8 + window.TitleBarInsets.Start, 0, 8 + window.TitleBarInsets.End, 0))
                    .WindowDrag(),
                Show(() => !window.SystemDrawsWindowButtons, () => Row(
                    CaptionButton(() => Icons.Minimize, "Minimize", FrameHit.MinimizeButton),
                    CaptionButton(() => window.State == WindowState.Maximized ? Icons.CloseFullscreen : Icons.OpenInFull,
                        "Maximize or restore", FrameHit.MaximizeButton),
                    CaptionButton(() => Icons.Close, "Close", FrameHit.CloseButton))))
            .AlignItems(Align.Center).Height(60).TestId("title-bar");
    }

    private static Node CaptionButton(Func<VectorPath> icon, string label, FrameHit role) =>
        Stack(Icon(icon).Width(17).Height(17)).Width(38).Height(40)
            .AlignItems(Align.Center).CornerRadius(MaterialCorners.Medium)
            .Hover(s => s.Background(MaterialColors.SurfaceContainerHighest))
            .WindowButton(role).AccessibleName(label);

    /// <summary>The width below which the gallery collapses its navigation, from the compact breakpoint.</summary>
    private const float CompactBreakpoint = 720;

    /// <summary>The window's content width, tracked: a resize lays the navigation out again.</summary>
    private static float WindowWidth() => AppWindow.Current.Size.Width;

    private Node Navigation(bool expanded, string query)
    {
        string filter = query.Trim();
        bool isSearching = filter.Length != 0;
        CatalogPage[] pages = isSearching ? Matches(filter) : [Home, .. Components];
        var entries = new List<MaterialNavigationRailEntry>();
        string? group = null;
        foreach (CatalogPage page in pages)
        {
            if (!isSearching && page.Group != group)
            {
                group = page.Group;
                entries.Add(MaterialNavigationRailEntry.GroupHeading(group));
            }
            entries.Add(MaterialNavigationRailEntry.Destination(page.Title, page.Icon()));
        }

        Node footer = expanded
            ? MaterialButton.Text("Settings", () => Navigate(Settings.Id), Icons.Settings)
            : MaterialIconButton.Standard("Settings", Icons.Settings, () => Navigate(Settings.Id));
        Node? header = isSearching
            ? Text(pages.Length == 0 ? "No results" : "Search results")
                .Wrap().TextStyle(MaterialTypography.LabelLarge).Color(MaterialColors.OnSurfaceVariant)
            : null;
        return MaterialNavigationRail.Create(
                () => Array.FindIndex(pages, page => page.Id == Current),
                index => Navigate(pages[index].Id), entries.ToArray(),
                expanded ? MaterialNavigationRailMode.Expanded : MaterialNavigationRailMode.Collapsed,
                expandedWidth: 256, header: header, footer: footer, accessibleName: "Gallery pages")
            .Padding(0).Background(MaterialColors.SurfaceContainerLow).TestId("navigation");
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
        Node content = page.Id switch
        {
            "home" => CatalogHome(),
            "settings" => Column(
                MaterialSwitch.Create(() => FollowsSystem, value => FollowsSystem = value, "Follow the system appearance"),
                MaterialSwitch.Create(() => Dark, value => Dark = value, "Dark palette").Enabled(() => !FollowsSystem),
                MaterialSwitch.Create(() => DynamicColor, value => DynamicColor = value, "Dynamic colour from the system accent"),
                MaterialSwitch.Create(() => ShowsCode, value => ShowsCode = value, "Show source by default"),
                Text(() => Appearance()).TextStyle(MaterialTypography.BodyMedium).Color(MaterialColors.OnSurfaceVariant))
                .Gap(16).AlignItems(Align.Start),
            _ => page.Create!(),
        };
        return ScrollView(Column(
                Text(page.Title).TextStyle(MaterialTypography.HeadlineLarge).Wrap().Heading(1).TestId("page-title"),
                Text(page.Description).TextStyle(MaterialTypography.BodyLarge).Wrap().Color(MaterialColors.OnSurfaceVariant),
                content)
            .Gap(20).Padding(new Insets(26, 24, 26, 32)).MaxWidth(1110).AlignItems(Align.Stretch))
            .ScrollBars(true).TestId("page:" + page.Id);
    }

    private Node CatalogHome() =>
        Column(
            Text("Browse by category").TextStyle(MaterialTypography.TitleLarge).Heading(2),
            Wrap(Components.GroupBy(page => page.Group).Select(group =>
                MaterialCard.Outlined(Column(
                        Text(group.Key).TextStyle(MaterialTypography.TitleMedium).Heading(3),
                        Column(group.Select(page => MaterialButton.Text(page.Title,
                            () => Navigate(page.Id), page.Icon()).AlignSelf(Align.Start)).ToArray()).Gap(2))
                    .AlignItems(Align.Stretch).Padding(12).Gap(8)).Width(228))
                .ToArray()).Gap(12, 12))
            .Gap(12).AlignItems(Align.Stretch);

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

    private static CatalogPage[] Matches(string query) =>
        [.. Components.Prepend(Home).Append(Settings).Where(page => page.Matches(query))];

    private void OnSearchKey(KeyEventArgs e)
    {
        if (_search.IsComposing || Query.Length == 0)
            return;
        if (e.Key == Key.Escape)
            Query = "";
        else if (e.Key == Key.Enter && Matches(Query.Trim()).FirstOrDefault() is { } first)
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

    private sealed record CatalogPage(string Id, string Title, string Group, string Description,
        Func<VectorPath> Icon, Func<Node>? Create = null, string Keywords = "")
    {
        public bool Matches(string query) =>
            Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            Group.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            Keywords.Contains(query, StringComparison.OrdinalIgnoreCase);
    }
}
