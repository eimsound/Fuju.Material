using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialNavigationRailTests
{
    [TestMethod]
    public void ModalRailEscapeAndOutsideClickBlockBackgroundAndRestoreFocusInBothDirections()
    {
        bool? priorMotion = AppTheme.ReducesMotion;
        AppTheme.ReducesMotion = true;
        try
        {
        foreach (LayoutDirection direction in new[] { LayoutDirection.LeftToRight, LayoutDirection.RightToLeft })
        {
            MaterialModalNavigationRailSession? session = null;
            int backgroundClicks = 0;
            Node trigger = Stack(Text("Open")).Focusable().Clickable(() => session = MaterialUI.ModalNavigationRail(
                WindowHost.Current!, () => 0, _ => { }, [MaterialNavigationRailEntry.Destination("Home")]));
            Node background = Stack(Text("Background")).Width(96).Height(96).Focusable().Clickable(() => backgroundClicks++);
            using UITest ui = UITest.Mount(() => Row(trigger, Spacer().Grow(), background).Direction(direction), new Size(500, 360));
            ui.Host.Direction = direction;
            ui.RunUntilIdle();
            var backgroundBounds = UITest.BoundsOf(background);
            var point = new Point(backgroundBounds.X + backgroundBounds.Width / 2, backgroundBounds.Y + backgroundBounds.Height / 2);
            ui.Window.Move(point); ui.Window.Down(point); ui.Window.Up(point); ui.RunUntilIdle();
            Assert.AreEqual(1, backgroundClicks, $"background baseline point {point}, bounds {backgroundBounds}");
            backgroundClicks = 0;
            ui.Focus(trigger); ui.Click(trigger);
            Assert.IsTrue(session!.IsOpen);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
            var firstScrimBounds = UITest.BoundsOf(ui.FindByTestId("material-modal-navigation-rail-scrim"));
            var railBounds = UITest.BoundsOf(ui.FindByTestId("material-modal-navigation-rail-panel"));
            Assert.AreEqual(500f, firstScrimBounds.Width, 1, $"scrim {firstScrimBounds}");
            Assert.AreEqual(direction == LayoutDirection.LeftToRight ? 0 : 280, railBounds.X, 1,
                $"panel {railBounds}, scrim {firstScrimBounds}, background {backgroundBounds}");
            Assert.IsNotNull(ui.FindAccessible(SemanticRole.Tab, "Home").Node);
            Assert.IsTrue(ui.Press(Key.Escape));
            Assert.IsFalse(session.IsOpen);
            Assert.IsTrue(trigger.IsFocused);
            ui.Click(trigger);
            Assert.IsTrue(session!.IsOpen);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
            var scrimBounds = UITest.BoundsOf(ui.FindByTestId("material-modal-navigation-rail-scrim"));
            var panelBounds = UITest.BoundsOf(ui.FindByTestId("material-modal-navigation-rail-panel"));
            Assert.IsTrue(point.X >= scrimBounds.X && point.X <= scrimBounds.Right && point.Y >= scrimBounds.Y && point.Y <= scrimBounds.Bottom,
                $"point={point}, scrim=({scrimBounds.X},{scrimBounds.Y},{scrimBounds.Width},{scrimBounds.Height})");
            Assert.IsFalse(point.X >= panelBounds.X && point.X <= panelBounds.Right && point.Y >= panelBounds.Y && point.Y <= panelBounds.Bottom,
                $"point={point}, panel=({panelBounds.X},{panelBounds.Y},{panelBounds.Width},{panelBounds.Height})");
            ui.Window.Move(point); ui.Window.Down(point); ui.Window.Up(point); ui.RunUntilIdle();
            Assert.IsFalse(session.IsOpen);
            Assert.AreEqual(0, backgroundClicks);
            Assert.IsTrue(trigger.IsFocused);
        }
        }
        finally { AppTheme.ReducesMotion = priorMotion; }
    }

    [TestMethod]
    public void ModalRailAnimatesFromLogicalStartRetainsModalDuringExitAndReopensSameRail()
    {
        AppTheme.ReducesMotion = false;
        try
        {
            foreach (LayoutDirection direction in new[] { LayoutDirection.LeftToRight, LayoutDirection.RightToLeft })
            {
                MaterialModalNavigationRailSession? session = null;
                int backgroundClicks = 0;
                Node trigger = Stack(Text("Open")).Focusable().Clickable(() => session ??= MaterialUI.ModalNavigationRail(
                    WindowHost.Current!, () => 0, _ => { }, [MaterialNavigationRailEntry.Destination("Home")]));
                Node background = Stack(Text("Background")).Width(96).Height(96).Focusable().Clickable(() => backgroundClicks++);
                using UITest ui = UITest.Mount(() => Row(trigger, Spacer().Grow(), background).Direction(direction), new Size(500, 360));
                ui.Host.Direction = direction; ui.Host.Clock.ReducesMotion = false; ui.RunUntilIdle();
                var point = new Point(UITest.BoundsOf(background).X + 48, UITest.BoundsOf(background).Y + 48);
                ui.Click(trigger);
                var panel = ui.FindByTestId("material-modal-navigation-rail-panel");
                var startX = direction == LayoutDirection.LeftToRight ? -220 : 500;
                Assert.AreEqual(startX, UITest.BoundsOf(panel).X, 1, "the entering panel starts beyond the logical start edge");
                ui.AdvanceTime(TimeSpan.FromMilliseconds(70));
                float middleX = UITest.BoundsOf(panel).X;
                Assert.IsTrue(direction == LayoutDirection.LeftToRight ? middleX > startX && middleX < 0 : middleX > 280 && middleX < startX,
                    $"expected intermediate panel position, got {middleX}");
                ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
                Assert.AreEqual(direction == LayoutDirection.LeftToRight ? 0 : 280, UITest.BoundsOf(panel).X, 1);
                session!.Close();
                ui.AdvanceTime(TimeSpan.FromMilliseconds(70));
                Assert.IsFalse(trigger.IsFocused, "focus remains in the modal until exit completes");
                Assert.IsNotNull(ui.FindByTestId("material-modal-navigation-rail-scrim"), "exit overlay keeps its modal scrim mounted");
                ui.Window.Move(point); ui.Window.Down(point); ui.Window.Up(point); ui.RunUntilIdle();
                Assert.AreEqual(0, backgroundClicks, "the exiting modal still intercepts background input");
                session.Reopen();
                Assert.IsTrue(session.IsOpen);
                Assert.AreSame(panel, ui.FindByTestId("material-modal-navigation-rail-panel"), "reopen retains the mounted rail");
                ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
                Assert.AreEqual(direction == LayoutDirection.LeftToRight ? 0 : 280, UITest.BoundsOf(panel).X, 1);
                session.Dispose();
                Assert.IsTrue(trigger.IsFocused);
            }
        }
        finally { AppTheme.ReducesMotion = null; }
    }

    [TestMethod]
    public void ModalRailScrimPixelsAnimateAndReducedMotionAndDisposeFinishSafely()
    {
        AppTheme.ReducesMotion = false;
        try
        {
            MaterialModalNavigationRailSession? session = null;
            Node trigger = Stack(Text("Open")).Focusable().Clickable(() => session ??= MaterialUI.ModalNavigationRail(
                WindowHost.Current!, () => 0, _ => { }, [MaterialNavigationRailEntry.Destination("Home")]));
            using var ui = UITest.Mount(() => Row(trigger, Spacer().Grow(), Stack(Text("Behind")).Width(96).Height(96)), new Size(500, 360));
            ui.Host.Clock.ReducesMotion = false;
            ui.Click(trigger);
            Image start = ui.Capture();
            ui.AdvanceTime(TimeSpan.FromMilliseconds(70));
            Image middle = ui.Capture();
            ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
            Image end = ui.Capture();
            Pixel startPixel = start[450, 300], middlePixel = middle[450, 300], endPixel = end[450, 300];
            Assert.AreNotEqual(startPixel, middlePixel, "scrim point changes at entry midpoint");
            Assert.AreNotEqual(middlePixel, endPixel, "scrim point changes from midpoint to fully dimmed");
            Assert.AreNotEqual(startPixel, endPixel, "scrim point differs between entry endpoints");
            session!.Close();
            ui.AdvanceTime(TimeSpan.FromMilliseconds(70));
            Pixel exitPixel = ui.Capture()[450, 300];
            Assert.AreNotEqual(endPixel, exitPixel, "scrim point changes at exit midpoint");
            session.Dispose();
            ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
            Assert.IsTrue(trigger.IsFocused, "disposing during exit restores focus once and stale completion cannot remove/refocus later");

            session = null;
            ui.Host.Clock.ReducesMotion = true;
            ui.Click(trigger);
            Assert.AreEqual(0, UITest.BoundsOf(ui.FindByTestId("material-modal-navigation-rail-panel")).X, .1f,
                "reduced motion places the panel at its final position on the first frame");
            session!.Close();
            Assert.IsTrue(trigger.IsFocused, "reduced-motion close removes the overlay and restores focus synchronously");
            Assert.IsFalse(session.IsOpen);
        }
        finally { AppTheme.ReducesMotion = null; }
    }

    [TestMethod]
    public void AnimatedRailRetargetsItsWidthWithoutReplacingFocusedDestination()
    {
        AppTheme.ReducesMotion = false;
        try
        {
            var expanded = new Signal<bool>(false);
            var selected = new Signal<int>(0);
            Node rail = MaterialUI.AnimatedNavigationRail(() => expanded.Value, () => selected.Value,
                i => selected.Value = i, [MaterialNavigationRailEntry.Destination("Home"),
                    MaterialNavigationRailEntry.Destination("Library")]);
            using UITest ui = UITest.Mount(() => Row(rail), new Size(420, 320));
            Node item = ui.FindAccessible(SemanticRole.Tab, "Home").Node!;
            ui.Focus(item);
            Assert.IsTrue(item.IsFocused);
            expanded.Value = true;
            ui.AdvanceTime(TimeSpan.FromMilliseconds(70));
            float middle = UITest.BoundsOf(rail).Width;
            Assert.IsTrue(middle > MaterialNavigationRail.CollapsedWidth && middle < MaterialNavigationRail.ExpandedWidth,
                $"width should be between endpoints during expansion; got {middle}");
            Assert.AreSame(item, ui.FindAccessible(SemanticRole.Tab, "Home").Node);
            Assert.IsTrue(item.IsFocused);
            expanded.Value = false;
            ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
            Assert.AreEqual(MaterialNavigationRail.CollapsedWidth, UITest.BoundsOf(rail).Width, 0.1f);
            Assert.IsTrue(item.IsFocused);
            ui.Host.Clock.ReducesMotion = true;
            expanded.Value = true;
            ui.RunUntilIdle();
            Assert.AreEqual(MaterialNavigationRail.ExpandedWidth, UITest.BoundsOf(rail).Width, 0.1f);
            Assert.IsTrue(item.IsFocused);
        }
        finally { AppTheme.ReducesMotion = null; }
    }

    [TestMethod]
    public void AnimatedRail320WidthContinuesMorphingItemsAndMirrorsInRtl()
    {
        AppTheme.ReducesMotion = false;
        try
        {
            var expanded = new Signal<bool>(false);
            var selected = new Signal<int>(0);
            Node rail = MaterialUI.AnimatedNavigationRail(() => expanded.Value, () => selected.Value,
                i => selected.Value = i, [MaterialNavigationRailEntry.Destination("Home"),
                    MaterialNavigationRailEntry.Destination("Library")], expandedWidth: 320);
            using UITest ui = UITest.Mount(() => Row(rail).Direction(LayoutDirection.RightToLeft), new Size(400, 300));
            Node item = ui.FindAccessible(SemanticRole.Tab, "Home").Node!;
            Node label = ui.FindByText("Home");
            Node indicator = item.Children[0];
            expanded.Value = true;
            // WideNavigationRail.kt animates the non-modal rail on DefaultSpatial, which is slower than FastSpatial.
            ui.AdvanceTime(TimeSpan.FromMilliseconds(160));
            float width = UITest.BoundsOf(rail).Width;
            float itemWidth = UITest.BoundsOf(item).Width;
            Assert.IsGreaterThan(220, width);
            Assert.IsLessThan(320, width, "rail is still between endpoints");
            Assert.AreEqual(400 - width, UITest.BoundsOf(rail).X, 1f, "the rail mirrors to the RTL start edge");
            Assert.IsTrue(UITest.BoundsOf(label).X >= UITest.BoundsOf(rail).X &&
                UITest.BoundsOf(label).Right <= UITest.BoundsOf(rail).Right,
                "label remains inside the rail viewport");
            ui.AdvanceTime(TimeSpan.FromMilliseconds(1000));
            Assert.AreEqual(320, UITest.BoundsOf(rail).Width, 0.1f);
            Assert.IsTrue(UITest.BoundsOf(label).Right <= UITest.BoundsOf(rail).Right);
            Assert.AreEqual(56, UITest.BoundsOf(indicator).Height, .1f);

            expanded.Value = false;
            ui.AdvanceTime(TimeSpan.FromMilliseconds(700));
            Node library = ui.FindAccessible(SemanticRole.Tab, "Library").Node!;
            Node libraryLabel = ui.FindByText("Library");
            Rect labelBounds = UITest.BoundsOf(libraryLabel);
            Rect pillBounds = UITest.BoundsOf(library.Children[3]);
            Point center = UITest.CenterOf(library);
            var resting = ui.Capture();
            ui.Window.Move(center);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(60));
            var hovered = ui.Capture();
            Assert.IsGreaterThan(0, ImageComparison.Compare(resting, hovered, 0).DifferentPixels,
                "the unselected destination still paints its hover state layer");
            Assert.AreEqual(0, DifferentPixelsWithin(resting, hovered, labelBounds),
                "hover pixels stay inside the pill and do not tint the persistent label");
            ui.Window.Down(center);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(90));
            var pressed = ui.Capture();
            Assert.IsGreaterThan(0, ImageComparison.Compare(hovered, pressed, 0).DifferentPixels,
                "the ripple remains clipped to the destination pill while pressed");
            Assert.AreEqual(0, DifferentPixelsWithin(hovered, pressed, labelBounds),
                "press ripple does not cover the label layer");
            ui.Window.Up(center);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
            Assert.AreEqual(1, selected.Value);
            var selectedFrame = ui.Capture();
            Assert.IsGreaterThan(0, ImageComparison.Compare(pressed, selectedFrame, 0).DifferentPixels,
                "selection transfers the animated indicator to the other destination");
            Assert.IsGreaterThan(0, DifferentPixelsWithin(pressed, selectedFrame, pillBounds),
                "selected token pixels appear in the transferred pill bounds");
        }
        finally { AppTheme.ReducesMotion = null; }
    }

    private static int DifferentPixelsWithin(Image a, Image b, Rect rect)
    {
        int count = 0;
        int left = Math.Clamp((int)MathF.Floor(rect.Left), 0, a.Width);
        int top = Math.Clamp((int)MathF.Floor(rect.Top), 0, a.Height);
        int right = Math.Clamp((int)MathF.Ceiling(rect.Right), 0, a.Width);
        int bottom = Math.Clamp((int)MathF.Ceiling(rect.Bottom), 0, a.Height);
        for (int y = top; y < bottom; y++)
            for (int x = left; x < right; x++)
                if (a[x, y] != b[x, y]) count++;
        return count;
    }

    [TestMethod]
    public void AnimatedRailKeepsScrolledFocusedSelectionAcrossExpandCollapse()
    {
        AppTheme.ReducesMotion = false;
        try
        {
            var expanded = new Signal<bool>(false);
            var selected = new Signal<int>(10);
            MaterialNavigationRailEntry[] entries = [.. Enumerable.Range(0, 12)
                .Select(i => MaterialNavigationRailEntry.Destination($"Page {i}"))];
            Node rail = MaterialUI.AnimatedNavigationRail(() => expanded.Value, () => selected.Value,
                i => selected.Value = i, entries, expandedWidth: 320);
            using UITest ui = UITest.Mount(() => Row(rail), new Size(400, 240));
            var scroll = (ScrollViewNode)ui.Find<Node>(node => node is ScrollViewNode)!;
            ui.Scroll(scroll, 0, 250);
            ui.RunUntilIdle();
            Node focused = ui.FindAccessible(SemanticRole.Tab, "Page 10").Node!;
            Assert.IsTrue(ui.Focus(focused));
            float before = scroll.ScrollOffset.Y;
            expanded.Value = true;
            ui.AdvanceTime(TimeSpan.FromMilliseconds(120));
            Assert.AreSame(focused, ui.FindAccessible(SemanticRole.Tab, "Page 10").Node);
            Assert.IsTrue(focused.IsFocused);
            Assert.IsTrue(ui.FindAccessible(SemanticRole.Tab, "Page 10").Selected);
            expanded.Value = false;
            ui.AdvanceTime(TimeSpan.FromMilliseconds(700));
            Assert.IsTrue(Math.Abs(before - scroll.ScrollOffset.Y) <= 64,
                "the offset may clamp as item heights interpolate, then settles near its original valid position");
            Assert.IsTrue(focused.IsFocused);
            Assert.AreEqual(10, selected.Value);
        }
        finally { AppTheme.ReducesMotion = null; }
    }

    [TestMethod]
    public void SelectingADestinationKeepsTheRailAndItsScrollOffset()
    {
        var selected = new Signal<int>(0);
        int builds = 0;
        Node rail = null!;
        MaterialNavigationRailEntry[] entries =
            [.. Enumerable.Range(0, 12).Select(i => MaterialNavigationRailEntry.Destination($"Page {i}"))];
        using var ui = UITest.Mount(() => Column(Dynamic(() =>
            {
                builds++;
                return rail = MaterialUI.NavigationRail(() => selected.Value, i => selected.Value = i, entries).Height(200);
            })), new Size(200, 320));
        ui.RunUntilIdle();
        Node first = rail;
        Assert.AreEqual(1, builds);

        var scroll = (ScrollViewNode)ui.Find<Node>(node => node is ScrollViewNode)!;
        ui.Scroll(scroll, 0, 120);
        ui.RunUntilIdle();
        float before = scroll.ScrollOffset.Y;
        Assert.IsGreaterThan(0, before, "the catalog scrolled");

        // A selection made the way a catalog's click makes it, from outside the building scope.
        selected.Value = 3;
        ui.RunUntilIdle();
        Assert.AreEqual(3, selected.Value);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Tab, "Page 3").Selected, "the rail follows the selection");
        Assert.AreEqual(1, builds, "building the rail does not track the selection, so a Dynamic scope keeps it");
        Assert.AreSame(first, rail);
        Assert.AreEqual(before, scroll.ScrollOffset.Y, 0.5f, "and the rail keeps its place instead of returning to the top");
    }

    [TestMethod]
    public void RailPressPaintsRippleAndSelectionAnimatesTheIndicatorWidth()
    {
        AppTheme.ReducesMotion = false;
        try
        {
            var selected = new Signal<int>(0);
            Node rail = MaterialUI.NavigationRail(() => selected.Value, i => selected.Value = i,
                [MaterialNavigationRailEntry.Destination("Home"), MaterialNavigationRailEntry.Destination("Library")]);
            using UITest ui = UITest.Mount(() => Row(rail).Theme(MaterialTheme.Light), new Size(280, 260));
            Node item = ui.FindAccessible(SemanticRole.Tab, "Library").Node!;
            // The destination's children are its indicator, icon, label and ripple layer, as NavigationItem.kt places them.
            Node indicator = item.Children[0];
            Node pill = item.Children[3];
            Point press = UITest.CenterOf(pill);
            ui.Window.Move(press);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(150));
            var hovered = ui.Capture();
            ui.Window.Down(press);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(90));
            var pressed = ui.Capture();
            Assert.IsGreaterThan(0, ImageComparison.Compare(hovered, pressed, 0).DifferentPixels);
            ui.Window.Up(press);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(32));
            Assert.AreEqual(1, selected.Value, "pointer release selects the destination");
            float target = MaterialNavigationRail.CollapsedIndicatorWidth;
            Assert.IsTrue(indicator.Bounds.Width > 0 && indicator.Bounds.Width < target,
                $"the indicator changes width between frames (width {indicator.Bounds.Width})");
            ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
            Assert.AreEqual(target, indicator.Bounds.Width, 0.01f);

            ui.Host.Clock.ReducesMotion = true;
            selected.Value = 0;
            ui.RunUntilIdle();
            Assert.AreEqual(0, indicator.Bounds.Width, 0.01f);
        }
        finally
        {
            AppTheme.ReducesMotion = null;
        }
    }

    [TestMethod]
    public void RailActiveLabelIsSecondaryAndItsIconOnSecondaryContainer()
    {
        // NavigationRailColorTokens: ItemActiveLabelText is secondary in the collapsed and the expanded form, and
        // ItemActiveIcon is onSecondaryContainer.
        Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.Secondary), MaterialTheme.Light.Get(MaterialNavigationRailStyles.ActiveContent));
        Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.OnSecondaryContainer), MaterialTheme.Light.Get(MaterialNavigationRailStyles.ExpandedActiveContent));
        Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.OnSurfaceVariant), MaterialTheme.Light.Get(MaterialNavigationRailStyles.InactiveContent));

        // Source: NavigationItem.kt, IndicatorRipple: ripple() with no colour, so the rail's content colour.
        Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.OnSurface), MaterialTheme.Light.Get(MaterialNavigationRailStyles.Content));
    }

    [TestMethod]
    public void RailExposesNamedSelectedDestinationsAndNavigatesByKeyboard()
    {
        var selected = new Signal<int>(0);
        MaterialNavigationRailEntry[] entries =
        [
            MaterialNavigationRailEntry.Destination("Overview"),
            MaterialNavigationRailEntry.GroupHeading("Library"),
            MaterialNavigationRailEntry.Destination("Components", isEnabled: false),
            MaterialNavigationRailEntry.Destination("Patterns"),
        ];
        Node rail = MaterialUI.NavigationRail(() => selected.Value, i => selected.Value = i, entries,
            MaterialNavigationRailMode.Expanded);

        using UITest ui = UITest.Mount(() => Row(rail), new Size(400, 500));
        Assert.AreEqual(SemanticRole.Navigation, ui.FindAccessible(SemanticRole.Navigation, "Primary navigation").Role);
        Assert.AreEqual(SemanticRole.Tab, ui.FindAccessible(SemanticRole.Tab, "Overview").Role);
        Assert.AreEqual(SemanticRole.Tab, ui.FindAccessible(SemanticRole.Tab, "Patterns").Role);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Tab, "Components").IsDisabled);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Tab, "Overview").Selected);
        Assert.IsFalse(ui.FindAccessible(SemanticRole.Tab, "Patterns").Selected);

        ui.Window.Press(Key.Tab);
        ui.Window.Press(Key.FromNamed(NamedKey.ArrowDown));
        // Source: WideNavigationRailItem is Modifier.selectable in a selectableGroup: moving focus does not select.
        Assert.AreEqual(0, selected.Value, "an arrow key moves focus and leaves the selection alone");
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Tab, "Patterns").Node!.IsFocused, "and it skips the disabled destination");
        ui.Window.Press(Key.Enter);
        Assert.AreEqual(2, selected.Value, "Enter activates the focused destination and keeps selection reactive.");
        Assert.IsFalse(ui.FindAccessible(SemanticRole.Tab, "Overview").Selected);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Tab, "Patterns").Selected);

        Assert.AreEqual(MaterialNavigationRail.ExpandedWidth, UITest.BoundsOf(rail).Width);
    }

    [TestMethod]
    public void CollapsedRailKeepsDestinationLabelsAccessible()
    {
        var selected = new Signal<int>(0);
        Node rail = MaterialUI.NavigationRail(() => selected.Value, i => selected.Value = i,
            [MaterialNavigationRailEntry.Destination("Overview")]);

        using UITest ui = UITest.Mount(() => Row(rail), new Size(160, 240));
        Assert.AreEqual(SemanticRole.Navigation, ui.FindAccessible(SemanticRole.Navigation, "Primary navigation").Role);
        Assert.AreEqual(SemanticRole.Tab, ui.FindAccessible(SemanticRole.Tab, "Overview").Role);
        Assert.AreEqual(MaterialNavigationRail.CollapsedWidth, UITest.BoundsOf(rail).Width);
    }

    [TestMethod]
    public void ClickingADestinationUpdatesReactiveSelection()
    {
        var selected = new Signal<int>(-1);
        Node rail = MaterialUI.NavigationRail(() => selected.Value, i => selected.Value = i,
            [MaterialNavigationRailEntry.Destination("Overview")]);

        using UITest ui = UITest.Mount(() => Row(rail).Direction(LayoutDirection.RightToLeft), new Size(240, 200));
        ui.Click(ui.FindByText("Overview"));

        Assert.AreEqual(0, selected.Value);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Tab, "Overview").Selected);
        Assert.AreEqual(240 - MaterialNavigationRail.CollapsedWidth, UITest.BoundsOf(rail).X);
    }

    [TestMethod]
    public void TheWideRailFollowsItsStateAndKeepsItsSurface()
    {
        AppTheme.ReducesMotion = true;
        try
        {
            var state = new MaterialWideNavigationRailState();
            Node rail = MaterialUI.WideNavigationRail(state, () => 0, _ => { },
                [MaterialNavigationRailEntry.Destination("Inbox", Glyphs.Checkmark),
                 MaterialNavigationRailEntry.Destination("Archive")]).Height(240).TestId("wide-rail");
            using UITest ui = UITest.Mount(
                () => Column(rail).Background(MaterialTheme.Light.Get(MaterialColors.SurfaceContainerLow)),
                new Size(480, 300));
            ui.RunUntilIdle();

            Rect collapsed = UITest.BoundsOf(rail);
            Assert.AreEqual(MaterialNavigationRail.CollapsedWidth, collapsed.Width, 0.5f,
                "a collapsed wide rail is 96 dp, from NavigationRailCollapsedTokens.ContainerWidth");
            Assert.AreEqual(MaterialWideNavigationRailValue.Collapsed, state.TargetValue);
            Assert.IsFalse(state.IsAnimating, "a settled rail is not animating");

            state.Expand();
            ui.RunAnimations();
            Assert.AreEqual(MaterialWideNavigationRailValue.Expanded, state.TargetValue);
            Assert.AreEqual(MaterialWideNavigationRailValue.Expanded, state.CurrentValue,
                "reduced motion settles at once, and the state hears it");
            Assert.AreEqual(MaterialNavigationRail.ExpandedWidth, UITest.BoundsOf(rail).Width, 0.5f,
                "expanded, the rail takes its minimum expanded width");

            // Source: WideNavigationRailDefaults keeps NavigationRailCollapsedTokens.ContainerColor (Surface) and
            // ContainerShape (CornerNone) in both states; only the modal rail takes SurfaceContainer and CornerLarge.
            Image shot = ui.Capture();
            Pixel surface = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Surface));
            Rect wide = UITest.BoundsOf(rail);
            Assert.IsTrue(Near(shot, (int)(wide.X + 4), (int)(wide.Y + wide.Height / 2), surface),
                "an expanded wide rail keeps the surface role");
            Assert.IsTrue(Near(shot, (int)(wide.X + 2), (int)(wide.Y + 2), surface),
                "and its container stays square, so no page corner shows through");

            state.Toggle();
            ui.RunAnimations();
            Assert.AreEqual(MaterialWideNavigationRailValue.Collapsed, state.TargetValue, "a toggle heads for the other value");
            Assert.AreEqual(MaterialNavigationRail.CollapsedWidth, UITest.BoundsOf(rail).Width, 0.5f);
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => state.SnapTo((MaterialWideNavigationRailValue)7));
        }
        finally
        {
            AppTheme.ReducesMotion = null;
        }
    }

    private static bool Near(Image shot, int x, int y, Pixel colour) => Pixel.Distance(shot[x, y], colour) <= 3;

    [TestMethod]
    public void TheAnimatedRailsIconStaysOnItsIndicatorThroughoutTheMove()
    {
        bool? priorMotion = AppTheme.ReducesMotion;
        AppTheme.ReducesMotion = false;
        try
        {
            var expanded = new Signal<bool>(false);
            Node rail = MaterialUI.AnimatedNavigationRail(() => expanded.Value, () => 1, _ => { },
                [MaterialNavigationRailEntry.Destination("Inbox", Glyphs.Checkmark),
                 MaterialNavigationRailEntry.Destination("Archive", Glyphs.Checkmark)]).Height(300);
            using UITest ui = UITest.Mount(() => Row(rail), new Size(480, 340));
            ui.RunUntilIdle();
            Node item = ui.FindAccessible(SemanticRole.Tab, "Archive").Node!;

            expanded.Value = true;
            for (int frame = 0; frame < 6; frame++)
            {
                ui.AdvanceTime(TimeSpan.FromMilliseconds(24));
                Rect pill = UITest.BoundsOf(item.Children[0]);
                Rect icon = Icon(item);
                float pillCentre = pill.Y + (pill.Height / 2);
                float iconCentre = icon.Y + (icon.Height / 2);
                // Source: NavigationItem.kt, placeAnimatedLabelAndIcon: the icon heads for the centre of the item, whose
                // height is still shrinking to the indicator's, so half way it sits p(1-p)(4 + label)/2 below the
                // indicator's centre: 2.5 at most for a 16-pixel label.
                Assert.AreEqual(pillCentre, iconCentre, 3f,
                    $"frame {frame}: the icon stays on its indicator, not left above or below it");
            }
        }
        finally
        {
            AppTheme.ReducesMotion = priorMotion;
        }
    }

    [TestMethod]
    public void SnapToMovesTheWideRailAtOnceAndExpandAnimatesIt()
    {
        AppTheme.ReducesMotion = false;
        try
        {
            var state = new MaterialWideNavigationRailState();
            Node rail = MaterialUI.WideNavigationRail(state, () => 0, _ => { },
                [MaterialNavigationRailEntry.Destination("Inbox", Glyphs.Checkmark)]).Height(240);
            using UITest ui = UITest.Mount(() => Row(rail), new Size(480, 300));
            ui.Host.Clock.ReducesMotion = false;
            ui.RunUntilIdle();

            // Source: WideNavigationRailState.kt, snapTo: anchoredDraggableState.snapTo, with no animation.
            state.SnapTo(MaterialWideNavigationRailValue.Expanded);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(1));
            Assert.AreEqual(MaterialNavigationRail.ExpandedWidth, UITest.BoundsOf(rail).Width, 0.5f, "a snap is there at once");
            Assert.AreEqual(MaterialWideNavigationRailValue.Expanded, state.CurrentValue);

            // Source: collapse: animateTo on the state's animationSpec.
            state.Collapse();
            ui.AdvanceTime(TimeSpan.FromMilliseconds(70));
            float middle = UITest.BoundsOf(rail).Width;
            Assert.IsTrue(middle > MaterialNavigationRail.CollapsedWidth && middle < MaterialNavigationRail.ExpandedWidth,
                $"a collapse is on its way after 70 ms, at {middle}");
            Assert.IsTrue(state.IsAnimating);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(1000));
            Assert.AreEqual(MaterialNavigationRail.CollapsedWidth, UITest.BoundsOf(rail).Width, 0.5f);
            Assert.IsFalse(state.IsAnimating);
        }
        finally { AppTheme.ReducesMotion = null; }
    }

    [TestMethod]
    public void AnExpandingRailsLabelFadesOutUnderItsIconAndInBesideIt()
    {
        AppTheme.ReducesMotion = false;
        try
        {
            var expanded = new Signal<bool>(false);
            Node rail = MaterialUI.AnimatedNavigationRail(() => expanded.Value, () => 0, _ => { },
                [MaterialNavigationRailEntry.Destination("Inbox", Glyphs.Checkmark)]).Height(300);
            using UITest ui = UITest.Mount(() => Row(rail), new Size(480, 340));
            ui.Host.Clock.ReducesMotion = false;
            ui.RunUntilIdle();
            Node label = ui.FindByText("Inbox");
            Assert.AreEqual(1f, label.GroupOpacity, 0.01f);
            Assert.AreEqual(16, UITest.BoundsOf(label).Height, 0.5f, "LabelMedium under the icon");
            expanded.Value = true;
            // Source: NavigationItem.kt, placeAnimatedLabelAndIcon: alpha = 4 * (iconPositionProgress - 0.5)², so the
            // label is gone half way; and the style is the start icon's from the moment the rail heads for it.
            float lowest = 1;
            for (int frame = 0; frame < 40; frame++)
            {
                ui.AdvanceTime(TimeSpan.FromMilliseconds(8));
                lowest = Math.Min(lowest, label.GroupOpacity);
            }

            Assert.IsLessThan(0.2f, lowest, "the label fades through nothing on the way");
            ui.AdvanceTime(TimeSpan.FromMilliseconds(1000));
            Assert.AreEqual(1f, label.GroupOpacity, 0.01f, "and is back beside the icon");
            Assert.AreEqual(20, UITest.BoundsOf(label).Height, 0.5f, "in LabelLarge");
        }
        finally { AppTheme.ReducesMotion = null; }
    }

    [TestMethod]
    public void AnExpandedRailsIndicatorHugsItsContentAndTheRailTakesItsWidestDestinationsWidth()
    {
        var selected = new Signal<int>(0);
        Node header = Stack().Width(56).Height(30).TestId("rail-header");
        Node rail = MaterialUI.NavigationRail(() => selected.Value, i => selected.Value = i,
            [MaterialNavigationRailEntry.Destination("Home", Glyphs.Checkmark),
             MaterialNavigationRailEntry.Destination("A destination with a long name", Glyphs.Checkmark)],
            MaterialNavigationRailMode.Expanded, header: header).Height(400);
        using UITest ui = UITest.Mount(() => Row(rail), new Size(600, 420));
        ui.RunUntilIdle();
        Rect bounds = UITest.BoundsOf(rail);
        Node home = ui.FindAccessible(SemanticRole.Tab, "Home").Node!;
        Node longer = ui.FindAccessible(SemanticRole.Tab, "A destination with a long name").Node!;
        Rect indicator = UITest.BoundsOf(home.Children[0]);
        Rect icon = UITest.BoundsOf(home.Children[1]);
        Rect label = UITest.BoundsOf(ui.FindByText("Home"));

        // Source: NavigationItem.kt, AnimatedMeasurePolicy and placeAnimatedLabelAndIcon at progress 1.
        Assert.AreEqual(bounds.X + 20, indicator.X, 0.5f, "the indicator starts WNRItemHorizontalPadding in");
        Assert.AreEqual(16 + 24 + 8 + label.Width + 16, indicator.Width, 1f, "and hugs the icon, the 8 gap and the label inside 16");
        Assert.AreEqual(56, indicator.Height, 0.5f);
        Assert.AreEqual(indicator.X + 16, icon.X, 0.5f);
        Assert.AreEqual(icon.Right + 8, label.X, 1f);
        Assert.AreEqual(20, label.Height, 0.5f, "beside its icon the label is LabelLarge");

        // Source: WideNavigationRail.kt, WideNavigationRailLayout: header at the top of the padded area, then
        // WNRHeaderPadding; expanded items are 0 apart and as high as their 56 indicator.
        Assert.AreEqual(bounds.Y + 44, UITest.BoundsOf(header).Y, 0.5f);
        Assert.AreEqual(bounds.Y + 44 + 30 + 40, UITest.BoundsOf(home).Y, 0.5f, "40 below the header");
        Assert.AreEqual(56, UITest.BoundsOf(home).Height, 0.5f);
        Assert.AreEqual(UITest.BoundsOf(home).Bottom, UITest.BoundsOf(longer).Y, 0.5f, "expanded destinations touch");

        // The rail is as wide as its widest destination and the padding at both ends: item width + 20, where the item is
        // its indicator + 20.
        Rect longIndicator = UITest.BoundsOf(longer.Children[3]);
        Assert.IsGreaterThan(MaterialNavigationRail.ExpandedWidth, bounds.Width);
        Assert.AreEqual(longIndicator.Width + 40, bounds.Width, 1f, "the rail grows to its widest destination");
    }

    [TestMethod]
    public void ACollapsedRailsDestinationsAreFourApartUnderATopIconAndAMediumLabel()
    {
        var selected = new Signal<int>(0);
        Node rail = MaterialUI.NavigationRail(() => selected.Value, i => selected.Value = i,
            [MaterialNavigationRailEntry.Destination("Home", Glyphs.Checkmark, badge: MaterialNavigationBadge.Count(3)),
             MaterialNavigationRailEntry.Destination("Library", Glyphs.Checkmark)]).Height(400);
        using UITest ui = UITest.Mount(() => Row(rail), new Size(300, 420));
        ui.RunUntilIdle();
        Rect bounds = UITest.BoundsOf(rail);
        Node home = ui.FindAccessible(SemanticRole.Tab, "Home").Node!;
        Node library = ui.FindAccessible(SemanticRole.Tab, "Library").Node!;
        Rect item = UITest.BoundsOf(home);
        Rect indicator = UITest.BoundsOf(home.Children[0]);
        Rect label = UITest.BoundsOf(ui.FindByText("Home"));
        Assert.AreEqual(bounds.Y + 44, item.Y, 0.5f, "with no header the destinations start at the top padding");
        Assert.AreEqual(64, item.Height, 0.5f);
        Assert.AreEqual(96, item.Width, 0.5f);
        Assert.AreEqual(56, indicator.Width, 0.5f);
        Assert.AreEqual(32, indicator.Height, 0.5f);
        Assert.AreEqual(bounds.X + 20, indicator.X, 0.5f);
        // Source: the item's Box centres a 52-high layout (32 + 4 + 16) in its 64 minimum.
        Assert.AreEqual(item.Y + 6, indicator.Y, 0.5f);
        Assert.AreEqual(indicator.Bottom + 4, label.Y, 0.5f);
        Assert.AreEqual(16, label.Height, 0.5f, "under its icon the label is LabelMedium");
        // Source: NavigationRailCollapsedTokens.ItemVerticalSpace.
        Assert.AreEqual(item.Bottom + 4, UITest.BoundsOf(library).Y, 0.5f);

        Rect badge = UITest.BoundsOf(ui.FindByText("3").Parent!); // The badge is the container around its centred text.
        float iconRight = indicator.X + 16 + 24;
        Assert.IsTrue(badge.X < iconRight && badge.Right > iconRight - 1, "the badge sits on the icon's top-end corner");
    }

    [TestMethod]
    public void AFocusedRailDestinationShowsOneFocusIndicationInsideItsIndicator()
    {
        foreach (bool ring in new[] { false, true })
        {
            using InsetFocusRing? inset = ring ? InsetFocusRing.Use() : null;
            var selected = new Signal<int>(0);
            Node rail = MaterialUI.NavigationRail(() => selected.Value, i => selected.Value = i,
                [MaterialNavigationRailEntry.Destination("Home", Glyphs.Checkmark),
                 MaterialNavigationRailEntry.Destination("Library", Glyphs.Checkmark)]).Height(300);
            using UITest ui = UITest.Mount(() => Row(rail).Theme(MaterialTheme.Light), new Size(300, 320));
            ui.RunUntilIdle();
            Node library = ui.FindAccessible(SemanticRole.Tab, "Library").Node!;
            Rect pill = UITest.BoundsOf(library.Children[3]);
            Image resting = ui.Capture();
            ui.Press(Key.Tab);
            ui.Press(Key.FromNamed(NamedKey.ArrowDown));
            ui.AdvanceTime(TimeSpan.FromMilliseconds(200));
            Assert.IsTrue(library.IsFocused);
            Image focused = ui.Capture();
            int all = ImageComparison.Compare(resting, focused, 0).DifferentPixels;
            Assert.IsGreaterThan(0, all, $"ring {ring}: keyboard focus is shown");
            // Source: NavigationItem.kt, IndicatorRipple: the indication is on a box of the indicator's size, clipped to
            // its shape; nothing is drawn around the destination itself.
            Assert.AreEqual(all, DifferentPixelsWithin(resting, focused, pill),
                $"ring {ring}: and only inside the indicator, with no second ring around the destination");
            if (!ring)
            {
                Color expected = Blend(MaterialTheme.Light.Get(MaterialColors.Surface),
                    MaterialTheme.Light.Get(MaterialColors.OnSurface), MaterialStateLayer.Focus);
                Pixel at = focused[(int)(pill.X + 8), (int)(pill.Y + (pill.Height / 2))];
                Assert.IsLessThan(3, Pixel.Distance(at, Pixel.Of(expected)), "the 0.10 focus layer in the rail's content colour");
            }
        }
    }

    private static Color Blend(Color under, Color over, float opacity) => new(
        under.R + ((over.R - under.R) * opacity), under.G + ((over.G - under.G) * opacity),
        under.B + ((over.B - under.B) * opacity), 1);

    [TestMethod]
    public void TheModalRailIsOneSurfaceContainerSheetWithLargeCornersUnderANamedScrim()
    {
        AppTheme.ReducesMotion = true;
        try
        {
            MaterialModalNavigationRailSession? session = null;
            Node trigger = Stack(Text("Open")).Focusable().Clickable(() => session = MaterialUI.ModalNavigationRail(
                WindowHost.Current!, () => 0, _ => { },
                [MaterialNavigationRailEntry.Destination("Home", Glyphs.Checkmark)]));
            using UITest ui = UITest.Mount(() => Row(trigger, Spacer().Grow()).Theme(MaterialTheme.Light), new Size(500, 360));
            ui.RunUntilIdle();
            ui.Click(trigger);
            ui.RunUntilIdle();
            Rect panel = UITest.BoundsOf(ui.FindByTestId("material-modal-navigation-rail-panel"));
            Assert.AreEqual(220, panel.Width, 0.5f);
            Assert.AreEqual(360, panel.Height, 0.5f);
            // Source: ModalWideNavigationRailContent: the rail's destinations start at its top padding; there is no row
            // with a close button above them.
            Assert.AreEqual(44, UITest.BoundsOf(ui.FindAccessible(SemanticRole.Tab, "Home").Node!).Y, 0.5f);
            Image shot = ui.Capture();
            Pixel container = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SurfaceContainer));
            Assert.IsTrue(Near(shot, 110, 300, container), "colors.modalContainerColor is the surface container");
            Assert.IsFalse(Near(shot, 218, 1, container), "and modalExpandedShape rounds its corners by 16");
            Assert.IsTrue(Near(shot, 214, 6, container));
            // Source: Scrim(contentDescription = getString(Strings.CloseRail)).
            Assert.AreEqual(SemanticRole.Button, ui.FindAccessible(SemanticRole.Button, "Close rail").Role);
            session!.Dispose();
        }
        finally { AppTheme.ReducesMotion = null; }
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void FlickingAModalRailUsesTheLogicalEdgeWithoutStealingVerticalDrags(bool mirrored)
    {
        var entries = Enumerable.Range(1, 20).Select(i => MaterialNavigationRailEntry.Destination($"Page {i}")).ToArray();
        MaterialModalNavigationRailSession? session = null;
        Node trigger = Stack(Text("Open")).Focusable().Clickable(() => session = MaterialUI.ModalNavigationRail(
            WindowHost.Current!, () => 0, _ => { }, entries));
        using var ui = UITest.Mount(() => trigger, new Size(500, 360));
        ui.Host.Direction = mirrored ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight;
        ui.Click(trigger);
        ui.RunAnimations();
        var panel = ui.FindByTestId("material-modal-navigation-rail-panel");
        var list = ui.Within(panel).FindAll<ScrollViewNode>().Single();
        var start = UITest.CenterOf(list);
        ui.Window.TouchDown(start);
        ui.Window.TouchMove(start.Offset(0, -64));
        ui.Window.TouchUp(start.Offset(0, -64));
        ui.RunAnimations();
        Assert.AreEqual(64f, list.ScrollOffset.Y, .5f);
        Assert.IsTrue(session!.IsOpen);

        int sign = mirrored ? 1 : -1;
        void Flick(bool cancel)
        {
            ui.Window.TouchDown(start);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
            ui.Window.TouchMove(start.Offset(sign * 12, 0));
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
            var end = start.Offset(sign * 32, 0);
            ui.Window.TouchMove(end);
            if (cancel)
                ui.Window.TouchCancel(end);
            else
                ui.Window.TouchUp(end);
            ui.RunAnimations();
        }
        Flick(cancel: true);
        Assert.IsTrue(session.IsOpen);
        Flick(cancel: false);
        Assert.IsFalse(session.IsOpen, "a short fling towards the leading edge closes the rail");
        Assert.IsFalse(panel.IsMounted);
    }

    [TestMethod]
    [DataRow(LayoutDirection.LeftToRight)]
    [DataRow(LayoutDirection.RightToLeft)]
    public void AReleasedModalRailSpringsOnAtItsReleaseSpeedAndStopsAtItsEdge(LayoutDirection direction)
    {
        // Source: WideNavigationRail.kt, ModalWideNavigationRailContent: AnchoredDraggableDefaults.flingBehavior, whose
        // snap starts at the release velocity and is cut off at its target (SnapFlingBehavior.kt, animateWithTarget).
        AppTheme.ReducesMotion = false;
        try
        {
            bool ltr = direction == LayoutDirection.LeftToRight;
            int sign = ltr ? 1 : -1;
            MaterialModalNavigationRailSession? session = null;
            Node trigger = Stack(Text("Open")).Focusable().Clickable(() => session = MaterialUI.ModalNavigationRail(
                WindowHost.Current!, () => 0, _ => { }, [MaterialNavigationRailEntry.Destination("Home")]));
            using UITest ui = UITest.Mount(() => Row(trigger, Spacer().Grow()).Direction(direction), new Size(500, 360));
            ui.Host.Direction = direction;
            ui.Host.Clock.ReducesMotion = false;
            ui.RunUntilIdle();
            // The panel's distance from its open edge towards the window's leading edge, which is where it closes to.
            float open = ltr ? 0 : 280;
            float Shown(Node panel) => sign * (UITest.BoundsOf(panel).X - open);
            Point At(float x, float y) => new(ltr ? x : 500 - x, y);
            Point By(Point p, float dx) => p.Offset(sign * dx, 0);

            float Drag(float by, bool flick)
            {
                ui.Click(trigger);
                ui.AdvanceTime(TimeSpan.FromMilliseconds(800));
                Node panel = ui.FindByTestId("material-modal-navigation-rail-panel");
                Point start = At(150, 250);
                ui.Window.TouchDown(start);
                ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
                ui.Window.TouchMove(By(start, -10));
                ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
                ui.Window.TouchMove(By(start, by));
                ui.AdvanceTime(TimeSpan.FromMilliseconds(flick ? 16 : 350));
                ui.Window.TouchUp(By(start, by));
                float released = Shown(panel);
                ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
                float moved = released - Shown(panel);
                ui.AdvanceTime(TimeSpan.FromMilliseconds(800));
                return moved;
            }

            float atRest = Drag(-130, flick: false);
            Assert.IsFalse(session!.IsOpen);
            float flicked = Drag(-130, flick: true);
            Assert.IsFalse(session.IsOpen);
            Assert.IsGreaterThan(atRest * 2, flicked,
                $"{direction}: a flick carries its speed into the spring ({flicked} px against {atRest} px)");

            // Dragged part way closed, then let go or flung open again: the rail stops at its open edge.
            ui.Click(trigger);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(800));
            Node rail = ui.FindByTestId("material-modal-navigation-rail-panel");
            (float first, float furthest) Back(bool flick)
            {
                Point grip = At(150, 250);
                ui.Window.TouchDown(grip);
                ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
                ui.Window.TouchMove(By(grip, -10));
                ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
                ui.Window.TouchMove(By(grip, flick ? -100 : -60));
                ui.AdvanceTime(TimeSpan.FromMilliseconds(300));
                ui.Window.TouchMove(By(grip, -60));
                ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
                ui.Window.TouchMove(By(grip, -50));
                ui.AdvanceTime(TimeSpan.FromMilliseconds(flick ? 16 : 350));
                ui.Window.TouchUp(By(grip, -50));
                float released = Shown(rail);
                ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
                float first = Shown(rail) - released;
                float furthest = float.MinValue;
                for (int i = 0; i < 50; i++)
                {
                    ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
                    furthest = MathF.Max(furthest, Shown(rail));
                }
                Assert.IsTrue(session.IsOpen);
                return (first, furthest);
            }
            (float settled, _) = Back(flick: false);
            (float flung, float furthest) = Back(flick: true);
            Assert.IsGreaterThan(settled * 2, flung, $"{direction}: a flick open carries its speed too ({flung} px against {settled} px)");
            Assert.IsLessThanOrEqualTo(.5f, furthest, $"{direction}: and stops at the open edge");
        }
        finally { AppTheme.ReducesMotion = null; }
    }

    [TestMethod]
    public void DraggingTheModalRailSettlesItOnTheNearerAnchorInBothDirections()
    {
        AppTheme.ReducesMotion = false;
        try
        {
            foreach (LayoutDirection direction in new[] { LayoutDirection.LeftToRight, LayoutDirection.RightToLeft })
            {
                bool ltr = direction == LayoutDirection.LeftToRight;
                int sign = ltr ? 1 : -1;
                MaterialModalNavigationRailSession? session = null;
                Node trigger = Stack(Text("Open")).Focusable().Clickable(() => session = MaterialUI.ModalNavigationRail(
                    WindowHost.Current!, () => 0, _ => { }, [MaterialNavigationRailEntry.Destination("Home")]));
                using UITest ui = UITest.Mount(() => Row(trigger, Spacer().Grow()).Direction(direction), new Size(500, 360));
                ui.Host.Direction = direction;
                ui.Host.Clock.ReducesMotion = false;
                ui.RunUntilIdle();
                ui.Click(trigger);
                ui.AdvanceTime(TimeSpan.FromMilliseconds(800));
                Node panel = ui.FindByTestId("material-modal-navigation-rail-panel");
                float open = ltr ? 0 : 280;
                Assert.AreEqual(open, UITest.BoundsOf(panel).X, 0.5f);

                float x = ltr ? 150 : 350;
                var start = new Point(x, 250);
                ui.Window.Move(start); ui.Window.Down(start);
                ui.Window.Move(new Point(x - (sign * 10), 250));
                ui.Window.Move(new Point(x - (sign * 70), 250));
                ui.RunUntilIdle();
                Assert.AreEqual(open - (sign * 60), UITest.BoundsOf(panel).X, 1f, $"{direction}: the rail follows the pointer");
                ui.Window.Up(new Point(x - (sign * 70), 250));
                Assert.IsTrue(session!.IsOpen, "60 of 220 is short of the 0.5 positional threshold");
                ui.AdvanceTime(TimeSpan.FromMilliseconds(800));
                Assert.AreEqual(open, UITest.BoundsOf(panel).X, 0.5f, "so it goes back");

                ui.Window.Move(start); ui.Window.Down(start);
                ui.Window.Move(new Point(x - (sign * 10), 250));
                ui.Window.Move(new Point(x - (sign * 130), 250));
                ui.Window.Up(new Point(x - (sign * 130), 250));
                Assert.IsFalse(session.IsOpen, $"{direction}: 120 of 220 is past it, so the rail closes");
                ui.AdvanceTime(TimeSpan.FromMilliseconds(800));
                Assert.IsFalse(panel.IsMounted);
            }
        }
        finally { AppTheme.ReducesMotion = null; }
    }

    [TestMethod]
    public void AModalWideRailWhoseStateStartsExpandedOpensAtOnceAndARailPlacesItsFooterAtItsBottom()
    {
        AppTheme.ReducesMotion = false;
        try
        {
            var state = new MaterialWideNavigationRailState(MaterialWideNavigationRailValue.Expanded);
            Node rail = MaterialUI.ModalWideNavigationRail(state, () => 0, _ => { },
                [MaterialNavigationRailEntry.Destination("Home", Glyphs.Checkmark)]);
            Node footer = Stack().Width(40).Height(20);
            Node plain = MaterialUI.NavigationRail(() => 0, _ => { },
                [MaterialNavigationRailEntry.Destination("Inbox", Glyphs.Checkmark)], footer: footer);
            using UITest ui = UITest.Mount(() => Row(rail, Spacer().Grow(), plain), new Size(600, 360));
            ui.Host.Clock.ReducesMotion = false;
            ui.RunUntilIdle();
            Node panel = ui.FindByTestId("material-modal-wide-navigation-rail-panel");
            Assert.AreEqual(220, UITest.BoundsOf(panel).Width, 0.5f, "a state that starts expanded shows the modal rail with no animation");
            Assert.AreEqual(MaterialWideNavigationRailValue.Expanded, state.CurrentValue);
            // Ours: the footer slot, inset by 12, at the rail's bottom.
            Assert.AreEqual(360 - 12, UITest.BoundsOf(footer).Bottom, 0.5f);
            // Source: positionProgress is animateFloatAsState towards the state's target, so even a snap leaves on it.
            state.SnapTo(MaterialWideNavigationRailValue.Collapsed);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
            Assert.IsTrue(panel.IsMounted);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(1000));
            Assert.IsFalse(panel.IsMounted, "and it leaves once the position is back at 0");
        }
        finally { AppTheme.ReducesMotion = null; }
    }

    [TestMethod]
    public void TheModalWideRailKeepsItsCollapsedRailAndGrowsAModalOneOverAScrim()
    {
        AppTheme.ReducesMotion = false;
        try
        {
            var state = new MaterialWideNavigationRailState();
            var selected = new Signal<int>(0);
            Node rail = MaterialUI.ModalWideNavigationRail(state, () => selected.Value, i => selected.Value = i,
                [MaterialNavigationRailEntry.Destination("Home", Glyphs.Checkmark),
                 MaterialNavigationRailEntry.Destination("Library", Glyphs.Checkmark)],
                header: () => Stack().Width(56).Height(30));
            Node page = Stack(Text("Page")).Grow();
            using UITest ui = UITest.Mount(() => Row(rail, page).Theme(MaterialTheme.Light), new Size(600, 360));
            ui.Host.Clock.ReducesMotion = false;
            ui.RunUntilIdle();
            Assert.AreEqual(96, UITest.BoundsOf(rail).Width, 0.5f);
            Assert.AreEqual(1, ui.FindAll<ScrollViewNode>().Count(), "only the collapsed rail is there");
            Node standIn = ui.FindAccessible(SemanticRole.Tab, "Home").Node!;
            Assert.IsTrue(ui.Focus(standIn));

            state.Expand();
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
            Node panel = ui.FindByTestId("material-modal-wide-navigation-rail-panel");
            // Source: ModalWideNavigationRail: the modal rail is expanded once positionProgress reaches 0.3, and its
            // width then moves on the modal spring; it starts as wide as the collapsed rail it covers.
            Assert.IsLessThan(150, UITest.BoundsOf(panel).Width, "the modal rail starts from the collapsed rail's width");
            ui.AdvanceTime(TimeSpan.FromMilliseconds(1000));
            Assert.AreEqual(0, UITest.BoundsOf(panel).X, 0.5f);
            Assert.AreEqual(220, UITest.BoundsOf(panel).Width, 0.5f);
            Assert.AreEqual(96, UITest.BoundsOf(rail).Width, 0.5f, "the collapsed rail keeps its place, so the page does not move");
            Assert.AreEqual(96, UITest.BoundsOf(page).X, 0.5f);
            Assert.AreEqual(MaterialWideNavigationRailValue.Expanded, state.CurrentValue);
            Image shot = ui.Capture();
            Assert.IsTrue(Near(shot, 110, 300, Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SurfaceContainer))),
                "the modal rail is on the modal container colour");
            Assert.IsFalse(Near(shot, 500, 300, Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Surface))), "over a scrim");
            Assert.IsTrue(panel.IsAncestorOrSelf(ui.FocusedNode), "focus is inside the modal rail");
            // Source: "Only display content if it's collapsed": the rail underneath has given its destinations up.
            Assert.AreNotSame(standIn, ui.FindAccessible(SemanticRole.Tab, "Home").Node, "one Home is exposed, the modal rail's");
            Assert.IsFalse(standIn.IsEffectivelyVisible, "the collapsed rail's own is not shown under it");

            // The scrim collapses the state, and the modal rail leaves once the position is back at 0.
            ui.Click(ui.FindAccessible(SemanticRole.Button, "Close rail").Node!);
            Assert.AreEqual(MaterialWideNavigationRailValue.Collapsed, state.TargetValue);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(1000));
            Assert.IsFalse(panel.IsMounted);
            Assert.AreEqual(MaterialWideNavigationRailValue.Collapsed, state.CurrentValue);
            Assert.AreSame(standIn, ui.FindAccessible(SemanticRole.Tab, "Home").Node, "the collapsed rail has its destinations back");
            Assert.IsTrue(standIn.IsEffectivelyVisible);
            Assert.IsTrue(standIn.IsFocused, "and focus returns to where it was");

            state.Expand();
            ui.AdvanceTime(TimeSpan.FromMilliseconds(1000));
            Assert.IsTrue(ui.Press(Key.Escape));
            ui.AdvanceTime(TimeSpan.FromMilliseconds(1000));
            Assert.AreEqual(1, ui.FindAll<ScrollViewNode>().Count(), "Escape collapses it too");
        }
        finally { AppTheme.ReducesMotion = null; }
    }

    [TestMethod]
    public void TheBaselineRailIsEightyWideWithItsHeaderAndFiftySixHighDestinations()
    {
        var selected = new Signal<int>(0);
        Node header = Stack().Width(56).Height(56).TestId("rail-header");
        Node rail = MaterialUI.BaselineNavigationRail(() => selected.Value, i => selected.Value = i,
            [MaterialNavigationRailEntry.Destination("Home", Glyphs.Checkmark),
             MaterialNavigationRailEntry.Destination("Library", Glyphs.Checkmark, badge: MaterialNavigationBadge.Dot)],
            header: header);
        using UITest ui = UITest.Mount(() => Row(rail).Theme(MaterialTheme.Light), new Size(300, 360));
        ui.RunUntilIdle();
        Rect bounds = UITest.BoundsOf(rail);
        Node home = ui.FindAccessible(SemanticRole.Tab, "Home").Node!;
        Node library = ui.FindAccessible(SemanticRole.Tab, "Library").Node!;
        Rect item = UITest.BoundsOf(home);
        // Source: NavigationRail.kt, NavigationRail: widthIn(min = 80), fillMaxHeight, padding(vertical = 4), spacedBy(4),
        // and an 8 spacer after the header.
        Assert.AreEqual(80, bounds.Width, 0.5f);
        Assert.AreEqual(360, bounds.Height, 0.5f);
        Assert.AreEqual(4, UITest.BoundsOf(header).Y, 0.5f);
        Assert.AreEqual(12, UITest.BoundsOf(header).X, 0.5f, "the header is centred");
        Assert.AreEqual(4 + 56 + 4 + 8 + 4, item.Y, 0.5f);
        // Source: NavigationRailItem: at least 80 by 56, the 56 by 32 indicator at its top and the label 4 below it.
        Assert.AreEqual(80, item.Width, 0.5f);
        Assert.AreEqual(56, item.Height, 0.5f);
        Rect indicator = UITest.BoundsOf(home.Children[0]);
        Assert.AreEqual(56, indicator.Width, 0.5f);
        Assert.AreEqual(32, indicator.Height, 0.5f);
        Assert.AreEqual(item.Y, indicator.Y, 0.5f);
        Assert.AreEqual(12, indicator.X, 0.5f);
        Assert.AreEqual(indicator.Bottom + 4, UITest.BoundsOf(ui.FindByText("Home")).Y, 0.5f);
        Assert.AreEqual(item.Bottom + 4, UITest.BoundsOf(library).Y, 0.5f);
        Assert.AreEqual(0, UITest.BoundsOf(library.Children[0]).Width, 0.5f, "an unselected destination has no indicator");

        ui.Click(library);
        ui.RunAnimations();
        Assert.AreEqual(1, selected.Value);
        Assert.AreEqual(56, UITest.BoundsOf(library.Children[0]).Width, 0.5f);
        ui.Press(Key.FromNamed(NamedKey.ArrowUp));
        Assert.IsTrue(home.IsFocused, "an arrow key moves focus");
        Assert.AreEqual(1, selected.Value, "and selects nothing");
    }

    /// <summary>The 24 dp icon inside an item, wherever the item keeps it.</summary>
    private static Rect Icon(Node node)
    {
        foreach (Node child in node.Children)
        {
            Rect bounds = UITest.BoundsOf(child);
            if (Math.Abs(bounds.Width - MaterialNavigationRail.IconSize) < 0.5f
                && Math.Abs(bounds.Height - MaterialNavigationRail.IconSize) < 0.5f)
            {
                return bounds;
            }

            Rect found = Icon(child);
            if (found.Width > 0)
                return found;
        }

        return default;
    }
}
