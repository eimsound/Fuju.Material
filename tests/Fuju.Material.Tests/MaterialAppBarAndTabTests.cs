using Fuju.Accessibility;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Testing;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialAppBarAndTabTests
{
    [TestMethod]
    public void AppBarVariantsExposeNamedSlotsAndStayWithinNarrowLayout()
    {
        var behavior = new MaterialAppBarScrollBehavior();
        using UITest ui = UITest.Mount(() => Column(
                MaterialUI.SmallAppBar(Text("Inbox"), Text("Navigation"), Text("Actions"), Text("Inline search")),
                MaterialUI.MediumFlexibleAppBar(Text("Library"), subtitle: Text("Your collection"), scrollBehavior: behavior, accessibleName: "Medium bar"),
                MaterialUI.LargeFlexibleAppBar(Text("Explore"), subtitle: Text("Browse topics"), accessibleName: "Large bar"),
                MaterialUI.SearchAppBar(Text("Search field")))
            .Width(280), new Size(300, 520));
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.Toolbar, "App bar"));
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.Toolbar, "Search app bar"));
        Assert.IsNotNull(ui.FindByText("Inline search"));
        Assert.AreEqual(152f, UITest.BoundsOf(ui.FindAccessible(SemanticRole.Toolbar, "Large bar").Node!).Height);
        Assert.IsLessThanOrEqualTo(300f, UITest.BoundsOf(ui.FindByText("Explore")).Right);
    }

    [TestMethod]
    public void TabsSelectByPointerAndArrowKeysAndExposeTabSemanticsInRtl()
    {
        Signal<int> selected = new(0);
        using UITest ui = UITest.Mount(() => MaterialUI.TabRow(() => selected.Value, value => selected.Value = value,
                [new MaterialTab("Overview"), new MaterialTab("Details"), new MaterialTab("Disabled", IsEnabled: false)],
                MaterialTabKind.Secondary, MaterialTabLayout.Fixed)
            .Direction(LayoutDirection.RightToLeft).Width(190).Theme(MaterialTheme.Light), new Size(210, 100));
        Node overview = ui.FindAccessible(SemanticRole.Tab, "Overview").Node!;
        Assert.IsTrue(ui.Focus(overview));
        Assert.IsTrue(ui.Press(Key.ArrowLeft));
        Assert.AreEqual(1, selected.Value);
        ui.AdvanceTime(TimeSpan.FromSeconds(1));
        Rect details = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Tab, "Details").Node!);
        Rect rtlIndicator = UITest.BoundsOf(ui.FindByTestId("material-tab-indicator"));
        Assert.AreEqual(details.X + (details.Width - rtlIndicator.Width) / 2, rtlIndicator.X, 0.1f,
            "the shared indicator follows the selected tab's RTL geometry");
        Assert.IsTrue(ui.Press(Key.ArrowRight));
        Assert.AreEqual(0, selected.Value, "arrow navigation skips disabled tabs and wraps");
        Node detailsTab = ui.FindAccessible(SemanticRole.Tab, "Details").Node!;
        ui.Click(detailsTab);
        Assert.AreEqual(1, selected.Value, "pointer activation selects a tab");
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Tab, "Disabled").IsDisabled);
        Assert.IsTrue(overview.IsRightToLeft);
        Rect listBounds = UITest.BoundsOf(ui.FindAccessible(SemanticRole.TabList, "Tabs").Node!);
        Assert.IsTrue(UITest.BoundsOf(overview).Right <= listBounds.Right);
    }

    [TestMethod]
    public void ScrollableTabsStayClippedAtNarrowWidths()
    {
        int selected = 0;
        using UITest ui = UITest.Mount(() => MaterialUI.TabRow(() => selected, value => selected = value,
                [new MaterialTab("One"), new MaterialTab("Two"), new MaterialTab("A much longer third tab"), new MaterialTab("Four")],
                MaterialTabKind.Primary, MaterialTabLayout.Scrollable)
            .Width(150), new Size(170, 80));
        Node last = ui.FindAccessible(SemanticRole.Tab, "Four").Node!;
        Assert.IsTrue(UITest.BoundsOf(last).Right > 150, "later tabs occupy scrollable content beyond the viewport");
        Node list = ui.FindAccessible(SemanticRole.TabList, "Tabs").Node!;
        Assert.IsTrue(list.Parent is Fuju.ScrollViewNode viewport && UITest.BoundsOf(viewport).Right <= 170,
            "the viewport remains clipped to the narrow host");
    }

    [TestMethod]
    public void FlexibleAppBarCollapsesAndExpandsFromScrollHostInput()
    {
        var behavior = new MaterialAppBarScrollBehavior();
        Node bar = null!;
        Node scrollHost = null!;
        Node[] contentLines = Enumerable.Range(0, 24).Select(i => Text("Scrollable content " + i)).ToArray();
        using UITest ui = UITest.Mount(() => Column(
                bar = MaterialUI.MediumFlexibleAppBar(Text("Library"), subtitle: Text("Your collection"), scrollBehavior: behavior),
                scrollHost = behavior.Bind(ScrollView(Column(contentLines), ScrollAxes.Vertical).Height(180)))
            .AlignItems(Align.Stretch), new Size(360, 360));
        float expanded = UITest.BoundsOf(bar).Height;
        TextNode title = ui.FindByText("Library");
        float expandedTitleY = UITest.BoundsOf(title).Y - UITest.BoundsOf(bar).Y;
        Assert.IsGreaterThanOrEqualTo(MaterialAppBarTokens.SmallHeight, expandedTitleY, "the expanded title occupies the lower row");
        Assert.AreEqual(0f, behavior.Offset);

        ui.Scroll(scrollHost, 0, 24);
        ui.RunUntilIdle();
        Assert.IsTrue(((Fuju.ScrollViewNode)scrollHost).ScrollOffset.Y > 0, "the host content also receives the real wheel delta");
        float intermediate = UITest.BoundsOf(bar).Height;
        float intermediateTitleY = UITest.BoundsOf(title).Y - UITest.BoundsOf(bar).Y;
        Assert.IsTrue(behavior.CollapseFraction > 0 && behavior.CollapseFraction < 1);
        Assert.IsTrue(intermediate < expanded, "upward content scroll reduces expanded app bar height");
        Assert.IsLessThan(expandedTitleY, intermediateTitleY, "the title moves toward the compact row");

        ui.Scroll(scrollHost, 0, 120);
        ui.RunUntilIdle();
        Assert.AreEqual(1f, behavior.CollapseFraction);
        Assert.AreEqual(MaterialAppBarTokens.SmallHeight, UITest.BoundsOf(bar).Height);
        Assert.IsLessThan(intermediateTitleY, UITest.BoundsOf(title).Y - UITest.BoundsOf(bar).Y);

        ui.Scroll(scrollHost, 0, -120);
        ui.RunUntilIdle();
        Assert.AreEqual(0f, behavior.CollapseFraction);
        Assert.AreEqual(expanded, UITest.BoundsOf(bar).Height);
    }

    [TestMethod]
    public void NarrowFlexibleAppBarKeepsTitleOutOfTheSlotsAndDropsItsSubtitleWhileCollapsing()
    {
        var behavior = new MaterialAppBarScrollBehavior();
        Node bar = null!;
        Node scrollHost = null!;
        Node[] contentLines = Enumerable.Range(0, 24).Select(i => Text("Scrollable content " + i)).ToArray();
        using UITest ui = UITest.Mount(() => Column(
                bar = MaterialUI.MediumFlexibleAppBar(Text("Library collection"), navigation: Text("Nav"),
                    actions: Text("Actions"), subtitle: Text("Your collection"), scrollBehavior: behavior,
                    accessibleName: "Narrow bar"),
                scrollHost = behavior.Bind(ScrollView(Column(contentLines), ScrollAxes.Vertical).Height(160)))
            .AlignItems(Align.Stretch), new Size(220, 320));

        TextNode title = ui.FindByText("Library collection");
        TextNode subtitle = ui.FindByText("Your collection");
        Rect navigation = UITest.BoundsOf(ui.FindByText("Nav"));
        Rect actions = UITest.BoundsOf(ui.FindByText("Actions"));

        foreach (float offset in new[] { 0f, 8f, 24f, 48f, 60f, 66f, 72f })
        {
            ui.Scroll(scrollHost, 0, -400);
            ui.RunUntilIdle();
            if (offset > 0)
            {
                ui.Scroll(scrollHost, 0, offset);
                ui.RunUntilIdle();
            }
            float progress = behavior.CollapseFraction;
            Rect bounds = UITest.BoundsOf(bar);
            Rect titleBounds = UITest.BoundsOf(title);
            Rect subtitleBounds = UITest.BoundsOf(subtitle);
            string stage = $"offset={offset}, progress={progress}";

            Assert.IsGreaterThanOrEqualTo(bounds.X, titleBounds.X, $"{stage}: the title starts inside the bar");
            Assert.IsLessThanOrEqualTo(bounds.Right, titleBounds.Right, $"{stage}: the title ends inside the bar");
            Assert.IsFalse(Overlaps(titleBounds, navigation), $"{stage}: the title never reaches the navigation slot");
            Assert.IsFalse(Overlaps(titleBounds, actions), $"{stage}: the title never reaches the actions slot");
            Assert.IsLessThanOrEqualTo(bounds.Right, subtitleBounds.Right, $"{stage}: the subtitle stays inside the bar");

            if (progress == 0)
            {
                Assert.IsGreaterThanOrEqualTo(titleBounds.Bottom - 0.01f, subtitleBounds.Y,
                    $"{stage}: the expanded subtitle sits under the title");
                Assert.IsLessThan(bounds.Bottom, subtitleBounds.Bottom, $"{stage}: the expanded subtitle is visible");
            }
            else if (progress >= 0.5f)
            {
                Assert.IsGreaterThanOrEqualTo(bounds.Bottom - 0.01f, subtitleBounds.Y,
                    $"{stage}: a half-collapsed bar clips its subtitle out of the viewport");
            }
        }

        Assert.AreEqual(1f, behavior.CollapseFraction, "the narrow bar reaches the compact row");
        ui.Scroll(scrollHost, 0, -400);
        ui.RunUntilIdle();
        Assert.AreEqual(0f, behavior.CollapseFraction);
        Rect restored = UITest.BoundsOf(subtitle);
        Rect restoredBar = UITest.BoundsOf(bar);
        Assert.IsLessThan(restoredBar.Bottom, restored.Bottom, "expanding again brings the subtitle back");
    }

    [TestMethod]
    public void DualTitleAppBarKeepsSlotsSeparateAndSwitchesOneAccessibleTitleAtHalfCollapse()
    {
        foreach (float width in new[] { 240f, 280f })
        foreach (LayoutDirection direction in new[] { LayoutDirection.LeftToRight, LayoutDirection.RightToLeft })
        {
            var behavior = new MaterialAppBarScrollBehavior();
            Node bar = null!;
            Node scrollHost = null!;
            using UITest ui = UITest.Mount(() => Column(
                    bar = MaterialUI.MediumFlexibleAppBarWithTitles(
                        Text("A very long expanded library title").TextStyle(MaterialTypography.HeadlineSmall).AccessibleName("Expanded title"),
                        Text("Library").TextStyle(MaterialTypography.TitleLarge).AccessibleName("Compact title"),
                        navigation: Text("Nav"), actions: Text("Actions"),
                        subtitle: Text("Long descriptive subtitle").AccessibleName("Subtitle"), scrollBehavior: behavior),
                    scrollHost = behavior.Bind(ScrollView(Column(Enumerable.Range(0, 20).Select(i => Text($"Row {i}")).ToArray()).Height(120)))
                ).AlignItems(Align.Stretch).Direction(direction), new Size(width, 300));

            Node expandedTitle = ui.FindByText("A very long expanded library title");
            Node compactTitle = ui.FindByText("Library");
            Node subtitle = ui.FindByText("Long descriptive subtitle");
            Node navigation = ui.FindByText("Nav");
            Node actions = ui.FindByText("Actions");
            Assert.IsNotNull(ui.FindAccessible(SemanticRole.Label, "Expanded title"));
            Assert.IsTrue(HasAccessible(ui, "Subtitle"), "the expanded title group initially exposes its subtitle");
            Assert.IsFalse(HasAccessible(ui, "Compact title"));
            int step = 0;
            foreach (float delta in new[] { 18f, 18f, 18f, 18f })
            {
                ui.Scroll(scrollHost, 0, delta);
                ui.RunUntilIdle();
                step++;
                Assert.AreEqual(step * 0.25f, behavior.CollapseFraction, 0.02f, $"collapse fraction at step {step}");
                Assert.IsTrue(UITest.BoundsOf(bar).Height <= 136.01f);
                Rect compact = UITest.BoundsOf(compactTitle);
                Rect nav = UITest.BoundsOf(navigation);
                Rect action = UITest.BoundsOf(actions);
                Assert.IsFalse(Overlaps(compact, nav) || Overlaps(compact, action), $"compact title overlaps slots at {width}px, {direction}");
                if (step == 3)
                {
                    Rect expanded = UITest.BoundsOf(expandedTitle);
                    Rect subtitleBounds = UITest.BoundsOf(subtitle);
                    Rect lowerViewport = UITest.BoundsOf(ui.FindByTestId("appbar-expanded-title-viewport"));
                    Assert.IsTrue(lowerViewport.Y >= nav.Bottom - 0.01f, "expanded content is clipped to the lower row below navigation/actions");
                    Assert.IsTrue(Overlaps(subtitleBounds, lowerViewport), "subtitle remains in the clipped lower row as title fades");
                    Assert.IsTrue(expanded.Y < lowerViewport.Bottom && expanded.Bottom > lowerViewport.Y,
                        "expanded title remains in its lower row; pixels outside this viewport are clipped");
                    Assert.IsTrue(lowerViewport.Height < subtitleBounds.Height + expanded.Height, "the lower title row clips its shared title/subtitle column");
                }
                Assert.AreEqual(step < 2, HasAccessible(ui, "Expanded title"), "the compact/expanded title semantics switch at 0.5");
                Assert.AreEqual(step < 2, HasAccessible(ui, "Subtitle"), "subtitle semantics follow the expanded title row");
                Assert.AreEqual(step >= 2, HasAccessible(ui, "Compact title"), "only one title remains in the semantic tree");
            }
            Assert.IsTrue(behavior.CollapseFraction >= 0.5f);
            Assert.IsFalse(HasAccessible(ui, "Expanded title"));
            Assert.IsTrue(HasAccessible(ui, "Compact title"));
            Assert.IsNotNull(expandedTitle);
        }
    }

    private static bool Overlaps(Rect a, Rect b) =>
        a.X < b.Right - 0.01f && b.X < a.Right - 0.01f && a.Y < b.Bottom - 0.01f && b.Y < a.Bottom - 0.01f;

    private static bool HasAccessible(UITest ui, string name)
    {
        try { _ = ui.FindAccessible(SemanticRole.Label, name); return true; }
        catch (UITestException) { return false; }
    }

    [TestMethod]
    public void ScrollableSecondaryIndicatorAnimatesItsPositionAndWidthAndHonorsReducedMotion()
    {
        Signal<int> selected = new(0);
        using UITest ui = UITest.Mount(() => MaterialUI.TabRow(() => selected.Value, value => selected.Value = value,
                [new MaterialTab("A"), new MaterialTab("Settings and preferences"), new MaterialTab("Done")],
                MaterialTabKind.Secondary, MaterialTabLayout.Scrollable).Width(700),
            new Size(740, 90));
        Node indicator = ui.FindByTestId("material-tab-indicator");
        Rect start = UITest.BoundsOf(indicator);

        selected.Value = 1;
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(48));
        Rect middle = UITest.BoundsOf(indicator);
        Assert.IsTrue(middle.X > start.X, "indicator begins moving toward the newly selected tab");
        Assert.IsTrue(middle.Width > start.Width, "indicator width is animated with its target tab");

        ui.AdvanceTime(TimeSpan.FromSeconds(1));
        Rect settled = UITest.BoundsOf(indicator);
        Assert.IsTrue(settled.X > middle.X);
        Assert.IsTrue(settled.Width > middle.Width);

        SystemAppearance previousAppearance = ui.Appearance;
        try
        {
            ui.Appearance = new SystemAppearance(false, ReducesMotion: true);
            selected.Value = 2;
            ui.RunUntilIdle();
            Rect reducedMotion = UITest.BoundsOf(indicator);
            Rect done = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Tab, "Done").Node!);
            Assert.AreEqual(done.X, reducedMotion.X, 0.1f);
            Assert.AreEqual(done.Width, reducedMotion.Width, 0.1f);
        }
        finally
        {
            ui.Appearance = previousAppearance;
        }
    }

    [TestMethod]
    public void KeyboardSelectionBringsScrollableTabIntoView()
    {
        Signal<int> selected = new(0);
        using UITest ui = UITest.Mount(() => MaterialUI.TabRow(() => selected.Value, value => selected.Value = value,
                [new MaterialTab("One"), new MaterialTab("Two"), new MaterialTab("Three"), new MaterialTab("Four")],
                MaterialTabKind.Primary, MaterialTabLayout.Scrollable).Width(160),
            new Size(180, 90));
        Node first = ui.FindAccessible(SemanticRole.Tab, "One").Node!;
        Assert.IsTrue(ui.Focus(first));
        Assert.IsTrue(ui.Press(Key.ArrowRight));
        Assert.IsTrue(ui.Press(Key.ArrowRight));
        Assert.IsTrue(ui.Press(Key.ArrowRight));
        Assert.AreEqual(3, selected.Value);
        Assert.IsTrue(first.Parent?.Parent is Fuju.ScrollViewNode scroll && scroll.ScrollOffset.X > 0,
            "arrow selection explicitly reveals the selected item through Scroller.BringIntoView");
    }


    [TestMethod]
    public void TheCentredAppBarsTitleKeepsItsCentreWhateverTheSlotsWeigh()
    {
        foreach (float navigationWidth in new[] { 48f, 120f })
        {
            Node navigation = Stack().Width(navigationWidth).Height(48).TestId("navigation");
            Node actions = Stack().Width(96).Height(48).TestId("actions");
            Node bar = MaterialUI.CenterAlignedSmallAppBar(Text("Title"), navigation, actions).TestId("bar");
            using UITest ui = UITest.Mount(() => Column(bar).Width(600).Theme(MaterialTheme.Light), new Size(600, 140));
            ui.RunUntilIdle();

            Rect bounds = UITest.BoundsOf(bar);
            Rect title = UITest.BoundsOf(ui.FindByText("Title"));
            Assert.AreEqual(bounds.X + (bounds.Width / 2), title.X + (title.Width / 2), 1f,
                $"a title is centred in the bar whatever the navigation slot's {navigationWidth} dp costs");
            Assert.AreEqual(bounds.X + MaterialAppBar.HorizontalPadding, UITest.BoundsOf(navigation).X, 1f,
                "and the navigation slot sits at the bar's own padding");
            Assert.AreEqual(bounds.Right - MaterialAppBar.HorizontalPadding, UITest.BoundsOf(actions).Right, 1f,
                "with the actions at the other end");
        }
    }

    [TestMethod]
    public void TheCentredAppBarMirrorsItsSlotsInRightToLeftLayout()
    {
        Node navigation = Stack().Width(48).Height(48).TestId("navigation");
        Node actions = Stack().Width(96).Height(48).TestId("actions");
        Node bar = MaterialUI.CenterAlignedSmallAppBar(Text("Title"), navigation, actions).TestId("bar");
        using UITest ui = UITest.Mount(
            () => Column(bar.Direction(LayoutDirection.RightToLeft)).Width(600).Theme(MaterialTheme.Light),
            new Size(600, 140));
        ui.RunUntilIdle();

        Rect bounds = UITest.BoundsOf(bar);
        Rect title = UITest.BoundsOf(ui.FindByText("Title"));
        Assert.AreEqual(bounds.X + (bounds.Width / 2), title.X + (title.Width / 2), 1f, "the title stays centred");
        Assert.AreEqual(bounds.Right - MaterialAppBar.HorizontalPadding, UITest.BoundsOf(navigation).Right, 1f,
            "and the navigation slot moves to the mirrored start, on the right");
    }

    [TestMethod]
    public void AnAppBarRowKeepsItsActionsWhileTheyFitAndOverflowsTheRest()
    {
        var clicked = new List<string>();
        MaterialAppBarItem[] Items() =>
        [
            MaterialAppBarItem.Action("One", Glyphs.More, () => clicked.Add("one")),
            MaterialAppBarItem.Action("Two", Glyphs.More, () => clicked.Add("two")),
            MaterialAppBarItem.Action("Three", Glyphs.More, () => clicked.Add("three")),
        ];

        using (UITest ui = UITest.Mount(() => Column(MaterialUI.AppBarRow(Items()).TestId("row")), new Size(400, 80)))
        {
            ui.RunUntilIdle();
            Assert.IsFalse(ui.FindByTestId("app-bar-overflow").IsVisible, "three actions fit a 400 dp row");
            ui.Click(ui.FindAccessible(SemanticRole.Button, "Two").Node!);
            CollectionAssert.AreEqual(new[] { "two" }, clicked);
        }

        clicked.Clear();
        using (UITest ui = UITest.Mount(() => Column(MaterialUI.AppBarRow(Items()).Width(96).TestId("row")), new Size(200, 80)))
        {
            ui.RunUntilIdle();
            Node overflow = ui.FindByTestId("app-bar-overflow");
            Assert.IsTrue(overflow.IsVisible, "a 96 dp row keeps one action and gathers the rest");
            ui.Click(overflow);
            ui.RunAnimations();
            Node entry = ui.FindAccessible(SemanticRole.MenuItem, "Three").Node!;
            ui.Click(entry);
            ui.RunAnimations();
            CollectionAssert.AreEqual(new[] { "three" }, clicked, "the overflow menu offers the action the row could not show");
        }
    }

    [TestMethod]
    public void AnAppBarRowAndColumnHonourTheirItemLimit()
    {
        MaterialAppBarItem[] Items() =>
        [
            MaterialAppBarItem.Action("One", Glyphs.More, static () => { }),
            MaterialAppBarItem.Action("Two", Glyphs.More, static () => { }),
            MaterialAppBarItem.Action("Three", Glyphs.More, static () => { }),
        ];

        using (UITest ui = UITest.Mount(
            () => Column(MaterialUI.AppBarRow(Items(), maxItems: 2).Width(400).TestId("row")), new Size(400, 80)))
        {
            ui.RunUntilIdle();
            Assert.IsTrue(ui.FindByTestId("app-bar-overflow").IsVisible,
                "a limit of two keeps one action and gives the other place to the indicator");
        }

        using (UITest ui = UITest.Mount(
            () => Column(MaterialUI.AppBarColumn(Items(), maxItems: 2).TestId("column")), new Size(200, 400)))
        {
            ui.RunUntilIdle();
            Rect column = UITest.BoundsOf(ui.FindByTestId("column"));
            Assert.AreEqual(MaterialAppBarRow.ItemSize, column.Width, 0.5f, "a column is one item wide");
            Assert.IsGreaterThan(MaterialAppBarRow.ItemSize, column.Height, "and grows down the axis");
        }
    }
}
