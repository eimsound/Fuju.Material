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
        MaterialFabMenuNode menu = MaterialUI.FabMenu(() => expanded, value => expanded = value,
            "More", Glyphs.Add, Glyphs.Close,
            MaterialUI.FabMenuItem("New file", Glyphs.Add, () => first++),
            MaterialUI.FabMenuItem("Upload", Glyphs.Add, () => second++));
        using var ui = UITest.Mount(() => Column(menu), new Size(280, 320));
        Assert.AreEqual(SemanticRole.Button, ui.FindAccessible(SemanticRole.Button, "More").Role);
        ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.Button, "More"), SemanticAction.Click);
        Assert.IsTrue(expanded);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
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
    public void FabMenuItemsComeNearestFirstGrowingFromTheirEndEdgeAndLeaveFurthestFirst()
    {
        bool expanded = false;
        MaterialFabMenuNode menu = MaterialUI.FabMenu(() => expanded, value => expanded = value,
            "More", Glyphs.Add, Glyphs.Close,
            MaterialUI.FabMenuItem("One", Glyphs.Add, static () => { }),
            MaterialUI.FabMenuItem("Two", Glyphs.Add, static () => { }),
            MaterialUI.FabMenuItem("Three", Glyphs.Add, static () => { }));
        using var ui = UITest.Mount(() => Column(menu), new Size(260, 400));
        bool Has(string name)
        {
            try { return ui.FindAccessible(SemanticRole.Button, name).Node is not null; }
            catch (UITestException) { return false; }
        }

        Assert.AreEqual(72, menu.Bounds.Height, 0.01f, "collapsed, the menu is its toggle and the 16 px under it");
        Assert.AreEqual(0, menu.Children[0].Children.Length, "no item exists while the menu is collapsed");
        ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.Button, "More"), SemanticAction.Click);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(48));
        Assert.IsTrue(menu.ExpansionProgress > 0 && menu.ExpansionProgress < 1, "the toggle is between its two states");

        int frames = 0;
        while (!Has("Three") && frames++ < 30)
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Assert.IsTrue(Has("Three"), "the item nearest the toggle comes first");
        Assert.IsFalse(Has("One"), "the furthest item has not come yet");
        // Three items of 56 px, two 4 px gaps, and the 8 + 56 + 16 px the toggle takes under them.
        Assert.AreEqual(256, menu.Bounds.Height, 0.01f, "the menu takes its whole height as soon as one item shows");
        Node three = ui.FindAccessible(SemanticRole.Button, "Three").Node!;
        Rect growing = UITest.BoundsOf(three);
        Rect toggle = UITest.BoundsOf(menu.Toggle);
        Assert.AreEqual(toggle.Right, growing.Right, 0.51f, "the item grows from its end edge, above the toggle's");
        Assert.AreEqual(56, growing.Height, 0.01f);
        float early = growing.Width;
        Assert.IsTrue(three.Parent!.GroupOpacity > 0 && three.Parent.GroupOpacity < 1, "the item is fading in");

        ui.AdvanceTime(TimeSpan.FromMilliseconds(1000));
        Assert.AreEqual(1, menu.ExpansionProgress, .001f);
        Assert.IsTrue(Has("One") && Has("Two") && Has("Three"));
        Rect settled = UITest.BoundsOf(three);
        toggle = UITest.BoundsOf(menu.Toggle);
        Assert.IsGreaterThan(early, settled.Width, "the item was narrower while it grew");
        Assert.AreEqual(toggle.Right, settled.Right, 0.51f);
        Assert.AreEqual(1, three.Parent!.GroupOpacity, 0.001f);
        Assert.AreEqual(256, menu.Bounds.Height, 0.01f);
        Assert.AreEqual(toggle.Y - 8, settled.Bottom, 0.51f, "the last item ends 8 px above the toggle");
        foreach (ShadowPrimitive shadow in ui.Scene.Shadows)
            Assert.IsGreaterThanOrEqualTo(toggle.Y - 1, shadow.ShapeBounds.Y, "only the toggle casts a shadow; the items above it cast none");

        menu.SetExpanded(false);
        Assert.IsFalse(menu.IsExpanded, "the close request changes controlled state synchronously");
        frames = 0;
        while (Has("One") && frames++ < 30)
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Assert.IsFalse(Has("One"), "the furthest item leaves first");
        Assert.IsTrue(Has("Three"), "the nearest item is still there");
        Assert.AreEqual(256, menu.Bounds.Height, 0.01f, "the menu keeps its height while an item still shows");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(1000));
        Assert.AreEqual(0, menu.ExpansionProgress, .001f);
        Assert.IsFalse(Has("Three"));
        Assert.AreEqual(0, menu.Children[0].Children.Length, "the items are gone once the last has faded");
        Assert.AreEqual(72, menu.Bounds.Height, 0.01f);
    }

    [TestMethod]
    public void FabMenuKeepsFocusOnTheFirstItemTakenWhileTheItemsAreStillComing()
    {
        bool expanded = false;
        MaterialFabMenuNode menu = MaterialUI.FabMenu(() => expanded, value => expanded = value,
            "More", Glyphs.Add, Glyphs.Close,
            MaterialUI.FabMenuItem("One", Glyphs.Add, static () => { }),
            MaterialUI.FabMenuItem("Two", Glyphs.Add, static () => { }),
            MaterialUI.FabMenuItem("Three", Glyphs.Add, static () => { }));
        using var ui = UITest.Mount(() => Column(menu), new Size(260, 400));
        menu.Toggle.Focus();
        Assert.IsTrue(ui.Press(Key.Enter));
        Assert.IsTrue(expanded);
        Assert.IsTrue(ui.Press(Key.ArrowDown), "ArrowDown goes to the first item although it has not come yet");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(1000));
        Assert.IsTrue(expanded, "the menu stays open");
        Node first = ui.FindAccessible(SemanticRole.Button, "One").Node!;
        Assert.AreSame(first, menu.WindowHost?.FocusedNode, "focus stays on the first item through its arrival");
    }

    [TestMethod]
    public void FabMenuGrowsAnItemOfTheCallersOwnFromItsEndEdgeToo()
    {
        bool expanded = false;
        Node own = null!;
        MaterialFabMenuNode menu = MaterialUI.FabMenu(() => expanded, value => expanded = value,
            "More", Glyphs.Add, Glyphs.Close,
            after => own = Text("An item of the caller's own").Width(180).Height(40).Clickable(after).Role(SemanticRole.Button)
                .AccessibleName("Own"),
            MaterialUI.FabMenuItem("Two", Glyphs.Add, static () => { }),
            MaterialUI.FabMenuItem("Three", Glyphs.Add, static () => { }));
        using var ui = UITest.Mount(() => Column(menu), new Size(320, 400));
        menu.SetExpanded(true);
        int frames = 0;
        while (own.Parent is not { GroupOpacity: > 0 } && frames++ < 40)
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Node slot = own.Parent!;
        Assert.IsTrue(slot.GroupOpacity > 0 && slot.GroupOpacity < 1, "the item is fading in");
        Assert.IsLessThan(180, slot.Bounds.Width, "its slot is still narrower than the item");
        Assert.AreEqual(180, own.Bounds.Width, 0.01f, "the item keeps its own width");
        Assert.AreEqual(slot.Bounds.Width, own.Bounds.Right, 1.01f, "and is held against the slot's end edge");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(1000));
        Assert.AreEqual(180, slot.Bounds.Width, 0.51f);
        Assert.AreEqual(0, own.Bounds.X, 0.51f);
        Assert.AreEqual(1, slot.GroupOpacity, 0.001f);
    }

    [TestMethod]
    public void FabMenuScrollsAllActionsIntoReachAtCompactWindowHeights()
    {
        AppTheme.ReducesMotion = true;
        foreach (float windowHeight in new[] { 180f, 240f })
        {
            bool expanded = true;
            int lastActionCalls = 0;
            MaterialFabMenuNode menu = MaterialUI.FabMenu(() => expanded, value => expanded = value,
                "More", Glyphs.Add, Glyphs.Close,
                MaterialUI.FabMenuItem("Action 1", Glyphs.Add, static () => { }),
                MaterialUI.FabMenuItem("Action 2", Glyphs.Add, static () => { }),
                MaterialUI.FabMenuItem("Action 3", Glyphs.Add, static () => { }),
                MaterialUI.FabMenuItem("Action 4", Glyphs.Add, static () => { }),
                MaterialUI.FabMenuItem("Action 5", Glyphs.Add, static () => { }),
                MaterialUI.FabMenuItem("Action 6", Glyphs.Add, () => lastActionCalls++));
            using var ui = UITest.Mount(() => Column(menu), new Size(300, windowHeight));
            Node last = ui.FindAccessible(SemanticRole.Button, "Action 6").Node!;
            ScrollViewNode scroll = (ScrollViewNode)menu.Children[0].Children[0];
            Node slot = last.Parent!;
            Assert.AreEqual(windowHeight - 32, scroll.Bounds.Height, 1,
                "the viewport is the window less 16 px at each end; the toggle lies over its lower part");
            Assert.IsGreaterThan(scroll.Bounds.Bottom, slot.Bounds.Bottom,
                "the final action begins outside the compact viewport before scrolling");

            ui.Scroll(scroll, 0, 400);
            ui.RunUntilIdle();
            Assert.IsGreaterThan(0, scroll.ScrollOffset.Y, "wheel input advances the menu scroll offset");
            float visibleY = slot.Bounds.Y - scroll.ScrollOffset.Y;
            Assert.IsLessThanOrEqualTo(scroll.Bounds.Height - 80 + 0.5f, visibleY + slot.Bounds.Height,
                "the room under the items lets the final action scroll clear of the toggle");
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
        MaterialFabMenuNode menu = MaterialUI.FabMenu(() => expanded, value => expanded = value,
            "More", Glyphs.Add, Glyphs.Close,
            MaterialUI.FabMenuItem("Action 1", Glyphs.Add, static () => { }),
            MaterialUI.FabMenuItem("Action 2", Glyphs.Add, static () => { }),
            MaterialUI.FabMenuItem("Action 3", Glyphs.Add, static () => { }),
            MaterialUI.FabMenuItem("Action 4", Glyphs.Add, static () => { }),
            MaterialUI.FabMenuItem("Action 5", Glyphs.Add, static () => { }),
            MaterialUI.FabMenuItem("Action 6", Glyphs.Add, () => lastActionCalls++));
        using var ui = UITest.Mount(() => Column(menu), new Size(300, 180));
        Node last = ui.FindAccessible(SemanticRole.Button, "Action 6").Node!;
        ScrollViewNode scroll = (ScrollViewNode)menu.Children[0].Children[0];
        menu.Toggle.Focus();
        Assert.IsTrue(ui.Press(Key.ArrowDown), "ArrowDown moves from the FAB toggle into the first menu action");
        for (int i = 0; i < 5; i++)
            Assert.IsTrue(ui.Press(Key.Tab), $"Tab advances through menu action {i + 2}");
        Assert.IsTrue(last.IsFocused, "the final action remains reachable by keyboard");
        float visibleY = last.Parent!.Bounds.Y - scroll.ScrollOffset.Y;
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
        MaterialFabMenuNode menu = MaterialUI.FabMenu(() => expanded, value => expanded = value,
            "More", Glyphs.Add, Glyphs.Close,
            MaterialUI.FabMenuItem("Action", Glyphs.Add, static () => { }));
        Node outside = Text("Outside").Clickable(() => outsideCalls++).Role(SemanticRole.Button).AccessibleName("Outside");
        using var ui = UITest.Mount(() => Column(menu, outside), new Size(240, 260));
        menu.Toggle.Focus();
        menu.SetExpanded(true);
        menu.Toggle.Focus();
        Assert.AreEqual(1, menu.ExpansionProgress, .001f, "reduced motion snaps the toggle");
        Assert.AreEqual(1, ui.FindAccessible(SemanticRole.Button, "Action").Node!.Parent!.GroupOpacity, .001f, "and the items");
        Assert.IsTrue(expanded);
        ui.Click(outside);
        Assert.AreEqual(1, outsideCalls, "light dismissal must not consume the outside control's activation");
        Assert.IsFalse(expanded);
    }

    [TestMethod]
    public void FabMenuDismissesOnOutsidePressEvenWhenFocusNeverChanges()
    {
        var expanded = new Signal<bool>(true);
        int changes = 0;
        MaterialFabMenuNode menu = MaterialUI.FabMenu(() => expanded.Value,
            value => { changes++; expanded.Value = value; }, "More", Glyphs.Add, Glyphs.Close,
            MaterialUI.FabMenuItem("Action", Glyphs.Add, static () => { }));
        Node blank = Stack().Width(100).Height(240);
        using var ui = UITest.Mount(() => Row(blank, menu), new Size(400, 280));
        var point = new Point(40, 40);
        ui.Window.TouchDown(point);
        Assert.IsFalse(menu.IsExpanded, "an initially open menu can have no focus to lose");
        ui.Window.TouchUp(point);
        Assert.AreEqual(1, changes);

        expanded.Value = true;
        ui.RunAnimations();
        menu.Toggle.Focus();
        Assert.IsTrue(ui.Press(Key.ArrowDown));
        ui.Window.Down(point);
        Assert.IsFalse(menu.IsExpanded, "a blank press also dismisses from a focused item");
        ui.Window.Up(point);
        Assert.AreEqual(2, changes, "the focus and pointer paths dismiss only once per opening");
    }

    [TestMethod]
    public void FabMenuKeepsThePressedMenuAndDismissesItsNeighbour()
    {
        int actions = 0;
        MaterialFabMenuNode Menu(string name) => MaterialUI.FabMenu(() => true, static _ => { },
            name, Glyphs.Add, Glyphs.Close, MaterialUI.FabMenuItem(name + " item", Glyphs.Add, () => actions++));
        MaterialFabMenuNode left = Menu("Left"), right = Menu("Right");
        using var ui = UITest.Mount(() => Row(left, right), new Size(500, 300));
        Node action = ui.FindAccessible(SemanticRole.Button, "Right item").Node!;
        Rect bounds = UITest.BoundsOf(action);
        var point = new Point(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
        ui.Window.Down(point);
        Assert.IsFalse(left.IsExpanded);
        Assert.IsTrue(right.IsExpanded);
        ui.Window.Up(point);
        Assert.IsFalse(right.IsExpanded);
        Assert.AreEqual(1, actions);
    }

    [TestMethod]
    public void FabMenuTracksExternalReactiveStateWithoutCallbacksAndKeepsFocusBehavior()
    {
        var expanded = new Signal<bool>(false);
        int callbacks = 0, actions = 0;
        MaterialFabMenuNode menu = MaterialUI.FabMenu(() => expanded.Value, value => { callbacks++; expanded.Value = value; },
            "More", Glyphs.Add, Glyphs.Close,
            MaterialUI.FabMenuItem("Action", Glyphs.Add, () => actions++));
        using var ui = UITest.Mount(() => Column(menu), new Size(260, 280));

        expanded.Value = true;
        ui.RunUntilIdle();
        Assert.IsTrue(menu.IsExpanded);
        Assert.AreEqual(0, callbacks, "external changes do not echo through the change callback");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Button, "Action").Bounds.Height > 0);
        menu.Toggle.Focus();

        expanded.Value = false;
        ui.RunUntilIdle();
        Assert.IsFalse(menu.IsExpanded);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(1000));
        Assert.AreEqual(0, callbacks);
        Assert.AreSame(menu.Toggle, menu.Toggle.WindowHost?.FocusedNode, "external close preserves toggle focus");
        Assert.Throws<UITestException>(() => ui.FindAccessible(SemanticRole.Button, "Action"));

        ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.Button, "More"), SemanticAction.Click);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.Button, "Action"), SemanticAction.Click);
        Assert.AreEqual(1, actions);
        Assert.AreEqual(2, callbacks, "the local open and selection close each notify once");
    }

    [TestMethod]
    public void FloatingAndWithFabToolbarsPreserveAccessibleActionSlots()
    {
        int calls = 0;
        Node action = MaterialUI.IconButton("Undo", Glyphs.Add, () => calls++);
        Node floating = MaterialUI.HorizontalFloatingToolbar(action);
        using (var ui = UITest.Mount(() => Column(floating), new Size(260, 100)))
        {
            Assert.AreEqual(SemanticRole.Button, ui.FindAccessible(SemanticRole.Button, "Undo").Role);
            Assert.IsGreaterThanOrEqualTo(64, floating.Bounds.Height);
            ui.Click(ui.FindAccessible(SemanticRole.Button, "Undo").Node!);
            Assert.AreEqual(1, calls);
        }
        Node dockedAction = MaterialUI.IconButton("Undo", Glyphs.Add, static () => { });
        Node withFab = MaterialUI.HorizontalFloatingToolbarWithFab(MaterialUI.FloatingToolbarFab("Create", Glyphs.Add, static () => { }), dockedAction);
        using var dockedUi = UITest.Mount(() => Column(withFab), new Size(300, 120));
        Assert.IsGreaterThan(0, withFab.Bounds.Width);
        Assert.AreEqual(2, withFab.Children.Length, "WithFab keeps the toolbar surface and FAB as independent siblings");
        Assert.AreNotSame(withFab.Children[0], withFab.Children[1]);
        Assert.AreEqual(8f, withFab.Children[1].Bounds.X - withFab.Children[0].Bounds.Right, .01f,
            "the FAB sits ToolbarToFabGap after the toolbar");
    }

    [TestMethod]
    public void ControlledToolbarTracksExternalStateAndBindsDesktopScrollHost()
    {
        var expanded = new Signal<bool>(false);
        int changeCallbacks = 0, actionCalls = 0;
        MaterialFloatingToolbarNode toolbar = MaterialUI.FloatingToolbar(() => expanded.Value,
            value => { changeCallbacks++; expanded.Value = value; }, "Toolbar actions", Glyphs.Add, Glyphs.Close,
            vertical: false, vibrant: false,
            afterSelection => MaterialUI.IconButton("Undo", Glyphs.Add, () => { actionCalls++; afterSelection(); }));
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
        MaterialFloatingToolbarNode toolbar = MaterialUI.FloatingToolbar(() => expanded, value => expanded = value,
            "Toolbar actions", Glyphs.Add, Glyphs.Close, vertical: false, vibrant: true,
            afterSelection => MaterialUI.IconButton("Cut", Glyphs.Add, () => { calls++; afterSelection(); }));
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
            Show(() => visible.Value, () => menu = MaterialUI.FabMenu(
                () => menuExpanded.Value, value => menuExpanded.Value = value,
                "Menu", Glyphs.Add, Glyphs.Close, MaterialUI.FabMenuItem("Menu action", Glyphs.Add, static () => { }))),
            Show(() => visible.Value, () => toolbar = MaterialUI.FloatingToolbar(
                () => toolbarExpanded.Value, value => toolbarExpanded.Value = value,
                "Toolbar", Glyphs.Add, Glyphs.Close, vertical: false, vibrant: false,
                after => MaterialUI.IconButton("Toolbar action", Glyphs.Add, after))));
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
        ui.AdvanceTime(TimeSpan.FromMilliseconds(1000));
        Assert.IsFalse(menu.IsExpanded, "the rebuilt FAB menu remains subscribed to external state");
        Assert.IsFalse(toolbar.IsExpanded, "the rebuilt toolbar remains subscribed to external state");
        Assert.Throws<UITestException>(() => ui.FindAccessible(SemanticRole.Button, "Menu action"));
        Assert.Throws<UITestException>(() => ui.FindAccessible(SemanticRole.Button, "Toolbar action"));
    }

    [TestMethod]
    public void VerticalToolbarMirrorsAndStacksItsFixedSlotsInRtl()
    {
        bool expanded = true;
        Node toolbar = MaterialUI.FloatingToolbar(() => expanded, value => expanded = value,
            "More", Glyphs.Add, Glyphs.Close, vertical: true, vibrant: false,
            after => MaterialUI.IconButton("First", Glyphs.Add, after),
            after => MaterialUI.IconButton("Second", Glyphs.Add, after))
            .Direction(LayoutDirection.RightToLeft);
        using var ui = UITest.Mount(() => Row(Text("Canvas"), toolbar).Gap(20), new Size(320, 360));
        Node first = ui.FindAccessible(SemanticRole.Button, "First").Node!;
        Node second = ui.FindAccessible(SemanticRole.Button, "Second").Node!;
        Node toggle = ui.FindAccessible(SemanticRole.Button, "More").Node!;
        Assert.IsTrue(first.Bounds.Y < second.Bounds.Y && second.Bounds.Y < toggle.Bounds.Y,
            "vertical toolbar action slots stack above the toggle");
        Assert.AreEqual(first.Bounds.X, second.Bounds.X, .5f, "fixed-size slots share the RTL centerline");
        Assert.IsTrue(UITest.BoundsOf(first).X > 0, "RTL toolbar remains laid out inside the desktop content bounds");
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Toolbar, "Toolbar").Bounds.Width > 0);
    }

    [TestMethod]
    public void FabMenuAndWithFabToolbarFitNarrowRtlHost()
    {
        bool expanded = true;
        MaterialFabMenuNode menu = MaterialUI.FabMenu(() => expanded, value => expanded = value,
            "More", Glyphs.Add, Glyphs.Close,
            MaterialUI.FabMenuItem("Archive", Glyphs.Add, static () => { }));
        using (var ui = UITest.Mount(() => Row(menu).Direction(LayoutDirection.RightToLeft), new Size(180, 240)))
        {
            Node item = ui.FindAccessible(SemanticRole.Button, "Archive").Node!;
            Assert.IsGreaterThanOrEqualTo(0, item.Bounds.X);
            Assert.IsLessThanOrEqualTo(180, item.Bounds.Right);
            Assert.IsGreaterThanOrEqualTo(0, menu.Toggle.Bounds.X);
            Assert.IsLessThanOrEqualTo(180, menu.Toggle.Bounds.Right);
            Assert.IsTrue(item.Bounds.Y < menu.Toggle.Bounds.Y, "menu actions remain above the toggle in RTL");
        }

        Node withFab = MaterialUI.HorizontalFloatingToolbarWithFab(
                MaterialUI.FloatingToolbarFab("Create", Glyphs.Add, static () => { }),
                MaterialUI.IconButton("Undo", Glyphs.Add, static () => { }));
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
        MaterialFloatingToolbarNode toolbar = MaterialUI.FloatingToolbar(() => expanded, value => expanded = value,
            "More", Glyphs.Add, Glyphs.Close, vertical: false, vibrant: false,
            after => MaterialUI.IconButton("Back", Glyphs.Add, after),
            after => MaterialUI.IconButton("Forward", Glyphs.Add, after));
        using var ui = UITest.Mount(() => Row(Text("Wide editor canvas"), toolbar).Gap(16), new Size(680, 120));
        Node back = ui.FindAccessible(SemanticRole.Button, "Back").Node!;
        Node forward = ui.FindAccessible(SemanticRole.Button, "Forward").Node!;
        Node toggle = ui.FindAccessible(SemanticRole.Button, "More").Node!;
        Assert.IsTrue(back.Bounds.X < forward.Bounds.X && forward.Bounds.Right < toggle.Bounds.X,
            "horizontal fixed action slots precede the separate FAB in LTR");
        Assert.IsLessThanOrEqualTo(680, toolbar.Bounds.Right);
        Assert.IsGreaterThanOrEqualTo(64, ui.FindAccessible(SemanticRole.Toolbar, "Toolbar").Bounds.Height);
    }

    [TestMethod]
    public void AToolbarWithAFabKeepsItsSizeWhileTheToolbarNarrowsTowardTheFabAndTheFabGrows()
    {
        var expanded = new Signal<bool>(false);
        MaterialFloatingToolbarNode toolbar = MaterialUI.FloatingToolbar(() => expanded.Value, value => expanded.Value = value,
            "More", Glyphs.Add, Glyphs.Close, vertical: false, vibrant: false,
            after => MaterialUI.IconButton("First", Glyphs.Add, after),
            after => MaterialUI.IconButton("Second", Glyphs.Add, after));
        using var ui = UITest.Mount(() => Row(toolbar).AlignItems(Align.Start), new Size(400, 200));
        Node first = toolbar.Toolbar.Children[0].Children[0].Children[0];
        float actions = first.Bounds.Width * 2;
        float full = actions + 16;

        Rect collapsed = UITest.BoundsOf(toolbar);
        Assert.AreEqual(full + 8 + 56, collapsed.Width, .01f, "a collapsed toolbar keeps the width of an expanded one");
        Assert.AreEqual(80f, collapsed.Height, .01f, "the least height is the FAB's larger size");
        Assert.AreEqual(0f, UITest.BoundsOf(toolbar.Toolbar).Width, .01f);
        Rect fab = UITest.BoundsOf(toolbar.Toggle);
        Assert.AreEqual(80f, fab.Width, .01f, "the FAB is 80 beside a collapsed toolbar");
        Assert.AreEqual(80f, fab.Height, .01f);
        Assert.AreEqual(collapsed.Right, fab.Right, .01f);

        expanded.Value = true;
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(48));
        Rect midBar = UITest.BoundsOf(toolbar.Toolbar);
        Rect midFab = UITest.BoundsOf(toolbar.Toggle);
        Assert.IsTrue(midBar.Width > 0 && midBar.Width < full, $"the toolbar is part open: {midBar.Width}");
        Assert.IsTrue(midFab.Width > 56 && midFab.Width < 80, $"the FAB is between its sizes: {midFab.Width}");
        Assert.AreEqual(collapsed.X + full, midBar.Right, .01f, "the toolbar's edge beside the FAB stays where it is");
        Assert.AreEqual(midBar.X + 8, UITest.BoundsOf(first).X, .01f, "the content travels with the toolbar's moving edge");
        Assert.AreEqual(collapsed, UITest.BoundsOf(toolbar), "the node does not change size while it animates");

        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        Rect bar = UITest.BoundsOf(toolbar.Toolbar);
        fab = UITest.BoundsOf(toolbar.Toggle);
        Assert.AreEqual(full, bar.Width, .01f);
        Assert.AreEqual(64f, bar.Height, .01f);
        Assert.AreEqual(collapsed.X, bar.X, .01f);
        Assert.AreEqual(56f, fab.Width, .01f, "the FAB is 56 beside an expanded toolbar");
        Assert.AreEqual(8f, fab.X - bar.Right, .01f);
        Assert.AreEqual(collapsed.Y + 12, fab.Y, .01f, "the FAB is centred across the 80");
        Assert.AreEqual(collapsed, UITest.BoundsOf(toolbar));
    }

    [TestMethod]
    public void ToolbarsPadTheirContentByEightOnEverySideAndPutNothingBetweenActions()
    {
        Node first = MaterialUI.IconButton("First", Glyphs.Add, static () => { });
        Node second = MaterialUI.IconButton("Second", Glyphs.Add, static () => { });
        Node toolbar = MaterialUI.HorizontalFloatingToolbar(first, second);
        Node above = MaterialUI.IconButton("Above", Glyphs.Add, static () => { });
        Node below = MaterialUI.IconButton("Below", Glyphs.Add, static () => { });
        Node vertical = MaterialUI.VerticalFloatingToolbar(above, below);
        using var ui = UITest.Mount(() => Row(toolbar, vertical).Gap(20).AlignItems(Align.Start), new Size(400, 300));

        Rect bar = UITest.BoundsOf(toolbar), a = UITest.BoundsOf(first), b = UITest.BoundsOf(second);
        Assert.AreEqual(8f, a.X - bar.X, .01f);
        Assert.AreEqual(8f, a.Y - bar.Y, .01f);
        Assert.AreEqual(a.Right, b.X, .01f, "nothing separates two actions");
        Assert.AreEqual(8f, bar.Right - b.Right, .01f);
        Assert.AreEqual(8f, bar.Bottom - a.Bottom, .01f);
        Assert.AreEqual(64f, bar.Height, .01f);

        Rect column = UITest.BoundsOf(vertical), top = UITest.BoundsOf(above), bottom = UITest.BoundsOf(below);
        Assert.AreEqual(64f, column.Width, .01f);
        Assert.AreEqual(8f, top.Y - column.Y, .01f);
        Assert.AreEqual(top.Bottom, bottom.Y, .01f);
        Assert.AreEqual(8f, column.Bottom - bottom.Bottom, .01f);
        Assert.AreEqual(8f, top.X - column.X, .01f);
    }

    [TestMethod]
    public void AToolbarShowsTheCallersStateAndDoesNotCollapseItself()
    {
        bool expanded = true, accept = false;
        int asked = 0;
        MaterialFloatingToolbarNode toolbar = MaterialUI.FloatingToolbar(() => expanded,
            value => { asked++; if (accept) expanded = value; },
            "More", Glyphs.Add, Glyphs.Close, vertical: false, vibrant: false,
            after => MaterialUI.IconButton("First", Glyphs.Add, after));
        Node outside = MaterialUI.FilledButton("Outside", static () => { });
        using var ui = UITest.Mount(() => Column(toolbar, outside).AlignItems(Align.Start), new Size(400, 200));

        ui.Click(toolbar.Toggle);
        Assert.AreEqual(1, asked);
        Assert.IsTrue(toolbar.IsExpanded, "a caller that keeps its state keeps the toolbar open");

        toolbar.Toggle.Focus();
        outside.Focus();
        ui.RunUntilIdle();
        Assert.AreEqual(1, asked, "losing focus asks for nothing");
        Assert.IsTrue(toolbar.IsExpanded);

        toolbar.Toggle.Focus();
        ui.Press(Key.Escape);
        Assert.AreEqual(1, asked, "Escape asks for nothing");

        accept = true;
        var icon = (IconNode)ui.Within(toolbar.Toggle).Find(static node => node is IconNode);
        Assert.AreSame(Glyphs.Close, icon.IconPath);
        ui.Click(toolbar.Toggle);
        Assert.IsFalse(toolbar.IsExpanded);
        ui.RunUntilIdle();
        Assert.AreSame(Glyphs.Add, icon.IconPath, "a caller's plain field still changes the FAB's icon");
        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        toolbar.Toggle.Focus();
        ui.Tab(backward: true);
        Assert.IsFalse(toolbar.Toolbar.IsAncestorOrSelf(ui.Host.FocusedNode!), "Tab passes a collapsed toolbar's actions");
    }

    [TestMethod]
    public void ExpansionCountsAnInnerListAndItsParentOnceEach()
    {
        var expanded = new Signal<bool>(true);
        MaterialFloatingToolbarNode toolbar = MaterialUI.FloatingToolbar(() => expanded.Value, value => expanded.Value = value,
            "More", Glyphs.Add, Glyphs.Close, vertical: true, vibrant: false,
            after => MaterialUI.IconButton("First", Glyphs.Add, after));
        var inner = ScrollView(Stack().Height(230)).Height(200);
        var page = ScrollView(Column(inner, Stack().Height(500)).AlignItems(Align.Stretch));
        toolbar.BindScrollHost(page);
        using var ui = UITest.Mount(() => Row(page.Width(200).Height(220), toolbar).Gap(8), new Size(400, 260));
        ui.Window.TouchDown(new Point(120, 160));
        ui.Window.TouchMove(new Point(120, 125));
        ui.RunUntilIdle();
        Assert.AreEqual(30f, inner.ScrollOffset.Y);
        Assert.AreEqual(5f, page.ScrollOffset.Y);
        Assert.IsTrue(toolbar.IsExpanded, "the five pixels in the page count once");
        ui.Window.TouchMove(new Point(120, 120));
        ui.RunUntilIdle();
        Assert.IsFalse(toolbar.IsExpanded, "the combined distance has reached forty");
        ui.Window.TouchMove(new Point(120, 160));
        ui.Window.TouchUp(new Point(120, 160));
        ui.RunAnimations();
        Assert.IsTrue(toolbar.IsExpanded);
    }

    [TestMethod]
    public void ABoundToolbarCollapsesAndExpandsAfterFortyOfScrollFromTheFurthestPoint()
    {
        var expanded = new Signal<bool>(true);
        MaterialFloatingToolbarNode toolbar = MaterialUI.FloatingToolbar(() => expanded.Value, value => expanded.Value = value,
            "More", Glyphs.Add, Glyphs.Close, vertical: true, vibrant: false,
            after => MaterialUI.IconButton("First", Glyphs.Add, after));
        ScrollViewNode content = ScrollView(Column(Enumerable.Range(0, 80)
            .Select(i => (Node)Text($"Line {i}").Height(20)).ToArray()), ScrollAxes.Vertical);
        toolbar.BindScrollHost(content);
        using var ui = UITest.Mount(() => Row(content.Width(200).Height(160), toolbar).Gap(8), new Size(400, 240));

        content.ScrollTo(0, 30);
        ui.RunUntilIdle();
        Assert.IsTrue(toolbar.IsExpanded, "thirty is short of the threshold");
        content.ScrollTo(0, 60);
        ui.RunUntilIdle();
        Assert.IsFalse(toolbar.IsExpanded, "sixty has passed it");
        content.ScrollTo(0, 260);
        ui.RunUntilIdle();
        content.ScrollTo(0, 230);
        ui.RunUntilIdle();
        Assert.IsFalse(toolbar.IsExpanded, "thirty back from the furthest point is short of the threshold");
        content.ScrollTo(0, 215);
        ui.RunUntilIdle();
        Assert.IsTrue(toolbar.IsExpanded, "forty-five back from the furthest point expands");
        content.ScrollTo(0, 250);
        ui.RunUntilIdle();
        Assert.IsTrue(toolbar.IsExpanded);
        content.ScrollTo(0, 256);
        ui.RunUntilIdle();
        Assert.IsFalse(toolbar.IsExpanded, "forty-one on from where it expanded collapses");
    }

    [TestMethod]
    public void TheToolbarsFabTakesItsContainerFromTheToolbarsColoursAndVerticalToolbarsStackAboveIt()
    {
        foreach ((bool vibrant, ColorToken token) in new[]
        {
            (false, MaterialColors.PrimaryContainer), (true, MaterialColors.TertiaryContainer),
        })
        {
            Node action = MaterialUI.IconButton("Copy", Glyphs.Add, static () => { });
            Node fab = vibrant
                ? MaterialUI.VibrantFloatingToolbarFab("Create", Glyphs.Add, static () => { })
                : MaterialUI.FloatingToolbarFab("Create", Glyphs.Add, static () => { });
            MaterialFloatingToolbarNode toolbar = vibrant
                ? MaterialUI.VibrantVerticalFloatingToolbarWithFab(fab, action)
                : MaterialUI.VerticalFloatingToolbarWithFab(fab, action);
            using var ui = UITest.Mount(() => Row(toolbar).AlignItems(Align.Start).Theme(MaterialTheme.Light), new Size(200, 300));
            Rect all = UITest.BoundsOf(toolbar), bar = UITest.BoundsOf(toolbar.Toolbar), button = UITest.BoundsOf(fab);
            Assert.AreEqual(80f, all.Width, .01f, "the least width is the FAB's larger size");
            Assert.AreEqual(64f, bar.Width, .01f);
            Assert.AreEqual(8f, bar.X - all.X, .01f, "the toolbar is centred across the 80");
            Assert.AreEqual(56f, button.Width, .01f);
            Assert.AreEqual(56f, button.Height, .01f);
            Assert.AreEqual(8f, button.Y - bar.Bottom, .01f);
            Assert.AreEqual(all.Bottom, button.Bottom, .01f);
            Pixel actual = ui.Capture()[(int)(button.X + 6), (int)(button.Y + 28)];
            Pixel expected = Pixel.Of(MaterialTheme.Light.Get(token));
            Assert.IsTrue(Pixel.Distance(actual, expected) <= 2, $"vibrant={vibrant}, expected={expected}, actual={actual}");
        }
    }

    [TestMethod]
    public void AToolbarWithAFabScrollsItsContentWhenThereIsLessRoomThanItNeeds()
    {
        Node[] actions = Enumerable.Range(1, 6)
            .Select(i => MaterialUI.IconButton($"Action {i}", Glyphs.Add, static () => { })).ToArray();
        Node fab = MaterialUI.FloatingToolbarFab("Create", Glyphs.Add, static () => { });
        MaterialFloatingToolbarNode toolbar = MaterialUI.HorizontalFloatingToolbarWithFab(fab, actions);
        using var ui = UITest.Mount(() => Column(toolbar).AlignItems(Align.Start), new Size(240, 120));
        Rect all = UITest.BoundsOf(toolbar), bar = UITest.BoundsOf(toolbar.Toolbar);
        Assert.AreEqual(240f, all.Width, .01f);
        Assert.AreEqual(240f - 8 - 56, bar.Width, .01f, "the toolbar takes what the FAB leaves");
        Assert.AreEqual(all.Right, UITest.BoundsOf(fab).Right, .01f);
        var scroller = (ScrollViewNode)toolbar.Toolbar.Children[0];
        Assert.IsGreaterThan(0f, scroller.MaxScrollOffset.X, "the content scrolls inside the toolbar");
    }

    [TestMethod]
    public void LeadingAndTrailingContentShowOnlyWhileTheToolbarIsExpanded()
    {
        var expanded = new Signal<bool>(false);
        Node lead = MaterialUI.IconButton("Lead", Glyphs.Add, static () => { });
        Node main = MaterialUI.IconButton("Main", Glyphs.Add, static () => { });
        Node trail1 = MaterialUI.IconButton("Trail one", Glyphs.Add, static () => { });
        Node trail2 = MaterialUI.IconButton("Trail two", Glyphs.Add, static () => { });
        Node toolbar = MaterialUI.HorizontalFloatingToolbar(() => expanded.Value, [main], [lead], [trail1, trail2]);
        using var ui = UITest.Mount(() => Row(toolbar).AlignItems(Align.Start), new Size(400, 200));
        Node leading = ui.FindByTestId("material-floating-toolbar-leading");
        Node trailing = ui.FindByTestId("material-floating-toolbar-trailing");

        Rect bar = UITest.BoundsOf(toolbar);
        Assert.AreEqual(48f + 16, bar.Width, .01f, "a collapsed toolbar is its content and its padding");
        Assert.AreEqual(64f, bar.Height, .01f);
        Assert.AreEqual(0f, UITest.BoundsOf(leading).Width, .01f);
        Assert.IsFalse(lead.IsEffectivelyVisible, "content that has left is not there, as AnimatedVisibility removes it");
        Assert.IsFalse(trail1.IsEffectivelyVisible);
        main.Focus();
        ui.Tab();
        Assert.IsFalse(toolbar.IsAncestorOrSelf(ui.Host.FocusedNode) && !ReferenceEquals(ui.Host.FocusedNode, main),
            "Tab does not stop on what a collapsed toolbar hides");

        expanded.Value = true;
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(48));
        Rect leadBox = UITest.BoundsOf(leading), trailBox = UITest.BoundsOf(trailing);
        Assert.IsTrue(leadBox.Width > 0 && leadBox.Width < 48, $"the leading content is part open: {leadBox.Width}");
        Assert.IsTrue(trailBox.Width > 0 && trailBox.Width < 96, $"the trailing content is part open: {trailBox.Width}");
        Assert.AreEqual(leadBox.X, UITest.BoundsOf(lead).X, .01f, "the leading content expands from its start: expandFrom = Alignment.Start");
        Assert.AreEqual(trailBox.Right, UITest.BoundsOf(trail2).Right, .01f, "the trailing content expands from its end: expandFrom = Alignment.End");
        Assert.AreEqual(leadBox.Width + 48 + trailBox.Width + 16, UITest.BoundsOf(toolbar).Width, 1.01f, "the toolbar is as wide as what shows");

        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        bar = UITest.BoundsOf(toolbar);
        Assert.AreEqual((4 * 48f) + 16, bar.Width, .01f);
        Rect l = UITest.BoundsOf(lead), m = UITest.BoundsOf(main), t1 = UITest.BoundsOf(trail1), t2 = UITest.BoundsOf(trail2);
        Assert.AreEqual(bar.X + 8, l.X, .01f);
        Assert.AreEqual(l.Right, m.X, .01f, "nothing separates the leading content from the content");
        Assert.AreEqual(m.Right, t1.X, .01f);
        Assert.AreEqual(bar.Right - 8, t2.Right, .01f);

        expanded.Value = false;
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(48));
        leadBox = UITest.BoundsOf(leading);
        trailBox = UITest.BoundsOf(trailing);
        Assert.IsTrue(leadBox.Width > 0 && leadBox.Width < 48, $"the leading content is part closed: {leadBox.Width}");
        Assert.AreEqual(leadBox.Right, UITest.BoundsOf(lead).Right, .01f, "the leading content shrinks towards its end: shrinkTowards = Alignment.End");
        Assert.AreEqual(trailBox.X, UITest.BoundsOf(trail1).X, .01f, "the trailing content shrinks towards its start: shrinkTowards = Alignment.Start");
        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        Assert.AreEqual(48f + 16, UITest.BoundsOf(toolbar).Width, .01f);
        Assert.IsFalse(lead.IsEffectivelyVisible);
    }

    [TestMethod]
    public void AVerticalToolbarsLeadingContentGrowsFromItsBottomAndItsTrailingContentFromItsTop()
    {
        var expanded = new Signal<bool>(false);
        Node lead1 = MaterialUI.IconButton("Lead one", Glyphs.Add, static () => { });
        Node lead2 = MaterialUI.IconButton("Lead two", Glyphs.Add, static () => { });
        Node main = MaterialUI.IconButton("Main", Glyphs.Add, static () => { });
        Node trail1 = MaterialUI.IconButton("Trail one", Glyphs.Add, static () => { });
        Node trail2 = MaterialUI.IconButton("Trail two", Glyphs.Add, static () => { });
        Node toolbar = MaterialUI.VerticalFloatingToolbar(() => expanded.Value, [main], [lead1, lead2], [trail1, trail2]);
        using var ui = UITest.Mount(() => Row(toolbar).AlignItems(Align.Start), new Size(200, 400));
        Assert.AreEqual(new Size(64, 64), UITest.BoundsOf(toolbar).Size);

        expanded.Value = true;
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(48));
        Rect leadBox = UITest.BoundsOf(ui.FindByTestId("material-floating-toolbar-leading"));
        Rect trailBox = UITest.BoundsOf(ui.FindByTestId("material-floating-toolbar-trailing"));
        Assert.IsTrue(leadBox.Height > 0 && leadBox.Height < 96, $"part open: {leadBox.Height}");
        // Source: FloatingToolbar.kt, VerticalFloatingToolbarLayout: verticalEnterTransition(expandFrom = Alignment.Bottom)
        // for the leading content and Alignment.Top for the trailing content.
        Assert.AreEqual(leadBox.Bottom, UITest.BoundsOf(lead2).Bottom, .01f, "the leading content expands from its bottom");
        Assert.AreEqual(trailBox.Y, UITest.BoundsOf(trail1).Y, .01f, "the trailing content expands from its top");

        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        Assert.AreEqual(new Size(64, (5 * 48) + 16), UITest.BoundsOf(toolbar).Size);
        expanded.Value = false;
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(48));
        leadBox = UITest.BoundsOf(ui.FindByTestId("material-floating-toolbar-leading"));
        trailBox = UITest.BoundsOf(ui.FindByTestId("material-floating-toolbar-trailing"));
        Assert.AreEqual(leadBox.Bottom, UITest.BoundsOf(lead2).Bottom, .01f, "and shrinks towards its bottom");
        Assert.AreEqual(trailBox.Y, UITest.BoundsOf(trail1).Y, .01f, "the trailing content shrinks towards its top");
    }

    [TestMethod]
    public void AToolbarBalancesThePaddingOfContentWhoseTargetIsLargerThanWhatItDraws()
    {
        AppTheme.ReducesMotion = true;
        // A button is 40 high inside a 48 target and wider than 48: 4 above and below it that it does not draw, and
        // nothing at its sides, so minimumInteractiveBalancedPadding adds 4 at each side.
        Node go = MaterialUI.FilledButton("Go ahead", static () => { });
        Node text = MaterialUI.HorizontalFloatingToolbar(go);
        Node icon = MaterialUI.IconButton("Icon", Glyphs.Add, static () => { });
        Node icons = MaterialUI.HorizontalFloatingToolbar(icon);
        var expanded = new Signal<bool>(false);
        Node with = MaterialUI.FilledButton("Go ahead", static () => { });
        Node lead = MaterialUI.IconButton("Lead", Glyphs.Add, static () => { });
        Node led = MaterialUI.HorizontalFloatingToolbar(() => expanded.Value, [with], [lead]);
        Node down = MaterialUI.FilledButton("Go ahead", static () => { });
        Node column = MaterialUI.VerticalFloatingToolbar(down);
        using var ui = UITest.Mount(() => Column(text, icons, led, column).Gap(8).AlignItems(Align.Start), new Size(400, 500));

        Rect bar = UITest.BoundsOf(text), button = UITest.BoundsOf(go);
        Assert.AreEqual(48f, button.Height, .01f);
        Assert.IsGreaterThan(48f, button.Width);
        Assert.AreEqual(12f, button.X - bar.X, .01f, "the padding and the 4 that balances the 4 above the button's container");
        Assert.AreEqual(12f, bar.Right - button.Right, .01f);
        Assert.AreEqual(64f, bar.Height, .01f);

        bar = UITest.BoundsOf(icons);
        Assert.AreEqual(8f, UITest.BoundsOf(icon).X - bar.X, .01f, "an icon button has as much at its sides as above it: nothing is added");
        Assert.AreEqual(64f, bar.Width, .01f);

        bar = UITest.BoundsOf(led);
        Assert.AreEqual(12f, UITest.BoundsOf(with).X - bar.X, .01f, "a collapsed toolbar balances its content");
        expanded.Value = true;
        ui.RunUntilIdle();
        bar = UITest.BoundsOf(led);
        Assert.AreEqual(8f, UITest.BoundsOf(lead).X - bar.X, .01f);
        Assert.AreEqual(UITest.BoundsOf(lead).Right, UITest.BoundsOf(with).X, .01f, "with leading content showing, the balance is gone");
        Assert.AreEqual(8f, bar.Right - UITest.BoundsOf(with).Right, .01f);

        bar = UITest.BoundsOf(column);
        button = UITest.BoundsOf(down);
        Assert.AreEqual(8f, button.Y - bar.Y, .01f, "the lines are the same in a vertical toolbar: the sides are balanced, not the ends");
        Assert.AreEqual(12f, button.X - bar.X, .01f);
    }

    [TestMethod]
    public void AToolbarsFabCanSitBeforeItAndTheToolbarThenNarrowsTowardIt()
    {
        var expanded = new Signal<bool>(true);
        Node action = MaterialUI.IconButton("Copy", Glyphs.Add, static () => { });
        Node fab = MaterialUI.FloatingToolbarFab("Create", Glyphs.Add, static () => { });
        MaterialFloatingToolbarNode toolbar = MaterialUI.HorizontalFloatingToolbarWithFab(() => expanded.Value, fab, [action],
            MaterialFloatingToolbarHorizontalFabPosition.Start);
        Node above = MaterialUI.IconButton("Paste", Glyphs.Add, static () => { });
        Node top = MaterialUI.FloatingToolbarFab("Create above", Glyphs.Add, static () => { });
        MaterialFloatingToolbarNode vertical = MaterialUI.VerticalFloatingToolbarWithFab(static () => true, top, [above],
            MaterialFloatingToolbarVerticalFabPosition.Top);
        using var ui = UITest.Mount(() => Row(toolbar, vertical).Gap(20).AlignItems(Align.Start), new Size(400, 300));

        Rect all = UITest.BoundsOf(toolbar), bar = UITest.BoundsOf(toolbar.Toolbar), button = UITest.BoundsOf(fab);
        Assert.AreEqual(64f + 8 + 56, all.Width, .01f);
        Assert.AreEqual(all.X, button.X, .01f, "fabX = 0");
        Assert.AreEqual(56f, button.Width, .01f);
        Assert.AreEqual(8f, bar.X - button.Right, .01f, "toolbarX = width - maxToolbarPlaceableWidth");
        Assert.AreEqual(all.Right, bar.Right, .01f);

        all = UITest.BoundsOf(vertical);
        bar = UITest.BoundsOf(vertical.Toolbar);
        button = UITest.BoundsOf(top);
        Assert.AreEqual(all.Y, button.Y, .01f, "fabY = 0");
        Assert.AreEqual(8f, bar.Y - button.Bottom, .01f);
        Assert.AreEqual(all.Bottom, bar.Bottom, .01f);

        expanded.Value = false;
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(48));
        all = UITest.BoundsOf(toolbar);
        bar = UITest.BoundsOf(toolbar.Toolbar);
        Assert.IsTrue(bar.Width > 0 && bar.Width < 64, $"part closed: {bar.Width}");
        Assert.AreEqual(all.X + 56 + 8, bar.X, .01f, "the toolbar's edge beside the FAB stays where it is");
        Assert.AreEqual(all.X, UITest.BoundsOf(fab).X, .01f, "and the FAB grows from the start");
        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        Assert.AreEqual(80f, UITest.BoundsOf(fab).Width, .01f);
    }
}
