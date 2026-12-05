using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Testing;
using Fuju.Theming;
using System.Diagnostics.CodeAnalysis;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialNavigationTests
{
    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "The headless test inspects an internal diagnostic layout node in the untrimmed test assembly.")]
    private static (float Progress, float Target) IndicatorMotion(Node indicator)
    {
        for (Node? node = indicator; node is not null; node = node.Parent)
        {
            var type = node.GetType();
            var progress = type.GetProperty("ProgressValue");
            var target = type.GetProperty("TargetValue");
            if (progress is not null && target is not null)
                return ((float)progress.GetValue(node)!, (float)target.GetValue(node)!);
        }
        throw new InvalidOperationException("Navigation indicator layout node was not found.");
    }

    private static MaterialNavigationEntry[] Entries() =>
    [MaterialNavigationEntry.Destination("Home"), MaterialNavigationEntry.Destination("Search"), MaterialNavigationEntry.Destination("Profile"), MaterialNavigationEntry.Destination("Disabled", isEnabled: false)];

    [TestMethod]
    public void DismissibleDrawerPushesPageAndCanCloseWithEscape()
    {
        foreach (LayoutDirection direction in new[] { LayoutDirection.LeftToRight, LayoutDirection.RightToLeft })
        {
            var open = new Signal<bool>(false);
            var selected = new Signal<int>(0);
            int clicks = 0;
            Node pageAction = Stack(Text("Page action")).MinHeight(48).Clickable(() => clicks++)
                .Focusable().TabStop(true).Role(SemanticRole.Button).AccessibleName("Page action");
            Node drawer = MaterialNavigationDrawer.CreateDismissible(() => open.Value, v => open.Value = v,
                () => selected.Value, i => selected.Value = i, Entries(), pageAction);
            using UITest ui = UITest.Mount(() => drawer.Direction(direction), new Size(800, 500));
            float endX = direction == LayoutDirection.LeftToRight ? 360 : -360;
            float drawerEndX = direction == LayoutDirection.LeftToRight ? 12 : 452;
            Assert.AreEqual(0, UITest.BoundsOf(pageAction).X, .1f);
            Assert.IsTrue(ui.Focus(pageAction));
            ui.Press(Key.Tab);
            Assert.IsFalse(ui.FindByTestId("navigation-drawer-entry-0").IsFocused, "closed destinations are omitted from Tab traversal");
            open.Value = true;
            ui.RunUntilIdle();
            Assert.AreSame(ui.FindByTestId("navigation-drawer-entry-0"), ui.FocusedNode,
                "opening focuses the selected destination after it becomes visible");
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
            float middle = UITest.BoundsOf(pageAction).X;
            Assert.IsTrue(middle > Math.Min(0, endX) && middle < Math.Max(0, endX),
                $"the page moves during the {direction} transition");
            Point click = UITest.CenterOf(pageAction);
            ui.Window.Move(click); ui.Window.Down(click); ui.Window.Up(click);
            Assert.AreEqual(1, clicks, "the visible page remains pointer interactive while open");
            ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
            Assert.AreEqual(endX, UITest.BoundsOf(pageAction).X, .5f);
            Assert.AreEqual(drawerEndX, UITest.BoundsOf(ui.FindByTestId("navigation-drawer-entry-0")).X, .5f);
            ui.Press(Key.Escape);
            Assert.IsFalse(open.Value);
            Assert.AreSame(pageAction, ui.FocusedNode, "closing restores focus to the original page control");
        }
    }

    [TestMethod]
    public void DismissibleDrawerReversesWithoutRebuildingAndSnapsInNarrowViewport()
    {
        var open = new Signal<bool>(true);
        var selected = new Signal<int>(1);
        Node page = Column(MaterialButton.Text("Page action", static () => { }));
        Node drawer = MaterialNavigationDrawer.CreateDismissible(() => open.Value, value => open.Value = value,
            () => selected.Value, value => selected.Value = value, Entries(), page);
        using UITest ui = UITest.Mount(() => drawer, new Size(240, 280));
        ui.Host.Clock.ReducesMotion = false;
        Node destination = ui.FindByTestId("navigation-drawer-entry-1");
        Assert.AreEqual(240, UITest.BoundsOf(page).X, 0.5f);
        Assert.AreEqual(216, UITest.BoundsOf(destination).Width, 0.5f, "the drawer width follows the narrow viewport");

        open.Value = false;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(32));
        float closingX = UITest.BoundsOf(page).X;
        Assert.IsTrue(closingX > 0 && closingX < 240, $"expected an exit frame, got {closingX}");
        open.Value = true;
        ui.RunUntilIdle();
        Assert.AreEqual(closingX, UITest.BoundsOf(page).X, 0.5f, "reversal starts at the current position");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        Assert.AreEqual(240, UITest.BoundsOf(page).X, 0.5f);
        Assert.AreSame(destination, ui.FindByTestId("navigation-drawer-entry-1"));
        Assert.AreEqual(1, selected.Value);

        ui.Host.Clock.ReducesMotion = true;
        open.Value = false;
        ui.RunUntilIdle();
        Assert.AreEqual(0, UITest.BoundsOf(page).X, 0.5f, "reduced motion settles immediately");
        open.Value = true;
        ui.RunUntilIdle();
        Assert.AreEqual(240, UITest.BoundsOf(page).X, 0.5f);
        Assert.AreSame(destination, ui.FindByTestId("navigation-drawer-entry-1"));
    }

    [TestMethod]
    public void StandardAndShortBarsExposeReactiveSingleSelection()
    {
        var selected = new Signal<int>(0);
        Node bar = MaterialNavigationBar.Create(() => selected.Value, i => selected.Value = i, Entries());
        using (UITest ui = UITest.Mount(() => Column(bar), new Size(480, 160)))
        {
            Assert.AreEqual(SemanticRole.Navigation, ui.FindAccessible(SemanticRole.Navigation, "Primary navigation").Role);
            Assert.IsTrue(ui.FindAccessible(SemanticRole.Tab, "Home").Selected);
            Assert.IsTrue(ui.FindAccessible(SemanticRole.Tab, "Disabled").IsDisabled);
            ui.Window.Press(Key.Tab);
            ui.Window.Press(Key.FromNamed(NamedKey.ArrowRight));
            Assert.AreEqual(1, selected.Value);
            Assert.IsTrue(ui.FindAccessible(SemanticRole.Tab, "Search").Selected);
            Assert.AreEqual(MaterialNavigationBar.TallContainerHeight, UITest.BoundsOf(bar).Height,
                "a bar with labels takes NavigationBarTokens.TallContainerHeight");
        }

        Node shortBar = MaterialNavigationBar.CreateShort(() => selected.Value, i => selected.Value = i,
            Entries(), MaterialNavigationIconPosition.Start, MaterialShortNavigationArrangement.Centered);
        using UITest shortUi = UITest.Mount(() => Column(shortBar), new Size(480, 120));
        Assert.AreEqual(SemanticRole.Tab, shortUi.FindAccessible(SemanticRole.Tab, "Profile").Role);
        Assert.AreEqual(MaterialNavigationBar.ContainerHeight, UITest.BoundsOf(shortBar).Height);
    }

    [TestMethod]
    public void BarIndicatorGrowsWithMotionAndPointerPressProducesRippleFeedback()
    {
        var selected = new Signal<int>(0);
        Node bar = MaterialNavigationBar.Create(() => selected.Value, i => selected.Value = i, Entries());
        using UITest ui = UITest.Mount(() => Column(bar), new Size(480, 160));
        ui.Host.Clock.ReducesMotion = false;
        Node homeIndicator = ui.FindByTestId("navigation-indicator-0");
        Node searchIndicator = ui.FindByTestId("navigation-indicator-1");
        Assert.AreEqual(56, UITest.BoundsOf(homeIndicator).Width, 0.1f);
        Assert.AreEqual(0, UITest.BoundsOf(searchIndicator).Width, 0.1f);

        Assert.IsTrue(ui.Focus(ui.FindByTestId("navigation-item-0")));
        ui.Press(Key.FromNamed(NamedKey.ArrowRight));
        Assert.AreEqual(1, selected.Value);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        Assert.AreEqual(56, UITest.BoundsOf(searchIndicator).Width, 0.1f);
        selected.Value = 0;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));

        Node search = ui.FindByText("Search");
        Point pressPoint = UITest.CenterOf(search);
        ui.Window.Move(pressPoint);
        ui.RunUntilIdle();
        Image beforePress = ui.Capture();
        ui.Window.Down(pressPoint);
        Assert.IsTrue(ui.FindByTestId("navigation-item-1").IsPressed, "the destination receives pointer press state");
        ui.Window.Frame(TimeSpan.FromMilliseconds(80));
        Image pressed = ui.Capture();
        bool changedInsideRipple = false;
        for (int y = 0; y < (int)pressed.Height && !changedInsideRipple; y++)
            for (int x = 0; x < (int)pressed.Width; x++)
                if (beforePress[x, y] != pressed[x, y]) { changedInsideRipple = true; break; }
        Assert.IsTrue(changedInsideRipple, "press state should change rendered pixels");

        selected.Value = 1;
        ui.Window.Up(pressPoint);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        Assert.AreEqual(56, UITest.BoundsOf(searchIndicator).Width, 0.1f);
        Assert.AreEqual(0, UITest.BoundsOf(homeIndicator).Width, 0.1f);
    }

    [TestMethod]
    public void BarIndicatorTracksExternalStateReversalAndReducedMotion()
    {
        var selected = new Signal<int>(0);
        Node bar = MaterialNavigationBar.Create(() => selected.Value, i => selected.Value = i, Entries());
        using UITest ui = UITest.Mount(() => Column(bar), new Size(480, 160));
        ui.Host.Clock.ReducesMotion = false;
        Node home = ui.FindByTestId("navigation-indicator-0");
        Node search = ui.FindByTestId("navigation-indicator-1");
        Assert.AreEqual(56, UITest.BoundsOf(home).Width, 0.1f);
        Assert.AreEqual(0, UITest.BoundsOf(search).Width, 0.1f);

        selected.Value = 1;
        ui.RunUntilIdle();
        Assert.AreEqual(0, UITest.BoundsOf(search).Width, 0.1f, "the new entry begins at its inactive width before the first spring frame");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        float entering = UITest.BoundsOf(search).Width;
        var enteringMotion = IndicatorMotion(search);
        Assert.IsTrue(entering > 0 && entering < 56,
            $"external signal should produce an intermediate entry width; width={entering}, progress={enteringMotion.Progress}, target={enteringMotion.Target}");
        selected.Value = 0;
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        float reversing = UITest.BoundsOf(search).Width;
        var reverseMotion = IndicatorMotion(search);
        Assert.AreEqual(0, reverseMotion.Target, 0.001f, "the reverse selection retargets the same spring to its inactive state");
        Assert.IsTrue(reversing > 0 && reversing < 56, $"rapid reversal remains continuous between endpoints; entry was {entering}, width is {reversing}");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        Assert.AreEqual(0, UITest.BoundsOf(search).Width, 0.1f, "the interrupted entry settles at its reverse target");
        selected.Value = 1;
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        float reopened = UITest.BoundsOf(search).Width;
        Assert.IsTrue(reopened > 0 && reopened < 56, $"reopening starts a new spring between endpoints, got {reopened}");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        Assert.AreEqual(56, UITest.BoundsOf(search).Width, 0.1f);

        ui.Host.Clock.ReducesMotion = true;
        selected.Value = 0;
        ui.RunUntilIdle();
        Assert.AreEqual(0, UITest.BoundsOf(search).Width, 0.1f, "reduced motion snaps the exit to its target");
        Assert.AreEqual(56, UITest.BoundsOf(home).Width, 0.1f, "reduced motion snaps the entry to its target");
    }

    [TestMethod]
    public void PermanentDrawerSelectsAndBoundsToMaterialWidth()
    {
        var selected = new Signal<int>(0);
        Node drawer = MaterialNavigationDrawer.CreatePermanent(() => selected.Value, i => selected.Value = i,
            Entries(), Text("Page"));
        using UITest ui = UITest.Mount(() => Row(drawer), new Size(900, 500));
        Assert.AreEqual(SemanticRole.Navigation, ui.FindAccessible(SemanticRole.Navigation, "Primary navigation").Role);
        ui.Press(Key.Tab);
        ui.Press(Key.FromNamed(NamedKey.ArrowDown));
        Assert.AreEqual(1, selected.Value, "arrow navigation selects the next permanent destination");
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Tab, "Search").Selected);
        Assert.AreEqual(MaterialNavigationDrawer.ContainerWidth, UITest.BoundsOf(drawer).Width - UITest.BoundsOf(ui.FindByText("Page")).Width);
    }

    [TestMethod]
    public void DrawerItemIsTheIndicatorAndKeepsItsLabelInsideTheDrawer()
    {
        var selected = new Signal<int>(0);
        Node drawer = MaterialNavigationDrawer.CreatePermanent(() => selected.Value, i => selected.Value = i,
            Entries(), Text("Page"));
        using UITest ui = UITest.Mount(() => Row(drawer), new Size(900, 500));
        Rect sheet = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Navigation, "Primary navigation").Node!);
        Rect first = UITest.BoundsOf(ui.FindByTestId("navigation-drawer-entry-0"));
        Rect label = UITest.BoundsOf(ui.FindByText(Entries()[0].Label));

        Assert.AreEqual(MaterialNavigationDrawer.ContainerWidth - 24, first.Width, 0.5f,
            "the item is the pill: the container's width less a 12 pixel inset on each side");
        Assert.AreEqual(MaterialNavigationDrawer.IndicatorHeight, first.Height, 0.5f);
        Assert.IsLessThanOrEqualTo(sheet.Right, label.Right, "the label stays inside the drawer");
        Assert.IsGreaterThanOrEqualTo(first.X, label.X, "and inside the item");
    }

    [TestMethod]
    public void DrawerRoundsItsEndCornersOnly()
    {
        var selected = new Signal<int>(0);
        Node drawer = MaterialNavigationDrawer.CreatePermanent(() => selected.Value, i => selected.Value = i,
            Entries(), Text("Page"));
        using UITest ui = UITest.Mount(() => Row(drawer).Theme(MaterialTheme.Light), new Size(900, 500));
        Image shot = ui.Capture();
        Rect sheet = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Navigation, "Primary navigation").Node!);
        Pixel page = shot[(int)sheet.Right + 12, (int)sheet.Y + 12];
        Pixel drawerSurface = shot[(int)sheet.X + 20, (int)sheet.Bottom - 6];

        Assert.IsGreaterThan(6, Pixel.Distance(drawerSurface, page), "the drawer is not the page");
        Assert.IsLessThan(6, Pixel.Distance(shot[(int)sheet.X + 1, (int)sheet.Y + 1], drawerSurface),
            "the drawer's start corners stay square");
        Assert.IsLessThan(6, Pixel.Distance(shot[(int)sheet.Right - 1, (int)sheet.Y + 1], page),
            "the drawer's end corners are rounded by 16");
        Assert.IsLessThan(6, Pixel.Distance(shot[(int)sheet.Right - 1, (int)sheet.Y + 30], drawerSurface),
            "and the rest of the end edge is the drawer's surface");
    }

    [TestMethod]
    public void BarIndicationStaysInsideTheIndicatorRatherThanTheWholeItem()
    {
        var selected = new Signal<int>(0);
        using var ui = UITest.Mount(() => Column(MaterialNavigationBar.Create(() => selected.Value, i => selected.Value = i,
                Entries()).Width(360)).Theme(MaterialTheme.Light), new Size(380, 120));
        ui.RunUntilIdle();
        Rect item = UITest.BoundsOf(ui.FindByTestId("navigation-item-1"));
        Image resting = ui.Capture();
        Pixel labelArea = resting[(int)item.X + 6, (int)item.Bottom - 6];

        Point overLabel = new(item.X + (item.Width / 2), item.Bottom - 6);
        ui.Window.Move(overLabel);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(150));
        Image hovered = ui.Capture();
        Assert.AreEqual(labelArea, hovered[(int)item.X + 6, (int)item.Bottom - 6],
            "hovering the label draws no state layer over the item");

        ui.Window.Down(overLabel);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(90));
        Image pressed = ui.Capture();
        Assert.IsGreaterThan(0, ImageComparison.Compare(hovered, pressed, 0).DifferentPixels,
            "the press is still shown, inside the indicator");
        Assert.AreEqual(labelArea, pressed[(int)item.X + 6, (int)item.Bottom - 6],
            "and not over the item's label area");
        ui.Window.Up(overLabel);
        ui.RunUntilIdle();
    }

    [TestMethod]
    public void TheBarCastsItsContainerElevation()
    {
        var selected = new Signal<int>(0);
        using UITest bar = UITest.Mount(() => Column(Spacer().Grow(),
                MaterialNavigationBar.Create(() => selected.Value, i => selected.Value = i, Entries()).Width(360),
                Spacer().Height(40))
            .Theme(MaterialTheme.Light), new Size(380, 200));
        Image shot = bar.Capture();
        Rect item = UITest.BoundsOf(bar.FindByTestId("navigation-item-0"));
        Pixel above = shot[(int)item.X + 4, (int)item.Y - 8];
        Pixel below = shot[(int)item.X + 4, (int)item.Bottom + 8];
        Assert.IsGreaterThan(6, Pixel.Distance(above, below),
            "NavigationBarTokens.ContainerElevation is Level2, so the bar casts a shadow below itself");
    }

    [TestMethod]
    public void SelectingADestinationDoesNotRebuildTheBarOrTheDrawer()
    {
        var selected = new Signal<int>(0);
        int barBuilds = 0, drawerBuilds = 0;
        Node bar = null!, drawer = null!;

        using (UITest ui = UITest.Mount(() => Column(Dynamic(() =>
            {
                barBuilds++;
                return bar = MaterialNavigationBar.Create(() => selected.Value, i => selected.Value = i, Entries());
            })), new Size(420, 200)))
        {
            ui.RunUntilIdle();
            Node firstBar = bar;
            selected.Value = 1;
            ui.RunUntilIdle();
            Assert.AreEqual(1, barBuilds, "building the bar does not track the selection");
            Assert.AreSame(firstBar, bar);
        }

        using (UITest ui = UITest.Mount(() => Column(Dynamic(() =>
            {
                drawerBuilds++;
                return drawer = MaterialNavigationDrawer.CreatePermanent(() => selected.Value, i => selected.Value = i,
                    Entries(), Text("Page"));
            })), new Size(700, 400)))
        {
            ui.RunUntilIdle();
            Node firstDrawer = drawer;
            selected.Value = 2;
            ui.RunUntilIdle();
            Assert.AreEqual(1, drawerBuilds, "building the drawer does not track the selection either");
            Assert.AreSame(firstDrawer, drawer);
        }

        var open = new Signal<bool>(false);
        int modalBuilds = 0;
        Node modal = null!;
        using (UITest ui = UITest.Mount(() => Column(Dynamic(() =>
            {
                modalBuilds++;
                return modal = MaterialNavigationDrawer.CreateModal(() => open.Value, value => open.Value = value,
                    () => selected.Value, i => selected.Value = i, Entries(), Text("Page"));
            })), new Size(700, 400)))
        {
            ui.RunUntilIdle();
            Node firstModal = modal;
            selected.Value = 1;
            ui.RunUntilIdle();
            Assert.AreEqual(1, modalBuilds, "and neither does building the modal host");
            Assert.AreSame(firstModal, modal);
        }
    }

    [TestMethod]
    public void ModalDrawerMovesFocusTrapsTabBlocksBackgroundAndRestoresFocusOnDismissal()
    {
        var open = new Signal<bool>(false);
        var selected = new Signal<int>(0);
        int backgroundActivations = 0;
        Node openButton = Text("Open navigation").Clickable(() => open.Value = true).Role(SemanticRole.Button)
            .AccessibleName("Open navigation").ClicksOnEnter();
        Node backgroundAction = Text("Background action").Clickable(() => backgroundActivations++).Role(SemanticRole.Button)
            .AccessibleName("Background action").ClicksOnEnter();
        ColumnLayout content = Column(openButton, backgroundAction);
        MaterialModalNavigationDrawerNode drawer = MaterialNavigationDrawer.CreateModal(() => open.Value,
            value => open.Value = value, () => selected.Value, i => selected.Value = i, Entries(), content,
            header: Text("Mail"));
        using UITest ui = UITest.Mount(() => drawer, new Size(480, 500));

        Assert.IsTrue(ui.Focus(openButton));
        Assert.IsTrue(ui.Press(Key.Enter), "Enter on the opening control should open the drawer");
        Assert.IsTrue(drawer.IsOpen);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        Node home = ui.FindByTestId("navigation-drawer-entry-0");
        Assert.AreEqual("Mail", ui.FindByText("Mail").Content, "the caller-owned header is mounted in the modal sheet");
        Assert.AreSame(home, ui.FocusedNode, "opening moves focus into the selected drawer destination");
        Assert.AreEqual(360, UITest.BoundsOf(drawer.DrawerSurface!).Width);

        ui.Press(Key.FromNamed(NamedKey.ArrowDown));
        Assert.AreEqual(1, selected.Value, "drawer arrow navigation changes destination selection");
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Tab, "Search").Selected);
        Assert.IsTrue(drawer.DrawerSurface!.IsAncestorOrSelf(ui.FocusedNode), "arrow traversal keeps focus inside the drawer");
        Node lateBackgroundAction = Text("Late background action").Clickable(() => backgroundActivations++)
            .Role(SemanticRole.Button).AccessibleName("Late background action").ClicksOnEnter();
        content.Add(lateBackgroundAction);
        ui.RunUntilIdle();
        ui.Tab();
        Assert.IsTrue(drawer.IsOpen, "Tab remains inside the modal drawer without a blur-triggered close");
        Assert.IsTrue(ui.FindByTestId("modal-navigation-overlay").IsAncestorOrSelf(ui.FocusedNode), "Tab stays in the modal scope after background content changes");
        Assert.AreEqual(0, backgroundActivations);

        ui.Window.Click(UITest.CenterOf(backgroundAction));
        ui.RunUntilIdle();
        Assert.AreEqual(0, backgroundActivations, "modal overlay consumes pointer input over background controls");
        ui.Window.Click(new Point(470, 250));
        Assert.IsFalse(open.Value, "scrim pointer dismisses the drawer");
        Node closingSurface = drawer.DrawerSurface!;
        drawer.SetOpen(true);
        ui.RunUntilIdle();
        Assert.IsTrue(open.Value);
        Assert.AreSame(closingSurface, drawer.DrawerSurface, "rapid reopen reuses the passive exiting sheet and its header");
        Assert.AreEqual("Mail", ui.FindByText("Mail").Content, "rapid reopen reuses the original header without reparenting it");
        Assert.IsTrue(ui.FindByTestId("modal-navigation-overlay").IsAncestorOrSelf(ui.FocusedNode), "rapid reopen moves focus into the replacement drawer");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        ui.Press(Key.Escape);
        Assert.IsFalse(open.Value);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        Assert.AreSame(openButton, ui.FocusedNode, "Escape and rapid reopen return focus to the opener when closed");

        drawer.SetOpen(true);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        Assert.AreEqual("Mail", ui.FindByText("Mail").Content, "a fully exited drawer can reopen with the same header");
        Assert.AreSame(ui.FindByTestId("navigation-drawer-entry-1"), ui.FocusedNode,
            "a full-close reopen moves focus to the selected destination");
        drawer.SetOpen(false);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        Assert.AreSame(openButton, ui.FocusedNode, "focus returns after closing the reopened drawer");
    }

    [TestMethod]
    public void ModalDrawerHeaderCanBeReusedAfterNormalAndInterruptedExit()
    {
        var open = new Signal<bool>(false);
        Node opener = MaterialButton.FilledTonal("Open", () => open.Value = true);
        MaterialModalNavigationDrawerNode drawer = MaterialNavigationDrawer.CreateModal(() => open.Value,
            value => open.Value = value, () => 0, static _ => { }, Entries(), Column(opener), header: Text("Mail"));
        using UITest ui = UITest.Mount(() => drawer, new Size(480, 500));

        Assert.IsTrue(ui.Focus(opener));
        drawer.SetOpen(true);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        Assert.AreEqual("Mail", ui.FindByText("Mail").Content);
        Assert.AreSame(ui.FindByTestId("navigation-drawer-entry-0"), ui.FocusedNode);

        drawer.SetOpen(false);
        ui.RunUntilIdle();
        Assert.IsTrue(opener.IsAncestorOrSelf(ui.FocusedNode), "focus returns to the opening control as passive exit begins");
        drawer.SetOpen(true);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        Assert.AreEqual("Mail", ui.FindByText("Mail").Content);
        Assert.AreSame(ui.FindByTestId("navigation-drawer-entry-0"), ui.FocusedNode);

        drawer.SetOpen(false);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        Assert.IsNull(drawer.DrawerSurface, "normal exit removes the passive overlay");
        Assert.IsTrue(opener.IsAncestorOrSelf(ui.FocusedNode), "focus returns to the opening control after normal exit");
        drawer.SetOpen(true);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        Assert.AreEqual("Mail", ui.FindByText("Mail").Content, "a fully exited modal reuses its header safely");
        Assert.AreSame(ui.FindByTestId("navigation-drawer-entry-0"), ui.FocusedNode);
    }

    [TestMethod]
    public void ModalDrawerSlidesFromLogicalStartAndReducedMotionSnaps()
    {
        var open = new Signal<bool>(false);
        var selected = new Signal<int>(0);
        MaterialModalNavigationDrawerNode drawer = MaterialNavigationDrawer.CreateModal(() => open.Value,
            value => open.Value = value, () => selected.Value, i => selected.Value = i, Entries(), Text("Page"));
        using UITest ui = UITest.Mount(() => Column(drawer).Direction(LayoutDirection.RightToLeft), new Size(480, 500));

        ui.Host.Clock.ReducesMotion = false;
        drawer.SetOpen(true);
        Assert.IsTrue(open.Value);
        ui.RunUntilIdle();
        ui.Window.Frame(TimeSpan.FromMilliseconds(8));
        float intermediateX = UITest.BoundsOf(drawer.DrawerSurface!).X;
        for (int i = 0; i < 3 && (intermediateX <= 120 || intermediateX >= 480); i++)
        {
            ui.Window.Frame(TimeSpan.FromMilliseconds(8));
            intermediateX = UITest.BoundsOf(drawer.DrawerSurface!).X;
        }
        Assert.IsTrue(intermediateX > 120 && intermediateX < 480, $"RTL entry should interpolate from the right edge; got x={intermediateX}");
        float entryScrimOpacity = drawer.DismissLayer!.GroupOpacity;
        Assert.IsTrue(entryScrimOpacity > 0 && entryScrimOpacity < 0.32f, $"scrim should be partway through entry; got {entryScrimOpacity}");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        Assert.AreEqual(120, UITest.BoundsOf(drawer.DrawerSurface!).X, 0.1f, "drawer settles at logical start, the right edge in RTL");

        drawer.SetOpen(false);
        ui.RunUntilIdle();
        ui.Window.Frame(TimeSpan.FromMilliseconds(8));
        Assert.IsFalse(open.Value);
        float exitX = UITest.BoundsOf(drawer.DrawerSurface!).X;
        for (int i = 0; i < 3 && (exitX <= 120 || exitX >= 480); i++)
        {
            ui.Window.Frame(TimeSpan.FromMilliseconds(8));
            exitX = UITest.BoundsOf(drawer.DrawerSurface!).X;
        }
        Assert.IsTrue(exitX > 120 && exitX < 480, $"RTL exit should interpolate toward the right edge; got x={exitX}");
        float exitScrimOpacity = drawer.DismissLayer!.GroupOpacity;
        Assert.IsTrue(exitScrimOpacity > 0 && exitScrimOpacity < 0.32f, $"scrim should be partway through exit; got {exitScrimOpacity}");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        Assert.IsNull(drawer.DrawerSurface, "reduced-motion close removes the overlay without a drawn slide-out");

        ui.Host.Clock.ReducesMotion = true;
        drawer.SetOpen(true);
        ui.RunUntilIdle();
        ui.Window.Frame(TimeSpan.FromMilliseconds(8));
        Assert.AreEqual(120, UITest.BoundsOf(drawer.DrawerSurface!).X, 0.1f, "reduced motion snaps modal entry to its final RTL bounds");
        drawer.SetOpen(false);
        ui.RunUntilIdle();
        ui.Window.Frame(TimeSpan.FromMilliseconds(8));
        Assert.IsNull(drawer.DrawerSurface, "reduced motion removes the overlay without a drawn slide-out");
    }

    [TestMethod]
    public void BarItemsCentreTheirIconAndLabelInTheirShareOfTheBar()
    {
        Node bar = MaterialNavigationBar.Create(() => 0, _ => { },
            [MaterialNavigationEntry.Destination("Home"), MaterialNavigationEntry.Destination("Search")])
            .Width(400);
        using UITest ui = UITest.Mount(() => Column(bar).Padding(20), new Size(440, 200));
        ui.RunUntilIdle();

        Rect bounds = UITest.BoundsOf(bar);
        float half = bounds.Width / 2;
        Rect home = UITest.BoundsOf(ui.FindByText("Home"));
        Rect search = UITest.BoundsOf(ui.FindByText("Search"));

        Assert.AreEqual(bounds.X + (half / 2), home.X + (home.Width / 2), 0.01f,
            "the first destination's label is centred in its half of the bar");
        Assert.AreEqual(bounds.X + half + (half / 2), search.X + (search.Width / 2), 0.01f,
            "and the second's in its own");
    }

    [TestMethod]
    public void ADrawersChosenRowTakesThePillAndTheOneItReplacedGivesItUp()
    {
        AppTheme.ReducesMotion = true;
        try
        {
            var selection = new Signal<int>(0);
            Node content = Text("Page");
            Node drawer = MaterialNavigationDrawer.CreatePermanent(() => selection.Value, v => selection.Value = v,
                [MaterialNavigationEntry.Destination("Inbox", Glyphs.Checkmark),
                 MaterialNavigationEntry.Destination("Archive", Glyphs.Checkmark)], content).TestId("drawer");
            using UITest ui = UITest.Mount(() => drawer.Theme(MaterialTheme.Light), new Size(600, 300));
            ui.RunUntilIdle();

            Pixel pill = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SecondaryContainer));
            Rect first = UITest.BoundsOf(ui.FindByTestId("navigation-drawer-entry-0"));
            Rect second = UITest.BoundsOf(ui.FindByTestId("navigation-drawer-entry-1"));
            Image before = ui.Capture();
            Assert.IsGreaterThan(200, Count(before, first, pill), "the chosen row carries the active pill");
            Assert.IsLessThan(50, Count(before, second, pill), "and the other row does not");

            ui.Click(ui.FindByTestId("navigation-drawer-entry-1"));
            ui.RunAnimations();
            Assert.AreEqual(1, selection.Value, "clicking a row chooses it");

            Image after = ui.Capture();
            Assert.IsLessThan(50, Count(after, first, pill), "the row the choice replaced gives the pill up");
            Assert.IsGreaterThan(200, Count(after, second, pill), "and the chosen row takes it");
        }
        finally
        {
            AppTheme.ReducesMotion = null;
        }
    }

    /// <summary>How many pixels of a box are the given role, which is how a destination's icon colour is read.</summary>
    private static int Count(Image shot, Rect box, Pixel colour)
    {
        int count = 0;
        for (int y = (int)box.Y; y < (int)box.Bottom; y++)
            for (int x = (int)box.X; x < (int)box.Right; x++)
                if (Pixel.Distance(shot[x, y], colour) < 24)
                    count++;
        return count;
    }

    /// <summary>The 24 dp icon box of a destination, wherever the destination keeps it.</summary>
    private static Rect IconBox(UITest ui, string testId)
    {
        foreach (Node node in Descendants(ui.FindByTestId(testId)))
        {
            Rect bounds = UITest.BoundsOf(node);
            if (Math.Abs(bounds.Width - 24) < 0.5f && Math.Abs(bounds.Height - 24) < 0.5f)
                return bounds;
        }

        throw new UITestException($"No icon box in {testId}.");
    }

    private static IEnumerable<Node> Descendants(Node node)
    {
        var found = new List<Node>();
        Collect(node);
        return found;

        void Collect(Node current)
        {
            foreach (Node child in current.Children)
            {
                found.Add(child);
                Collect(child);
            }
        }
    }

}
