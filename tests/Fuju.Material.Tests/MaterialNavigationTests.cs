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
            Node drawer = MaterialUI.DismissibleNavigationDrawer(() => open.Value, v => open.Value = v,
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
        Node page = Column(MaterialUI.TextButton("Page action", static () => { }));
        Node drawer = MaterialUI.DismissibleNavigationDrawer(() => open.Value, value => open.Value = value,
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
        Node bar = MaterialUI.NavigationBar(() => selected.Value, i => selected.Value = i, Entries());
        using (UITest ui = UITest.Mount(() => Column(bar), new Size(480, 160)))
        {
            Assert.AreEqual(SemanticRole.Navigation, ui.FindAccessible(SemanticRole.Navigation, "Primary navigation").Role);
            Assert.IsTrue(ui.FindAccessible(SemanticRole.Tab, "Home").Selected);
            Assert.IsTrue(ui.FindAccessible(SemanticRole.Tab, "Disabled").IsDisabled);
            ui.Window.Press(Key.Tab);
            ui.Window.Press(Key.FromNamed(NamedKey.ArrowRight));
            Assert.AreEqual(0, selected.Value, "an arrow key moves focus and selects nothing, as a Compose selectable does");
            Assert.AreSame(ui.FindByTestId("navigation-item-1"), ui.FocusedNode);
            ui.Window.Press(Key.FromNamed(NamedKey.ArrowDown));
            Assert.AreSame(ui.FindByTestId("navigation-item-1"), ui.FocusedNode, "a bar's destinations are a row");
            ui.Window.Press(Key.Enter);
            Assert.AreEqual(1, selected.Value);
            Assert.IsTrue(ui.FindAccessible(SemanticRole.Tab, "Search").Selected);
            Assert.AreEqual(MaterialNavigationBar.TallContainerHeight, UITest.BoundsOf(bar).Height,
                "a bar with labels takes NavigationBarTokens.TallContainerHeight");
        }

        Node shortBar = MaterialUI.ShortNavigationBar(() => selected.Value, i => selected.Value = i,
            Entries(), MaterialNavigationIconPosition.Start, MaterialShortNavigationArrangement.Centered);
        using UITest shortUi = UITest.Mount(() => Column(shortBar), new Size(480, 120));
        Assert.AreEqual(SemanticRole.Tab, shortUi.FindAccessible(SemanticRole.Tab, "Profile").Role);
        Assert.AreEqual(MaterialNavigationBar.ContainerHeight, UITest.BoundsOf(shortBar).Height);
    }

    [TestMethod]
    public void BarIndicatorGrowsWithMotionAndPointerPressProducesRippleFeedback()
    {
        var selected = new Signal<int>(0);
        Node bar = MaterialUI.NavigationBar(() => selected.Value, i => selected.Value = i, Entries());
        using UITest ui = UITest.Mount(() => Column(bar), new Size(480, 160));
        ui.Host.Clock.ReducesMotion = false;
        Node homeIndicator = ui.FindByTestId("navigation-indicator-0");
        Node searchIndicator = ui.FindByTestId("navigation-indicator-1");
        Assert.AreEqual(56, UITest.BoundsOf(homeIndicator).Width, 0.1f);
        Assert.AreEqual(0, UITest.BoundsOf(searchIndicator).Width, 0.1f);

        Assert.IsTrue(ui.Focus(ui.FindByTestId("navigation-item-0")));
        ui.Press(Key.FromNamed(NamedKey.ArrowRight));
        ui.Press(Key.Enter);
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
        Node bar = MaterialUI.NavigationBar(() => selected.Value, i => selected.Value = i, Entries());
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
        Node drawer = MaterialUI.PermanentNavigationDrawer(() => selected.Value, i => selected.Value = i,
            Entries(), Text("Page"));
        using UITest ui = UITest.Mount(() => Row(drawer), new Size(900, 500));
        Assert.AreEqual(SemanticRole.Navigation, ui.FindAccessible(SemanticRole.Navigation, "Primary navigation").Role);
        ui.Press(Key.Tab);
        ui.Press(Key.FromNamed(NamedKey.ArrowDown));
        Assert.AreEqual(0, selected.Value, "an arrow key moves focus and selects nothing, as a Compose selectable does");
        Assert.AreSame(ui.FindByTestId("navigation-drawer-entry-1"), ui.FocusedNode);
        ui.Press(Key.Enter);
        Assert.AreEqual(1, selected.Value, "Enter selects the focused destination");
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Tab, "Search").Selected);
        Assert.AreEqual(MaterialNavigationDrawer.ContainerWidth, UITest.BoundsOf(drawer).Width - UITest.BoundsOf(ui.FindByText("Page")).Width);
    }

    [TestMethod]
    public void DrawerItemIsTheIndicatorAndKeepsItsLabelInsideTheDrawer()
    {
        var selected = new Signal<int>(0);
        Node drawer = MaterialUI.PermanentNavigationDrawer(() => selected.Value, i => selected.Value = i,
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
    public void OnlyTheModalDrawerRoundsItsEndCornersAndNoDrawerCastsAShadow()
    {
        // Source: NavigationDrawer.kt: PermanentDrawerSheet and DismissibleDrawerSheet are RectangleShape; ModalDrawerSheet
        // is DrawerDefaults.shape (CornerLargeEnd) at ModalDrawerElevation Level0, passed as tonal elevation.
        var selected = new Signal<int>(0);
        Node drawer = MaterialUI.PermanentNavigationDrawer(() => selected.Value, i => selected.Value = i,
            Entries(), Text("Page"));
        using (UITest ui = UITest.Mount(() => Row(drawer).Theme(MaterialTheme.Light), new Size(900, 500)))
        {
            Image shot = ui.Capture();
            Rect sheet = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Navigation, "Primary navigation").Node!);
            Pixel drawerSurface = shot[(int)sheet.X + 20, (int)sheet.Bottom - 6];
            Assert.IsLessThan(6, Pixel.Distance(shot[(int)sheet.Right - 1, (int)sheet.Y + 1], drawerSurface),
                "a permanent drawer's end corners are square");
        }

        var open = new Signal<bool>(true);
        MaterialModalNavigationDrawerNode modal = MaterialUI.ModalNavigationDrawer(() => open.Value, v => open.Value = v,
            () => selected.Value, i => selected.Value = i, Entries(), Text("Page"));
        using UITest modalUi = UITest.Mount(() => modal.Theme(MaterialTheme.Light), new Size(900, 500));
        modalUi.Host.Clock.ReducesMotion = true;
        modalUi.RunUntilIdle();
        modalUi.AdvanceTime(TimeSpan.FromMilliseconds(800));
        Image modalShot = modalUi.Capture();
        Rect surface = UITest.BoundsOf(modal.DrawerSurface!);
        Pixel scrimmed = modalShot[(int)surface.Right + 40, (int)surface.Y + 200];
        Pixel container = modalShot[(int)surface.X + 20, (int)surface.Bottom - 6];
        Assert.IsGreaterThan(6, Pixel.Distance(container, scrimmed));
        Assert.IsLessThan(6, Pixel.Distance(modalShot[(int)surface.Right - 1, (int)surface.Y + 1], scrimmed),
            "the modal drawer's end corners are rounded by 16");
        Assert.IsLessThan(6, Pixel.Distance(modalShot[(int)surface.X + 1, (int)surface.Y + 1], container),
            "and its start corners stay square");
        Assert.AreEqual(scrimmed, modalShot[(int)surface.Right + 1, (int)surface.Y + 200],
            "the modal sheet casts no shadow on the scrim beside it");
    }

    [TestMethod]
    public void ASelectedDrawerDestinationKeepsItsPillUnderTheHoverLayerInASeededScheme()
    {
        // Source: NavigationDrawer.kt, NavigationDrawerItem: the ripple is drawn over the Surface's container, in the
        // scheme's own roles.
        Theme seeded = MaterialTheme.Expressive(Color.Hex(0x1B6E3C), ThemeVariant.Light);
        var selected = new Signal<int>(0);
        Node drawer = MaterialUI.PermanentNavigationDrawer(() => selected.Value, i => selected.Value = i,
            Entries(), Text("Page"));
        using UITest ui = UITest.Mount(() => Row(drawer).Theme(seeded), new Size(900, 500));
        ui.RunUntilIdle();
        Node first = ui.FindByTestId("navigation-drawer-entry-0");
        Node second = ui.FindByTestId("navigation-drawer-entry-1");
        Rect pill = UITest.BoundsOf(first);
        (int x, int y) = ((int)pill.Right - 60, (int)(pill.Y + 8));
        Color container = seeded.Get(MaterialColors.SecondaryContainer);
        Assert.AreEqual(Pixel.Of(container), ui.Capture()[x, y], "the selected destination is the seeded pill");

        ui.Hover(first);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        Color layer = seeded.Get(MaterialColors.OnSecondaryContainer);
        Assert.IsLessThan(3, Pixel.Distance(ui.Capture()[x, y], Pixel.Of(Blend(container, layer, MaterialStateLayer.Hover))),
            "hovering it draws 8% of its content role over the pill, not in place of it");

        Rect other = UITest.BoundsOf(second);
        (int ox, int oy) = ((int)other.Right - 60, (int)(other.Y + 8));
        Color sheet = seeded.Get(MaterialColors.Surface);
        ui.Hover(second);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        Assert.IsLessThan(3, Pixel.Distance(ui.Capture()[ox, oy],
                Pixel.Of(Blend(sheet, seeded.Get(MaterialColors.OnSurface), MaterialStateLayer.Hover))),
            "an unselected destination's layer is the sheet's content role, onSurface");
    }

    [TestMethod]
    public void AFocusedDrawerDestinationShowsTheFocusLayerOnItsPill()
    {
        var selected = new Signal<int>(0);
        Node drawer = MaterialUI.PermanentNavigationDrawer(() => selected.Value, i => selected.Value = i,
            Entries(), Text("Page"));
        using UITest ui = UITest.Mount(() => Row(drawer).Theme(MaterialTheme.Light), new Size(900, 500));
        ui.RunUntilIdle();
        Rect pill = UITest.BoundsOf(ui.FindByTestId("navigation-drawer-entry-1"));
        (int x, int y) = ((int)pill.Right - 60, (int)(pill.Y + 8));
        Pixel resting = ui.Capture()[x, y];
        ui.Press(Key.Tab);
        ui.Press(Key.FromNamed(NamedKey.ArrowDown));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        Color expected = Blend(MaterialTheme.Light.Get(MaterialColors.Surface),
            MaterialTheme.Light.Get(MaterialColors.OnSurface), MaterialStateLayer.Focus);
        Pixel focused = ui.Capture()[x, y];
        Assert.AreNotEqual(resting, focused, "keyboard focus is shown");
        Assert.IsLessThan(3, Pixel.Distance(focused, Pixel.Of(expected)), "as the 0.10 focus layer over the destination");
    }

    [TestMethod]
    public void ADisabledDrawerDestinationDimsItsContentAndADestinationShowsItsBadgeAfterItsLabel()
    {
        var selected = new Signal<int>(0);
        var count = new Signal<int>(24);
        Node drawer = MaterialUI.PermanentNavigationDrawer(() => selected.Value, i => selected.Value = i,
            [MaterialNavigationEntry.Destination("Inbox", badge: MaterialNavigationBadge.Count(() => count.Value)),
             MaterialNavigationEntry.Destination("Archive"),
             MaterialNavigationEntry.Destination("Spam", isEnabled: false)], Text("Page"));
        using UITest ui = UITest.Mount(() => Row(drawer), new Size(900, 500));
        // Ours: the reference's NavigationDrawerItem has no enabled parameter; a disabled destination's content is at
        // the disabled opacity the other navigation items use, and its neighbours' is not.
        Assert.AreEqual(MaterialStateLayer.Disabled, ui.FindByText("Spam").Parent!.GroupOpacity, 0.001f);
        Assert.AreEqual(1f, ui.FindByText("Archive").Parent!.GroupOpacity, 0.001f);
        Rect item = UITest.BoundsOf(ui.FindByTestId("navigation-drawer-entry-0"));
        Rect label = UITest.BoundsOf(ui.FindByText("Inbox"));
        Rect badge = UITest.BoundsOf(ui.FindByText("24"));
        Assert.AreEqual(item.X + 16, label.X, 0.5f, "a destination without an icon starts its label 16 in");
        Assert.AreEqual(item.Right - 24, badge.Right, 0.5f, "the badge ends 24 before the destination's end");
        Assert.IsGreaterThanOrEqualTo(label.Right + 12 - 0.5f, badge.X, "12 after the label");
        count.Value = 7;
        ui.RunUntilIdle();
        Assert.IsNotNull(ui.FindByText("7"), "the badge follows its count");
    }

    [TestMethod]
    public void DraggingAModalDrawerOpensAndClosesItByPositionInBothDirections()
    {
        foreach (LayoutDirection direction in new[] { LayoutDirection.LeftToRight, LayoutDirection.RightToLeft })
        {
            var open = new Signal<bool>(false);
            var selected = new Signal<int>(0);
            int sign = direction == LayoutDirection.LeftToRight ? 1 : -1;
            MaterialModalNavigationDrawerNode drawer = MaterialUI.ModalNavigationDrawer(() => open.Value,
                v => open.Value = v, () => selected.Value, i => selected.Value = i, Entries(),
                Stack(Text("Page")).Width(900).Height(500));
            using UITest ui = UITest.Mount(() => drawer.Direction(direction), new Size(900, 500));
            ui.RunUntilIdle();
            var start = new Point(450, 250);

            // Released short of half way, the drawer goes back.
            ui.Window.Move(start); ui.Window.Down(start);
            ui.Window.Move(new Point(450 + (sign * 10), 250));
            ui.Window.Move(new Point(450 + (sign * 110), 250));
            ui.RunUntilIdle();
            Assert.IsNotNull(drawer.DrawerSurface, "the sheet follows the drag before the drawer is open");
            Rect dragged = UITest.BoundsOf(drawer.DrawerSurface!);
            float visible = direction == LayoutDirection.LeftToRight ? dragged.Right : 900 - dragged.X;
            Assert.AreEqual(100, visible, 1f, $"{direction}: the sheet has come out as far as the pointer moved");
            ui.Window.Up(new Point(450 + (sign * 110), 250));
            Assert.IsFalse(open.Value, "100 of 360 is short of the 0.5 positional threshold");
            ui.AdvanceTime(TimeSpan.FromMilliseconds(400));
            Assert.IsNull(drawer.DrawerSurface, "and the sheet has settled closed and left");

            // Released past half way, it opens.
            ui.Window.Move(start); ui.Window.Down(start);
            ui.Window.Move(new Point(450 + (sign * 10), 250));
            ui.Window.Move(new Point(450 + (sign * 210), 250));
            ui.Window.Up(new Point(450 + (sign * 210), 250));
            Assert.IsTrue(open.Value, "200 of 360 is past the threshold");
            ui.AdvanceTime(TimeSpan.FromMilliseconds(400));
            Rect opened = UITest.BoundsOf(drawer.DrawerSurface!);
            Assert.AreEqual(direction == LayoutDirection.LeftToRight ? 0 : 540, opened.X, 0.5f);
            Assert.IsTrue(drawer.DrawerSurface!.IsAncestorOrSelf(ui.FocusedNode), "an opened drawer takes focus");

            // Dragged back past half way from the scrim, it closes.
            var scrim = new Point(direction == LayoutDirection.LeftToRight ? 700 : 200, 250);
            ui.Window.Move(scrim); ui.Window.Down(scrim);
            ui.Window.Move(new Point(scrim.X - (sign * 10), 250));
            ui.Window.Move(new Point(scrim.X - (sign * 210), 250));
            ui.Window.Up(new Point(scrim.X - (sign * 210), 250));
            Assert.IsFalse(open.Value, "dragged back past the threshold, it closes");
            ui.AdvanceTime(TimeSpan.FromMilliseconds(400));
            Assert.IsNull(drawer.DrawerSurface);
        }
    }

    [TestMethod]
    public void AModalDrawerWithGesturesDisabledIgnoresDragsAndItsScrim()
    {
        var open = new Signal<bool>(false);
        var selected = new Signal<int>(0);
        MaterialModalNavigationDrawerNode drawer = MaterialUI.ModalNavigationDrawer(() => open.Value,
            v => open.Value = v, () => selected.Value, i => selected.Value = i, Entries(),
            Stack(Text("Page")).Width(900).Height(500), gesturesEnabled: false);
        using UITest ui = UITest.Mount(() => drawer, new Size(900, 500));
        var start = new Point(450, 250);
        ui.Window.Move(start); ui.Window.Down(start);
        ui.Window.Move(new Point(700, 250)); ui.Window.Up(new Point(700, 250));
        Assert.IsFalse(open.Value);
        open.Value = true;
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        ui.Click(drawer.DismissLayer!);
        Assert.IsTrue(open.Value, "the scrim dismisses only while gestures are enabled");
    }

    [TestMethod]
    public void DraggingADismissibleDrawerMovesThePageAndSettlesOnTheNearerAnchor()
    {
        var open = new Signal<bool>(false);
        var selected = new Signal<int>(0);
        Node page = Stack(Text("Page")).Width(900).Height(500);
        Node drawer = MaterialUI.DismissibleNavigationDrawer(() => open.Value, v => open.Value = v,
            () => selected.Value, i => selected.Value = i, Entries(), page);
        using UITest ui = UITest.Mount(() => drawer, new Size(900, 500));
        ui.RunUntilIdle();
        var start = new Point(450, 250);
        ui.Window.Move(start); ui.Window.Down(start);
        ui.Window.Move(new Point(460, 250));
        ui.Window.Move(new Point(560, 250));
        ui.RunUntilIdle();
        Assert.AreEqual(100, UITest.BoundsOf(page).X, 1f, "the page follows the drag");
        ui.Window.Up(new Point(560, 250));
        Assert.IsFalse(open.Value);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(400));
        Assert.AreEqual(0, UITest.BoundsOf(page).X, 0.5f, "short of half way, it settles closed");

        ui.Window.Move(start); ui.Window.Down(start);
        ui.Window.Move(new Point(460, 250));
        ui.Window.Move(new Point(660, 250));
        ui.Window.Up(new Point(660, 250));
        Assert.IsTrue(open.Value, "past half way, it opens");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(400));
        Assert.AreEqual(360, UITest.BoundsOf(page).X, 0.5f);
    }

    private static Color Blend(Color under, Color over, float opacity) => new(
        under.R + ((over.R - under.R) * opacity),
        under.G + ((over.G - under.G) * opacity),
        under.B + ((over.B - under.B) * opacity), 1);

    [TestMethod]
    public void BarIndicationStaysInsideTheIndicatorRatherThanTheWholeItem()
    {
        var selected = new Signal<int>(0);
        using var ui = UITest.Mount(() => Column(MaterialUI.NavigationBar(() => selected.Value, i => selected.Value = i,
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
    public void NeitherBarCastsAShadow()
    {
        // Source: NavigationBar.kt, NavigationBarDefaults.Elevation is Level0 and tonal; ShortNavigationBar passes none.
        var selected = new Signal<int>(0);
        foreach (bool shortBar in new[] { false, true })
        {
            using UITest bar = UITest.Mount(() => Column(Spacer().Grow(),
                    (shortBar
                        ? MaterialUI.ShortNavigationBar(() => selected.Value, i => selected.Value = i, Entries())
                        : MaterialUI.NavigationBar(() => selected.Value, i => selected.Value = i, Entries())).Width(360),
                    Spacer().Height(40))
                .Theme(MaterialTheme.Light), new Size(380, 200));
            Image shot = bar.Capture();
            Rect item = UITest.BoundsOf(bar.FindByTestId("navigation-item-0"));
            Assert.AreEqual(shot[(int)item.X + 4, (int)item.Y - 8], shot[(int)item.X + 4, (int)item.Bottom + 3],
                "the page below the bar is the page above it");
        }
    }

    [TestMethod]
    public void TheStandardBarsItemsAreLaidOutAsNavigationBarItemLayoutDoes()
    {
        var selected = new Signal<int>(0);
        Node bar = MaterialUI.NavigationBar(() => selected.Value, i => selected.Value = i, Entries()[..3]).Width(424);
        using UITest ui = UITest.Mount(() => Column(bar).AlignItems(Align.Start), new Size(480, 160));
        ui.RunUntilIdle();
        Rect first = UITest.BoundsOf(ui.FindByTestId("navigation-item-0"));
        Rect second = UITest.BoundsOf(ui.FindByTestId("navigation-item-1"));
        Assert.AreEqual(80, first.Height, 0.1f, "an item is NavigationBarHeight tall");
        Assert.AreEqual(136, first.Width, 0.1f, "three items share the bar less two 8 dp spaces");
        Assert.AreEqual(first.Right + 8, second.X, 0.1f, "NavigationBarItemHorizontalPadding between items");
        Rect indicator = UITest.BoundsOf(ui.FindByTestId("navigation-indicator-0"));
        Rect label = UITest.BoundsOf(ui.FindByText("Home"));
        Assert.AreEqual(12, indicator.Y - first.Y, 0.1f, "the 80 dp item centres 48 dp of content: 16 above the icon");
        Assert.AreEqual(32, indicator.Height, 0.1f);
        Assert.AreEqual(indicator.Bottom + 4, label.Y, 0.1f, "NavigationBarIndicatorToLabelPadding");
    }

    [TestMethod]
    public void AHiddenLabelMovesWithItsIconAsTheSelectionArrives()
    {
        var selected = new Signal<int>(0);
        Node bar = MaterialUI.NavigationBar(() => selected.Value, i => selected.Value = i, Entries(),
            alwaysShowLabel: false).Width(416);
        using UITest ui = UITest.Mount(() => Column(bar).AlignItems(Align.Start), new Size(480, 160));
        ui.Host.Clock.ReducesMotion = false;
        ui.RunUntilIdle();
        Rect item = UITest.BoundsOf(ui.FindByTestId("navigation-item-1"));
        Rect restingIndicator = UITest.BoundsOf(ui.FindByTestId("navigation-indicator-1"));
        Rect restingLabel = UITest.BoundsOf(ui.FindByText("Search"));
        Assert.AreEqual(24, restingIndicator.Y - item.Y, 0.1f, "an unselected icon is centred: 12 below its selected place");
        Assert.AreEqual(60, restingLabel.Y - item.Y, 0.1f, "and its hidden label sits the same 12 below its own");
        selected.Value = 1;
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        Assert.AreEqual(12, UITest.BoundsOf(ui.FindByTestId("navigation-indicator-1")).Y - item.Y, 0.1f);
        Assert.AreEqual(48, UITest.BoundsOf(ui.FindByText("Search")).Y - item.Y, 0.1f);
    }

    [TestMethod]
    public void TheShortBarsStartIconPillWrapsItsIconAndLabelInTheActiveIconsRole()
    {
        var selected = new Signal<int>(0);
        Node bar = MaterialUI.ShortNavigationBar(() => selected.Value, i => selected.Value = i, Entries()[..3],
            MaterialNavigationIconPosition.Start).Width(480);
        using UITest ui = UITest.Mount(() => Column(bar).AlignItems(Align.Start).Theme(MaterialTheme.Light), new Size(480, 160));
        ui.RunUntilIdle();
        Rect item = UITest.BoundsOf(ui.FindByTestId("navigation-item-0"));
        Rect indicator = UITest.BoundsOf(ui.FindByTestId("navigation-indicator-0"));
        Rect label = UITest.BoundsOf(ui.FindByText("Home"));
        Assert.AreEqual(64, item.Height, 0.1f);
        Assert.AreEqual(40, indicator.Height, 0.1f, "NavigationBarHorizontalItemTokens.ActiveIndicatorHeight");
        Assert.AreEqual(24 + 4 + label.Width + 32, indicator.Width, 0.5f,
            "the pill is the icon, 4, the label, and 16 on each side");
        Assert.AreEqual(indicator.Right - 16, label.Right, 0.5f, "the label is inside the pill");
        Assert.AreEqual(item.X + (item.Width / 2), indicator.X + (indicator.Width / 2), 0.5f, "centred in the item");
        Assert.IsGreaterThan(8, Count(ui.Capture(), label, Pixel.Of(MaterialTheme.Light.Get(MaterialColors.OnSecondaryContainer))),
            "the selected label beside a start icon is selectedTextColorStartIconPosition, the active icon's role");
    }

    [TestMethod]
    public void TheShortBarsTopIconItemAndCenteredArrangementFollowShortNavigationBar()
    {
        var selected = new Signal<int>(0);
        Node top = MaterialUI.ShortNavigationBar(() => selected.Value, i => selected.Value = i, Entries()[..3]).Width(480);
        using (UITest ui = UITest.Mount(() => Column(top).AlignItems(Align.Start), new Size(480, 160)))
        {
            ui.RunUntilIdle();
            Rect item = UITest.BoundsOf(ui.FindByTestId("navigation-item-0"));
            Rect indicator = UITest.BoundsOf(ui.FindByTestId("navigation-indicator-0"));
            Assert.AreEqual(160, item.Width, 0.1f, "equal weight: the bar's width over its items");
            Assert.AreEqual(6, indicator.Y - item.Y, 0.1f, "TopIconItemVerticalPadding above the indicator");
            Assert.AreEqual(indicator.Bottom + 4, UITest.BoundsOf(ui.FindByText("Home")).Y, 0.1f,
                "TopIconIndicatorToLabelPadding");
        }

        Node centered = MaterialUI.ShortNavigationBar(() => selected.Value, i => selected.Value = i, Entries()[..3],
            MaterialNavigationIconPosition.Start, MaterialShortNavigationArrangement.Centered).Width(1000);
        using UITest centeredUi = UITest.Mount(() => Column(centered).AlignItems(Align.Start), new Size(1000, 160));
        centeredUi.RunUntilIdle();
        Rect bar = UITest.BoundsOf(centered);
        Assert.AreEqual(1000, bar.Width, 0.1f, "the centered bar still fills its width");
        Rect first = UITest.BoundsOf(centeredUi.FindByTestId("navigation-item-0"));
        Rect last = UITest.BoundsOf(centeredUi.FindByTestId("navigation-item-2"));
        // Source: calculateCenteredContentHorizontalPadding: ((100 - 10 * (3 + 3)) / 2) % of 1000 is 200 each side.
        Assert.AreEqual(200, first.X, 0.5f);
        Assert.AreEqual(200, first.Width, 0.5f, "each item is an equal share of what the padding leaves");
        Assert.AreEqual(800, last.Right, 0.5f);
    }

    [TestMethod]
    public void ABarDestinationsStateLayerIsTheBarsContentRoleAndADisabledOneKeepsItsIndicator()
    {
        var selected = new Signal<int>(3);
        Node bar = MaterialUI.NavigationBar(() => selected.Value, i => selected.Value = i, Entries()).Width(480);
        using UITest ui = UITest.Mount(() => Column(bar).AlignItems(Align.Start).Theme(MaterialTheme.Light), new Size(480, 160));
        ui.RunUntilIdle();
        // Source: NavigationBarItemDefaults.colors: only the icon and the label are dimmed for a disabled destination.
        Rect disabledIndicator = UITest.BoundsOf(ui.FindByTestId("navigation-indicator-3"));
        Assert.AreEqual(Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SecondaryContainer)),
            ui.Capture()[(int)disabledIndicator.X + 6, (int)(disabledIndicator.Y + 16)],
            "a selected, disabled destination's indicator is drawn at full strength");

        Node search = ui.FindByTestId("navigation-item-1");
        Rect item = UITest.BoundsOf(search);
        (int x, int y) = ((int)(item.X + (item.Width / 2) - 22), (int)(item.Y + 28));
        ui.Hover(search);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        Color expected = Blend(MaterialTheme.Light.Get(MaterialColors.SurfaceContainer),
            MaterialTheme.Light.Get(MaterialColors.OnSurface), MaterialStateLayer.Hover);
        Assert.IsLessThan(3, Pixel.Distance(ui.Capture()[x, y], Pixel.Of(expected)),
            "ripple() resolves the bar's content colour, onSurface, not the destination's icon colour");
    }

    [TestMethod]
    public void ABarDestinationWearsItsBadgeOnItsIcon()
    {
        var selected = new Signal<int>(0);
        Node bar = MaterialUI.NavigationBar(() => selected.Value, i => selected.Value = i,
            [MaterialNavigationEntry.Destination("Home", badge: MaterialNavigationBadge.Count(3)),
             MaterialNavigationEntry.Destination("Search", badge: MaterialNavigationBadge.Dot)]).Width(416);
        using UITest ui = UITest.Mount(() => Column(bar).AlignItems(Align.Start), new Size(480, 160));
        ui.RunUntilIdle();
        Rect item = UITest.BoundsOf(ui.FindByTestId("navigation-item-0"));
        Rect badge = UITest.BoundsOf(ui.FindByText("3").Parent!); // The badge is the container around its centred text.
        float iconRight = item.X + (item.Width / 2) + 12;
        Assert.IsTrue(badge.X < iconRight && badge.Right > iconRight - 1, "the badge sits on the icon's top-end corner");
        Assert.IsLessThan(item.Y + 28, badge.Y, "above the icon's middle");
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
                return bar = MaterialUI.NavigationBar(() => selected.Value, i => selected.Value = i, Entries());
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
                return drawer = MaterialUI.PermanentNavigationDrawer(() => selected.Value, i => selected.Value = i,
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
                return modal = MaterialUI.ModalNavigationDrawer(() => open.Value, value => open.Value = value,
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
        MaterialModalNavigationDrawerNode drawer = MaterialUI.ModalNavigationDrawer(() => open.Value,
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
        Assert.AreEqual(0, selected.Value, "an arrow key moves focus without selecting");
        ui.Press(Key.Enter);
        Assert.AreEqual(1, selected.Value, "Enter selects the focused destination");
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
        Node opener = MaterialUI.FilledTonalButton("Open", () => open.Value = true);
        MaterialModalNavigationDrawerNode drawer = MaterialUI.ModalNavigationDrawer(() => open.Value,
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
        MaterialModalNavigationDrawerNode drawer = MaterialUI.ModalNavigationDrawer(() => open.Value,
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
        Node bar = MaterialUI.NavigationBar(() => 0, _ => { },
            [MaterialNavigationEntry.Destination("Home"), MaterialNavigationEntry.Destination("Search")])
            .Width(400);
        using UITest ui = UITest.Mount(() => Column(bar).Padding(20), new Size(440, 200));
        ui.RunUntilIdle();

        Rect bounds = UITest.BoundsOf(bar);
        // Source: NavigationBar.kt: the items share the row less its 8 dp spacing.
        float share = (bounds.Width - 8) / 2;
        Rect home = UITest.BoundsOf(ui.FindByText("Home"));
        Rect search = UITest.BoundsOf(ui.FindByText("Search"));

        Assert.AreEqual(bounds.X + (share / 2), home.X + (home.Width / 2), 0.01f,
            "the first destination's label is centred in its share of the bar");
        Assert.AreEqual(bounds.X + share + 8 + (share / 2), search.X + (search.Width / 2), 0.01f,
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
            Node drawer = MaterialUI.PermanentNavigationDrawer(() => selection.Value, v => selection.Value = v,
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
