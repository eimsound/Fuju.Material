using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Testing;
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
            Assert.AreEqual(MaterialNavigationBarStyles.ContainerHeight, UITest.BoundsOf(bar).Height);
        }

        Node shortBar = MaterialNavigationBar.CreateShort(() => selected.Value, i => selected.Value = i,
            Entries(), MaterialNavigationIconPosition.Start, MaterialShortNavigationArrangement.Centered);
        using UITest shortUi = UITest.Mount(() => Column(shortBar), new Size(480, 120));
        Assert.AreEqual(SemanticRole.Tab, shortUi.FindAccessible(SemanticRole.Tab, "Profile").Role);
        Assert.AreEqual(MaterialNavigationBarStyles.ShortContainerHeight, UITest.BoundsOf(shortBar).Height);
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
        Assert.AreEqual(MaterialNavigationDrawerStyles.ContainerWidth, UITest.BoundsOf(drawer).Width - UITest.BoundsOf(ui.FindByText("Page")).Width);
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
}
