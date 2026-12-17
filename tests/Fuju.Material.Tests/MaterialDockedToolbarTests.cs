using Fuju.Accessibility;
using Fuju.Input;
using Fuju.Graphics;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialDockedToolbarTests
{
    [TestMethod]
    public void DockedToolbarKeepsTargetsUsableAndActionsKeyboardReachableWhenNarrow()
    {
        int invoked = 0;
        int firstInvoked = 0, lastInvoked = 0;
        Node first = MaterialUI.FilledButton("First", () => { invoked++; firstInvoked++; });
        Node middle = MaterialUI.FilledButton("Second", () => invoked++);
        Node third = MaterialUI.FilledButton("Third", () => { invoked++; lastInvoked++; });
        Node bar = MaterialUI.DockedToolbar(first, middle, third);
        var toolbar = (ScrollViewNode)bar.Children[0];
        using var ui = UITest.Mount(() => Column(Spacer().Grow(), bar), new Size(180, 100));

        var semantics = ui.FindAccessible(SemanticRole.Toolbar, "Toolbar");
        Assert.AreEqual(64, semantics.Bounds.Height, .1f);
        Assert.AreEqual(180, semantics.Bounds.Width, .1f);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Button, "First").Bounds.Width >= 48);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Button, "Third").Bounds.Width >= 48);
        ui.Press(Key.Tab);
        Assert.AreSame(first, ui.Host.FocusedNode, "Tab skips the toolbar's non-action scrolling viewport");
        ui.Press(Key.Enter);
        Assert.AreEqual(1, firstInvoked, "Enter invokes the first action callback");

        ui.Press(Key.Tab);
        Assert.AreSame(middle, ui.Host.FocusedNode);
        ui.Press(Key.Tab);
        Assert.AreSame(third, ui.Host.FocusedNode);
        Rect visible = UITest.BoundsOf(third), viewport = UITest.BoundsOf(toolbar);
        Assert.IsTrue(visible.Left >= viewport.Left - .5f && visible.Right <= viewport.Right + .5f,
            $"Tab reveals the final action: action={visible}, viewport={viewport}, offset={toolbar.ScrollOffset.X}");
        ui.Press(Key.Enter);
        Assert.AreEqual(1, lastInvoked, "Enter invokes the revealed final action callback");
    }

    [TestMethod]
    public void DockedToolbarArrowsMirrorInRtlAndSkipHiddenAndDisabledActions()
    {
        int lastCalls = 0;
        Node first = MaterialUI.FilledButton("First", static () => { });
        Node disabled = MaterialUI.FilledButton("Disabled", static () => { }).Enabled(false);
        Node last = MaterialUI.FilledButton("Last", () => lastCalls++);
        Node hidden = MaterialUI.FilledButton("Hidden", static () => { }).Visible(false);
        Node bar = MaterialUI.DockedToolbar(first, disabled, hidden, last);
        var toolbar = (ScrollViewNode)bar.Children[0];
        using var ui = UITest.Mount(() => Column(bar).Direction(LayoutDirection.RightToLeft), new Size(180, 80));
        ui.Press(Key.Tab);
        Assert.AreSame(first, ui.Host.FocusedNode);
        ui.Press(Key.FromNamed(NamedKey.ArrowLeft));
        Assert.AreSame(last, ui.Host.FocusedNode, "RTL left advances to the next logical enabled action");
        Rect visible = UITest.BoundsOf(last);
        Rect viewport = UITest.BoundsOf(toolbar);
        Assert.IsTrue(visible.Left >= viewport.Left - .5f && visible.Right <= viewport.Right + .5f,
            $"RTL arrow reveals final action: action={visible}, viewport={viewport}");
        Point click = new(visible.X + visible.Width / 2, visible.Y + visible.Height / 2);
        ui.Window.Move(click); ui.Window.Down(click); ui.Window.Up(click);
        Assert.AreEqual(1, lastCalls, "the revealed final action can be clicked in world coordinates");
        ui.Press(Key.Enter);
        Assert.AreEqual(2, lastCalls);
    }

    [TestMethod]
    public void StandardAndVibrantUseTheirContainerPalettePixels()
    {
        foreach ((bool vibrant, ColorToken token) in new[]
        {
            (false, MaterialColors.SurfaceContainer), (true, MaterialColors.PrimaryContainer),
        })
        {
            Node toolbar = vibrant ? MaterialUI.VibrantDockedToolbar() : MaterialUI.DockedToolbar();
            using var ui = UITest.Mount(() => Column(toolbar).Theme(MaterialTheme.Light), new Size(180, 80));
            Pixel actual = ui.Capture()[8, 8];
            Pixel expected = Pixel.Of(MaterialTheme.Light.Get(token));
            Assert.IsTrue(Pixel.Distance(actual, expected) <= 2,
                $"vibrant={vibrant}, expected={expected}, actual={actual}");
        }
    }

    [TestMethod]
    public void ActionPressStillChangesPixelsWithReducedMotion()
    {
        AppTheme.ReducesMotion = true;
        Node action = MaterialUI.FilledButton("Press", static () => { });
        using var ui = UITest.Mount(() => Column(MaterialUI.DockedToolbar(action)), new Size(220, 80));
        Image resting = ui.Capture();
        Point point = UITest.CenterOf(action);
        ui.Window.Move(point); ui.Window.Down(point); ui.RunUntilIdle();
        Assert.IsTrue(action.IsPressed);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(120));
        Image pressed = ui.Capture();
        Assert.IsGreaterThan(0, ImageComparison.Compare(resting, pressed, 0).DifferentPixels);
        ui.Window.Up(point);
        AppTheme.ReducesMotion = null;
    }

    [TestMethod]
    public void ActionsAreSpacedBetweenThePaddedEndsAndFollowTheBarsWidth()
    {
        var width = new Signal<float>(400);
        Node[] actions = Enumerable.Range(1, 3)
            .Select(i => MaterialUI.IconButton($"Action {i}", Glyphs.Add, static () => { })).ToArray();
        Node bar = MaterialUI.DockedToolbar(actions);
        using var ui = UITest.Mount(() => Column(Column(bar).Width(() => width.Value)).AlignItems(Align.Start), new Size(600, 120));

        Rect all = UITest.BoundsOf(bar), a = UITest.BoundsOf(actions[0]), b = UITest.BoundsOf(actions[1]), c = UITest.BoundsOf(actions[2]);
        Assert.AreEqual(400f, all.Width, .01f);
        Assert.AreEqual(64f, all.Height, .01f);
        Assert.AreEqual(16f, a.X - all.X, .01f, "the first action sits the leading space from the start");
        Assert.AreEqual(16f, all.Right - c.Right, .01f, "the last action sits the trailing space from the end");
        Assert.AreEqual(b.X - a.Right, c.X - b.Right, .01f, "the space between is equal");
        Assert.IsGreaterThan(32f, b.X - a.Right);
        Assert.AreEqual(all.Y + ((64 - a.Height) / 2), a.Y, .01f);

        width.Value = 520;
        ui.RunUntilIdle();
        all = UITest.BoundsOf(bar);
        c = UITest.BoundsOf(actions[2]);
        Assert.AreEqual(520f, all.Width, .01f);
        Assert.AreEqual(16f, all.Right - c.Right, .01f, "the actions follow the bar's new width");
    }

    [TestMethod]
    public void FlexibleBottomBarCentresFixedGapsInsideLogicalPaddingAndScrollsItsFullHeight()
    {
        foreach (LayoutDirection direction in new[] { LayoutDirection.LeftToRight, LayoutDirection.RightToLeft })
        {
            var behavior = MaterialBottomAppBarScrollBehavior.ExitAlways();
            Node first = Stack().Width(40).Height(24), last = Stack().Width(24).Height(24);
            Node bar = MaterialUI.FlexibleBottomAppBar([first, last], MaterialDockedToolbarArrangement.Fixed,
                scrollBehavior: behavior, expandedHeight: 88, contentPadding: new Insets(12, 8, 28, 16), fixedSpacing: 14);
            var list = behavior.Bind(ScrollView(Stack().Height(700)));
            using var ui = UITest.Mount(() => Column(list.Grow(), bar).AlignItems(Align.Stretch).Direction(direction),
                new Size(300, 340));
            Rect a = UITest.BoundsOf(first), b = UITest.BoundsOf(last);
            bool rtl = direction == LayoutDirection.RightToLeft;
            Assert.AreEqual(103, rtl ? 300 - a.Right : a.Left, .01f);
            Assert.AreEqual(14, rtl ? a.Left - b.Right : b.Left - a.Right, .01f);
            Assert.AreEqual(28, a.Top - UITest.BoundsOf(bar).Top, .01f);
            Assert.AreEqual(-88, behavior.HeightOffsetLimit);
            ui.Scroll(list, 0, 48);
            Assert.AreEqual(40, UITest.BoundsOf(bar).Height, .01f);
        }
    }

    [TestMethod]
    public void FlexibleBottomBarPairsItsContainerWithContentAndHonoursAnExplicitOverride()
    {
        foreach (ColorToken? content in new ColorToken?[] { null, MaterialColors.Error })
        {
            Node icon = Icon(Glyphs.Add).Width(24).Height(24);
            Node bar = MaterialUI.FlexibleBottomAppBar([icon], containerColor: MaterialColors.TertiaryContainer,
                contentColor: content, expandedHeight: float.PositiveInfinity);
            using var ui = UITest.Mount(() => Column(bar).Theme(MaterialTheme.Light), new Size(200, 100));
            Assert.AreEqual(64, UITest.BoundsOf(bar).Height);
            Rect bounds = UITest.BoundsOf(icon);
            var pixels = ui.Capture();
            Assert.IsTrue(Pixel.Distance(Pixel.Of(MaterialTheme.Light.Get(MaterialColors.TertiaryContainer)), pixels[4, 4]) <= 2);
            Pixel expected = Pixel.Of(MaterialTheme.Light.Get(content ?? MaterialColors.OnTertiaryContainer));
            Assert.IsTrue(Pixel.Distance(expected, pixels[(int)bounds.X + 12, (int)bounds.Y + 12]) <= 2);
        }
    }

    [TestMethod]
    public void AFixedArrangementCentresTheActionsThirtyTwoApart()
    {
        Node[] actions = Enumerable.Range(1, 3)
            .Select(i => MaterialUI.IconButton($"Action {i}", Glyphs.Add, static () => { })).ToArray();
        Node bar = MaterialUI.DockedToolbar(MaterialDockedToolbarArrangement.Fixed, actions);
        using var ui = UITest.Mount(() => Column(bar), new Size(400, 120));
        Rect all = UITest.BoundsOf(bar), a = UITest.BoundsOf(actions[0]), b = UITest.BoundsOf(actions[1]), c = UITest.BoundsOf(actions[2]);
        Assert.AreEqual(32f, b.X - a.Right, .01f);
        Assert.AreEqual(32f, c.X - b.Right, .01f);
        Assert.AreEqual(a.X - all.X, all.Right - c.Right, .01f, "the group is centred");
    }

    [TestMethod]
    public void TheOtherArrangementsPlaceTheActionsAsArrangementKtDoes()
    {
        // Three 48-wide actions in a 400-wide bar with 16 at each end: 368 of room, 224 of it free.
        (MaterialDockedToolbarArrangement Arrangement, float First, float Gap)[] cases =
        [
            (MaterialDockedToolbarArrangement.Start, 16, 0),
            (MaterialDockedToolbarArrangement.Center, 16 + 112, 0),
            (MaterialDockedToolbarArrangement.End, 16 + 224, 0),
            (MaterialDockedToolbarArrangement.SpaceEvenly, 16 + 56, 56),
            (MaterialDockedToolbarArrangement.SpaceAround, 16 + (224f / 6), 224f / 3),
        ];
        foreach ((MaterialDockedToolbarArrangement arrangement, float first, float gap) in cases)
        {
            Node[] actions = Enumerable.Range(1, 3)
                .Select(i => MaterialUI.IconButton($"Action {i}", Glyphs.Add, static () => { })).ToArray();
            Node bar = MaterialUI.DockedToolbar(arrangement, actions);
            using var ui = UITest.Mount(() => Column(bar), new Size(400, 120));
            Rect all = UITest.BoundsOf(bar), a = UITest.BoundsOf(actions[0]), b = UITest.BoundsOf(actions[1]), c = UITest.BoundsOf(actions[2]);
            Assert.AreEqual(48f, a.Width, .01f);
            // Positions land on whole pixels.
            Assert.AreEqual(first, a.X - all.X, .51f, $"{arrangement}: where the first action starts");
            Assert.AreEqual(gap, b.X - a.Right, 1.01f, $"{arrangement}: the space between two actions");
            Assert.AreEqual(gap, c.X - b.Right, 1.01f, $"{arrangement}");
        }
    }

    [TestMethod]
    public void ABottomAppBarIsEightyHighWithItsActionsAtTheStartAndItsFabSixteenFromTheEnd()
    {
        Node first = MaterialUI.IconButton("First", Glyphs.Add, static () => { });
        Node second = MaterialUI.IconButton("Second", Glyphs.Add, static () => { });
        Node fab = MaterialUI.Fab("Create", Glyphs.Add, static () => { });
        Node bar = MaterialUI.BottomAppBar(fab, first, second).AccessibleName("Bar with a FAB");
        Node plain = MaterialUI.BottomAppBar(null, MaterialUI.IconButton("Only", Glyphs.Add, static () => { }));
        using var ui = UITest.Mount(() => Column(bar, plain).Theme(MaterialTheme.Light), new Size(360, 200));

        Rect all = UITest.BoundsOf(bar), a = UITest.BoundsOf(first), b = UITest.BoundsOf(second), f = UITest.BoundsOf(fab);
        Assert.AreEqual(360f, all.Width, .01f);
        Assert.AreEqual(80f, all.Height, .01f);
        Assert.AreEqual(4f, a.X - all.X, .01f);
        Assert.AreEqual(a.Right, b.X, .01f);
        Assert.AreEqual(all.Y + 4 + ((76 - a.Height) / 2), a.Y, .01f, "the actions are centred below the top padding");
        Assert.AreEqual(16f, all.Right - f.Right, .01f);
        Assert.AreEqual(12f, f.Y - all.Y, .01f);
        Assert.AreEqual(80f, UITest.BoundsOf(plain).Height, .01f);
        Pixel actual = ui.Capture()[200, 40];
        Pixel expected = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SurfaceContainer));
        Assert.IsTrue(Pixel.Distance(actual, expected) <= 2, $"expected={expected}, actual={actual}");
        Assert.AreSame(bar, ui.FindAccessible(SemanticRole.Toolbar, "Bar with a FAB").Node);
    }
}
