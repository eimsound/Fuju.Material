using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialFloatingToolbarTests
{
    [TestCleanup]
    public void Cleanup() => AppTheme.ReducesMotion = null;

    [TestMethod]
    public void FabMenuTogglesDismissesWithEscapeAndKeepsActionsIndependent()
    {
        bool expanded = false;
        int first = 0, second = 0;
        MaterialFabMenuNode menu = MaterialFabMenu.Create(() => expanded, value => expanded = value,
            "More", Glyphs.Add, Glyphs.Close,
            MaterialFabMenu.Item("New file", Glyphs.Add, () => first++),
            MaterialFabMenu.Item("Upload", Glyphs.Add, () => second++));
        using var ui = UITest.Mount(() => Column(menu), new Size(280, 320));
        Assert.AreEqual(SemanticRole.Button, ui.FindAccessible(SemanticRole.Button, "More").Role);
        ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.Button, "More"), SemanticAction.Click);
        Assert.IsTrue(expanded);
        ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.Button, "Upload"), SemanticAction.Click);
        Assert.AreEqual(1, second);
        Assert.AreEqual(0, first);
        Assert.IsFalse(expanded, "selecting an action collapses the menu");
        Assert.AreSame(menu.Toggle, menu.Toggle.WindowHost?.FocusedNode, "selection returns keyboard focus to the toggle");
        ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.Button, "More"), SemanticAction.Click);
        Assert.IsTrue(expanded);
        menu.Toggle.Focus();
        Assert.IsTrue(ui.Press(Key.Escape));
        Assert.IsFalse(expanded);
        Assert.AreSame(menu.Toggle, menu.Toggle.WindowHost?.FocusedNode, "Escape returns focus to the toggle");
    }

    [TestMethod]
    public void FabMenuProgressesInHeightAndExitsOutsideFocusTraversal()
    {
        bool expanded = false;
        MaterialFabMenuNode menu = MaterialFabMenu.Create(() => expanded, value => expanded = value,
            "More", Glyphs.Add, Glyphs.Close,
            MaterialFabMenu.Item("One", Glyphs.Add, static () => { }),
            MaterialFabMenu.Item("Two", Glyphs.Add, static () => { }));
        using var ui = UITest.Mount(() => Column(menu), new Size(260, 300));
        Image collapsed = ui.Capture();
        ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.Button, "More"), SemanticAction.Click);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(50));
        Image midpoint = ui.Capture();
        Assert.IsGreaterThan(0, menu.ExpansionProgress);
        Assert.IsLessThan(1, menu.ExpansionProgress, "the midpoint frame remains between collapsed and expanded");
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Button, "One").Bounds.Height > 0);
        Assert.IsGreaterThan(0, ImageComparison.Compare(collapsed, midpoint, 0).DifferentPixels);
        float midpointHeight = menu.Bounds.Height;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        Image settled = ui.Capture();
        Assert.AreEqual(1, menu.ExpansionProgress, .001f);
        Assert.IsGreaterThan(midpointHeight, menu.Bounds.Height,
            $"the settled layout expands beyond its midpoint height; progress={menu.ExpansionProgress}, showChildren={menu.Children[0].Children.Length}, contentHeight={menu.Children[0].Children[0].Bounds.Height}, midpoint={midpointHeight}, settled={menu.Bounds.Height}");
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Button, "Two").Bounds.Height > 0);
        Assert.IsGreaterThan(0, ImageComparison.Compare(midpoint, settled, 0).DifferentPixels);

        Image expandedFrame = ui.Capture();
        float expandedHeight = menu.Bounds.Height;
        Assert.AreEqual(1, menu.ExpansionProgress);
        Assert.IsFalse(menu.Toggle.WindowHost!.Clock.ReducesMotion, "the same window is animating menu entry");
        Assert.IsTrue(menu.WindowHost!.IsShowing, "the same host remains attached while closing");
        menu.SetExpanded(false);
        Assert.IsFalse(menu.IsExpanded, "the close request changes controlled state synchronously");
        Assert.Throws<UITestException>(() => ui.FindAccessible(SemanticRole.Button, "One"));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(50));
        Image exitMidpoint = ui.Capture();
        Assert.IsGreaterThan(0, menu.ExpansionProgress,
            $"exit frame should be progressive; reduceMotion={menu.Toggle.WindowHost!.Clock.ReducesMotion}, expanded={menu.IsExpanded}, " +
            $"hostShowing={menu.WindowHost.IsShowing}, clockNow={menu.Toggle.WindowHost.Clock.Now}, " +
            $"runningAnimations={menu.Toggle.WindowHost.Clock.RunningCount}");
        Assert.IsLessThan(1, menu.ExpansionProgress);
        Assert.IsLessThan(expandedHeight, menu.Bounds.Height, "exit reduces the menu layout height before settling");
        Assert.IsGreaterThan(0, ImageComparison.Compare(expandedFrame, exitMidpoint, 0).DifferentPixels);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        Assert.AreEqual(0, menu.ExpansionProgress, .001f);
    }

    [TestMethod]
    public void FabMenuScrollsAllActionsIntoReachAtCompactWindowHeights()
    {
        AppTheme.ReducesMotion = true;
        foreach (float windowHeight in new[] { 180f, 240f })
        {
            bool expanded = true;
            int lastActionCalls = 0;
            MaterialFabMenuNode menu = MaterialFabMenu.Create(() => expanded, value => expanded = value,
                "More", Glyphs.Add, Glyphs.Close,
                MaterialFabMenu.Item("Action 1", Glyphs.Add, static () => { }),
                MaterialFabMenu.Item("Action 2", Glyphs.Add, static () => { }),
                MaterialFabMenu.Item("Action 3", Glyphs.Add, static () => { }),
                MaterialFabMenu.Item("Action 4", Glyphs.Add, static () => { }),
                MaterialFabMenu.Item("Action 5", Glyphs.Add, static () => { }),
                MaterialFabMenu.Item("Action 6", Glyphs.Add, () => lastActionCalls++));
            using var ui = UITest.Mount(() => Column(menu), new Size(300, windowHeight));
            Node last = ui.FindAccessible(SemanticRole.Button, "Action 6").Node!;
            ScrollViewNode scroll = (ScrollViewNode)menu.Children[0].Children[0];
            Assert.AreEqual(windowHeight - 112, scroll.Bounds.Height, 1,
                "the viewport reserves the toggle, its spacing, and the menu's outer padding");
            Assert.IsGreaterThan(scroll.Bounds.Bottom, last.Bounds.Bottom,
                "the final action begins outside the compact viewport before scrolling");

            ui.Scroll(scroll, 0, 400);
            ui.RunUntilIdle();
            Assert.IsGreaterThan(0, scroll.ScrollOffset.Y, "wheel input advances the menu scroll offset");
            float visibleY = last.Bounds.Y - scroll.ScrollOffset.Y;
            Assert.IsTrue(visibleY < scroll.Bounds.Bottom && visibleY + last.Bounds.Height > scroll.Bounds.Y,
                $"scrolling brings the final action into the visible viewport; offset={scroll.ScrollOffset.Y}, visibleY={visibleY:0}, viewport={scroll.Bounds.Y:0}..{scroll.Bounds.Bottom:0}");
            ui.Click(last);
            Assert.AreEqual(1, lastActionCalls, "the final action remains pointer selectable after scrolling");
            Assert.IsFalse(menu.IsExpanded);
            Assert.AreSame(menu.Toggle, menu.Toggle.WindowHost?.FocusedNode);
        }
    }

    [TestMethod]
    public void FabMenuTabTraversalScrollsTrailingActionIntoView()
    {
        AppTheme.ReducesMotion = true;
        bool expanded = true;
        int lastActionCalls = 0;
        MaterialFabMenuNode menu = MaterialFabMenu.Create(() => expanded, value => expanded = value,
            "More", Glyphs.Add, Glyphs.Close,
            MaterialFabMenu.Item("Action 1", Glyphs.Add, static () => { }),
            MaterialFabMenu.Item("Action 2", Glyphs.Add, static () => { }),
            MaterialFabMenu.Item("Action 3", Glyphs.Add, static () => { }),
            MaterialFabMenu.Item("Action 4", Glyphs.Add, static () => { }),
            MaterialFabMenu.Item("Action 5", Glyphs.Add, static () => { }),
            MaterialFabMenu.Item("Action 6", Glyphs.Add, () => lastActionCalls++));
        using var ui = UITest.Mount(() => Column(menu), new Size(300, 180));
        Node last = ui.FindAccessible(SemanticRole.Button, "Action 6").Node!;
        ScrollViewNode scroll = (ScrollViewNode)menu.Children[0].Children[0];
        menu.Toggle.Focus();
        Assert.IsTrue(ui.Press(Key.ArrowDown), "ArrowDown moves from the FAB toggle into the first menu action");
        for (int i = 0; i < 5; i++)
            Assert.IsTrue(ui.Press(Key.Tab), $"Tab advances through menu action {i + 2}");
        Assert.IsTrue(last.IsFocused, "the final action remains reachable by keyboard");
        float visibleY = last.Bounds.Y - scroll.ScrollOffset.Y;
        Assert.IsTrue(visibleY < scroll.Bounds.Bottom && visibleY + last.Bounds.Height > scroll.Bounds.Y,
            "focus traversal scrolls the final action into the viewport");
        Assert.IsTrue(ui.Press(Key.Space));
        Assert.AreEqual(1, lastActionCalls);
        Assert.IsFalse(menu.IsExpanded);
        Assert.AreSame(menu.Toggle, menu.Toggle.WindowHost?.FocusedNode);
    }

    [TestMethod]
    public void FabMenuSnapsUnderReducedMotionAndOutsideFocusDismissalKeepsTargetActivation()
    {
        AppTheme.ReducesMotion = true;
        bool expanded = false;
        int outsideCalls = 0;
        MaterialFabMenuNode menu = MaterialFabMenu.Create(() => expanded, value => expanded = value,
            "More", Glyphs.Add, Glyphs.Close,
            MaterialFabMenu.Item("Action", Glyphs.Add, static () => { }));
        Node outside = Text("Outside").Clickable(() => outsideCalls++).Role(SemanticRole.Button).AccessibleName("Outside");
        using var ui = UITest.Mount(() => Column(menu, outside), new Size(240, 260));
        menu.Toggle.Focus();
        menu.SetExpanded(true);
        menu.Toggle.Focus();
        Assert.AreEqual(1, menu.ExpansionProgress, .001f, "reduced motion snaps the progressive height");
        Assert.IsTrue(expanded);
        ui.Click(outside);
        Assert.AreEqual(1, outsideCalls, "light dismissal must not consume the outside control's activation");
        Assert.IsFalse(expanded);
    }

    [TestMethod]
    public void FabMenuTracksExternalReactiveStateWithoutCallbacksAndKeepsFocusBehavior()
    {
        var expanded = new Signal<bool>(false);
        int callbacks = 0, actions = 0;
        MaterialFabMenuNode menu = MaterialFabMenu.Create(() => expanded.Value, value => { callbacks++; expanded.Value = value; },
            "More", Glyphs.Add, Glyphs.Close,
            MaterialFabMenu.Item("Action", Glyphs.Add, () => actions++));
        using var ui = UITest.Mount(() => Column(menu), new Size(260, 280));

        expanded.Value = true;
        ui.RunUntilIdle();
        Assert.IsTrue(menu.IsExpanded);
        Assert.AreEqual(0, callbacks, "external changes do not echo through the change callback");
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Button, "Action").Bounds.Height > 0);
        menu.Toggle.Focus();

        expanded.Value = false;
        ui.RunUntilIdle();
        Assert.IsFalse(menu.IsExpanded);
        Assert.AreEqual(0, callbacks);
        Assert.AreSame(menu.Toggle, menu.Toggle.WindowHost?.FocusedNode, "external close preserves toggle focus");
        Assert.Throws<UITestException>(() => ui.FindAccessible(SemanticRole.Button, "Action"));

        ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.Button, "More"), SemanticAction.Click);
        ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.Button, "Action"), SemanticAction.Click);
        Assert.AreEqual(1, actions);
        Assert.AreEqual(2, callbacks, "the local open and selection close each notify once");
    }

    [TestMethod]
    public void FloatingAndWithFabToolbarsPreserveAccessibleActionSlots()
    {
        int calls = 0;
        Node action = MaterialIconButton.Standard("Undo", Glyphs.Add, () => calls++);
        Node floating = MaterialFloatingToolbar.Horizontal(action);
        using (var ui = UITest.Mount(() => Column(floating), new Size(260, 100)))
        {
            Assert.AreEqual(SemanticRole.Button, ui.FindAccessible(SemanticRole.Button, "Undo").Role);
            Assert.IsGreaterThanOrEqualTo(64, floating.Bounds.Height);
            ui.Click(ui.FindAccessible(SemanticRole.Button, "Undo").Node!);
            Assert.AreEqual(1, calls);
        }
        Node dockedAction = MaterialIconButton.Standard("Undo", Glyphs.Add, static () => { });
        Node withFab = MaterialFloatingToolbar.HorizontalWithFab(MaterialFab.Standard("Create", Glyphs.Add, static () => { }), dockedAction);
        using var dockedUi = UITest.Mount(() => Column(withFab), new Size(300, 120));
        Assert.IsGreaterThan(0, withFab.Bounds.Width);
        Assert.AreEqual(2, withFab.Children.Length, "WithFab keeps the toolbar surface and FAB as independent siblings");
        Assert.AreNotSame(withFab.Children[0], withFab.Children[1]);
        Assert.IsGreaterThan(0, withFab.Children[1].Bounds.X - withFab.Children[0].Bounds.Right,
            "the attached FAB sits outside the toolbar surface with a gap");
    }

    [TestMethod]
    public void ControlledToolbarTracksExternalStateAndBindsDesktopScrollHost()
    {
        var expanded = new Signal<bool>(false);
        int changeCallbacks = 0, actionCalls = 0;
        MaterialFloatingToolbarNode toolbar = MaterialFloatingToolbar.Create(() => expanded.Value,
            value => { changeCallbacks++; expanded.Value = value; }, "Toolbar actions", Glyphs.Add, Glyphs.Close,
            vertical: false, vibrant: false,
            afterSelection => MaterialIconButton.Standard("Undo", Glyphs.Add, () => { actionCalls++; afterSelection(); }));
        ScrollViewNode scrollHost = ScrollView(Column(Enumerable.Range(0, 16)
            .Select(i => (Node)Text($"Document line {i}")).ToArray()), ScrollAxes.Vertical);
        toolbar.BindScrollHost(scrollHost);
        using var ui = UITest.Mount(() => Row(Text("Editor").Width(110), toolbar, scrollHost.Width(220).Height(160)).Gap(8), new Size(500, 180));

        expanded.Value = true;
        ui.RunUntilIdle();
        Assert.IsTrue(toolbar.IsExpanded);
        Assert.AreEqual(0, changeCallbacks);
        Assert.AreEqual(SemanticRole.Toolbar, ui.FindAccessible(SemanticRole.Toolbar, "Toolbar").Role);
        ui.Scroll(scrollHost, 0, 48);
        Assert.IsFalse(toolbar.IsExpanded, "scrolling content forward collapses the toolbar");
        Assert.AreEqual(1, changeCallbacks);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        Assert.IsGreaterThan(0, scrollHost.ScrollOffset.Y, "the unhandled scroll event still scrolls its host");
        ui.Scroll(scrollHost, 0, -48);
        Assert.IsTrue(toolbar.IsExpanded, "scrolling content back reveals the toolbar");
        Assert.AreEqual(2, changeCallbacks);
        ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.Button, "Undo"), SemanticAction.Click);
        Assert.AreEqual(1, actionCalls, "externally opened toolbar actions remain independently operable");
        Assert.IsFalse(toolbar.IsExpanded);
        Assert.AreEqual(3, changeCallbacks);
    }

    [TestMethod]
    public void ControlledToolbarKeepsToggleAndDismissesSlotsFromSemantics()
    {
        bool expanded = false;
        int calls = 0;
        MaterialFloatingToolbarNode toolbar = MaterialFloatingToolbar.Create(() => expanded, value => expanded = value,
            "Toolbar actions", Glyphs.Add, Glyphs.Close, vertical: false, vibrant: true,
            afterSelection => MaterialIconButton.Standard("Cut", Glyphs.Add, () => { calls++; afterSelection(); }));
        using var ui = UITest.Mount(() => Column(Text("Document content"), toolbar).Gap(12), new Size(480, 180));
        Image collapsed = ui.Capture();
        Assert.Throws<UITestException>(() => ui.FindAccessible(SemanticRole.Button, "Cut"));
        ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.Button, "Toolbar actions"), SemanticAction.Click);
        Assert.IsTrue(expanded);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        Image midpoint = ui.Capture();
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Button, "Cut").Bounds.Width > 0);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(400));
        Assert.IsGreaterThan(0, ImageComparison.Compare(collapsed, midpoint, 0).DifferentPixels);
        ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.Button, "Cut"), SemanticAction.Click);
        Assert.AreEqual(1, calls);
        Assert.IsFalse(expanded);
        Assert.Throws<UITestException>(() => ui.FindAccessible(SemanticRole.Button, "Cut"));
    }

    [TestMethod]
    public void ControlledBindingsFollowStateAfterShowRemovesAndRebuildsControls()
    {
        var visible = new Signal<bool>(true);
        var menuExpanded = new Signal<bool>(false);
        var toolbarExpanded = new Signal<bool>(false);
        MaterialFabMenuNode? menu = null;
        MaterialFloatingToolbarNode? toolbar = null;
        Node content = Column(
            Show(() => visible.Value, () => menu = MaterialFabMenu.Create(
                () => menuExpanded.Value, value => menuExpanded.Value = value,
                "Menu", Glyphs.Add, Glyphs.Close, MaterialFabMenu.Item("Menu action", Glyphs.Add, static () => { }))),
            Show(() => visible.Value, () => toolbar = MaterialFloatingToolbar.Create(
                () => toolbarExpanded.Value, value => toolbarExpanded.Value = value,
                "Toolbar", Glyphs.Add, Glyphs.Close, vertical: false, vibrant: false,
                after => MaterialIconButton.Standard("Toolbar action", Glyphs.Add, after))));
        using var ui = UITest.Mount(() => content, new Size(360, 280));

        Assert.IsNotNull(menu);
        Assert.IsNotNull(toolbar);
        visible.Value = false;
        ui.RunUntilIdle();
        menuExpanded.Value = true;
        toolbarExpanded.Value = true;
        ui.RunUntilIdle();
        visible.Value = true;
        ui.RunUntilIdle();

        Assert.IsTrue(menu!.IsExpanded, "the rebuilt FAB menu reads the latest controlled value");
        Assert.IsTrue(toolbar!.IsExpanded, "the rebuilt toolbar reads the latest controlled value");
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Button, "Menu action").Bounds.Height > 0);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Button, "Toolbar action").Bounds.Width > 0);

        menuExpanded.Value = false;
        toolbarExpanded.Value = false;
        ui.RunUntilIdle();
        Assert.IsFalse(menu.IsExpanded, "the rebuilt FAB menu remains subscribed to external state");
        Assert.IsFalse(toolbar.IsExpanded, "the rebuilt toolbar remains subscribed to external state");
        Assert.Throws<UITestException>(() => ui.FindAccessible(SemanticRole.Button, "Menu action"));
        Assert.Throws<UITestException>(() => ui.FindAccessible(SemanticRole.Button, "Toolbar action"));
    }

    [TestMethod]
    public void VerticalToolbarMirrorsAndStacksItsFixedSlotsInRtl()
    {
        bool expanded = true;
        Node toolbar = MaterialFloatingToolbar.Create(() => expanded, value => expanded = value,
            "More", Glyphs.Add, Glyphs.Close, vertical: true, vibrant: false,
            after => MaterialIconButton.Standard("First", Glyphs.Add, after),
            after => MaterialIconButton.Standard("Second", Glyphs.Add, after))
            .Direction(LayoutDirection.RightToLeft);
        using var ui = UITest.Mount(() => Row(Text("Canvas"), toolbar).Gap(20), new Size(320, 360));
        Node first = ui.FindAccessible(SemanticRole.Button, "First").Node!;
        Node second = ui.FindAccessible(SemanticRole.Button, "Second").Node!;
        Node toggle = ui.FindAccessible(SemanticRole.Button, "More").Node!;
        Assert.IsTrue(first.Bounds.Y < second.Bounds.Y && second.Bounds.Y < toggle.Bounds.Y,
            "vertical toolbar action slots stack above the toggle");
        Assert.AreEqual(first.Bounds.X, second.Bounds.X, .5f, "fixed-size slots share the RTL centerline");
        Assert.IsTrue(first.Bounds.X > 0, "RTL toolbar remains laid out inside the desktop content bounds");
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Toolbar, "Toolbar").Bounds.Width > 0);
    }

    [TestMethod]
    public void FabMenuAndWithFabToolbarFitNarrowRtlHost()
    {
        bool expanded = true;
        MaterialFabMenuNode menu = MaterialFabMenu.Create(() => expanded, value => expanded = value,
            "More", Glyphs.Add, Glyphs.Close,
            MaterialFabMenu.Item("Archive", Glyphs.Add, static () => { }));
        using (var ui = UITest.Mount(() => Row(menu).Direction(LayoutDirection.RightToLeft), new Size(180, 240)))
        {
            Node item = ui.FindAccessible(SemanticRole.Button, "Archive").Node!;
            Assert.IsGreaterThanOrEqualTo(0, item.Bounds.X);
            Assert.IsLessThanOrEqualTo(180, item.Bounds.Right);
            Assert.IsGreaterThanOrEqualTo(0, menu.Toggle.Bounds.X);
            Assert.IsLessThanOrEqualTo(180, menu.Toggle.Bounds.Right);
            Assert.IsTrue(item.Bounds.Y < menu.Toggle.Bounds.Y, "menu actions remain above the toggle in RTL");
        }

        Node withFab = MaterialFloatingToolbar.HorizontalWithFab(
                MaterialFab.Standard("Create", Glyphs.Add, static () => { }),
                MaterialIconButton.Standard("Undo", Glyphs.Add, static () => { }));
        using var toolbarUi = UITest.Mount(() => Row(Text("Canvas"), withFab).Gap(8)
            .Direction(LayoutDirection.RightToLeft), new Size(180, 100));
        Node surface = withFab.Children[0];
        Node fab = withFab.Children[1];
        Assert.IsTrue(fab.Bounds.X < surface.Bounds.X,
            "the separate FAB follows the toolbar toward the RTL trailing side");
        Assert.IsLessThanOrEqualTo(180, withFab.Bounds.Right);
        Assert.IsGreaterThan(0, toolbarUi.FindAccessible(SemanticRole.Button, "Undo").Bounds.Width);
    }

    [TestMethod]
    public void HorizontalToolbarKeepsActionOrderAndFitsBesideDesktopContent()
    {
        bool expanded = true;
        MaterialFloatingToolbarNode toolbar = MaterialFloatingToolbar.Create(() => expanded, value => expanded = value,
            "More", Glyphs.Add, Glyphs.Close, vertical: false, vibrant: false,
            after => MaterialIconButton.Standard("Back", Glyphs.Add, after),
            after => MaterialIconButton.Standard("Forward", Glyphs.Add, after));
        using var ui = UITest.Mount(() => Row(Text("Wide editor canvas"), toolbar).Gap(16), new Size(680, 120));
        Node back = ui.FindAccessible(SemanticRole.Button, "Back").Node!;
        Node forward = ui.FindAccessible(SemanticRole.Button, "Forward").Node!;
        Node toggle = ui.FindAccessible(SemanticRole.Button, "More").Node!;
        Assert.IsTrue(back.Bounds.X < forward.Bounds.X && forward.Bounds.Right < toggle.Bounds.X,
            "horizontal fixed action slots precede the separate FAB in LTR");
        Assert.IsLessThanOrEqualTo(680, toolbar.Bounds.Right);
        Assert.IsGreaterThanOrEqualTo(64, ui.FindAccessible(SemanticRole.Toolbar, "Toolbar").Bounds.Height);
    }
}
