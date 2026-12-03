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
                MaterialAppBar.Small(Text("Inbox"), Text("Navigation"), Text("Actions"), Text("Inline search")),
                MaterialAppBar.MediumFlexible(Text("Library"), subtitle: Text("Your collection"), scrollBehavior: behavior, accessibleName: "Medium bar"),
                MaterialAppBar.LargeFlexible(Text("Explore"), subtitle: Text("Browse topics"), accessibleName: "Large bar"),
                MaterialAppBar.Search(Text("Search field")))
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
        using UITest ui = UITest.Mount(() => MaterialTabRow.Create(() => selected.Value, value => selected.Value = value,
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
        using UITest ui = UITest.Mount(() => MaterialTabRow.Create(() => selected, value => selected = value,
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
                bar = MaterialAppBar.MediumFlexible(Text("Library"), subtitle: Text("Your collection"), scrollBehavior: behavior),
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
    public void ScrollableSecondaryIndicatorAnimatesItsPositionAndWidthAndHonorsReducedMotion()
    {
        Signal<int> selected = new(0);
        using UITest ui = UITest.Mount(() => MaterialTabRow.Create(() => selected.Value, value => selected.Value = value,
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
        using UITest ui = UITest.Mount(() => MaterialTabRow.Create(() => selected.Value, value => selected.Value = value,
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

}
