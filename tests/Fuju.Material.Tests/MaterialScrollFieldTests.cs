using Fuju.Accessibility;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>Covers the scroll field a time scroll picker is made of: its drag, its wrap, its keyboard and its snapping.</summary>
[TestClass]
public sealed class MaterialScrollFieldTests
{
    [TestCleanup]
    public void Cleanup() => AppTheme.ReducesMotion = null;

    [TestMethod]
    public void AnAccessibleWheelReportsOnlyTheRequestedOptionAndStepsAcrossTheSeam()
    {
        AppTheme.ReducesMotion = false;
        string[] labels = ["North", "East", "South", "West"];
        var state = new MaterialScrollFieldState(labels.Length);
        var changes = new List<int>();
        state.SelectedChanged += changes.Add;
        using var ui = UITest.Mount(() => MaterialUI.ScrollField(state, i => labels[i], "Direction"), new Size(120, 160));
        AccessibleElement Wheel() => ui.FindAccessible(SemanticRole.SpinButton, "Direction");
        bool Set(double value) => ui.PerformAccessibilityAction(Wheel(),
            new SemanticActionRequest(SemanticAction.SetValue) { Number = value });

        Assert.AreEqual("North", Wheel().Value);
        Assert.IsEmpty(Wheel().Children, "the repeated neighbouring labels are decorative");
        Assert.AreEqual(Orientation.Vertical, Wheel().Orientation);
        Assert.AreEqual((0d, 0d, 3d, 1d), (Wheel().Number, Wheel().Minimum, Wheel().Maximum, Wheel().Step));
        Assert.IsTrue(Set(1.5));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Assert.IsTrue(state.IsScrollInProgress);
        Assert.AreEqual("South", Wheel().Value, "announce the target even while the wheel is turning");
        Assert.IsFalse(Set(2));
        Assert.IsFalse(Set(double.NaN));
        Assert.IsFalse(Set(double.PositiveInfinity));
        Assert.IsTrue(Set(20));
        Assert.AreEqual(3d, Wheel().Number);
        Assert.IsTrue(ui.PerformAccessibilityAction(Wheel(), SemanticAction.Increment));
        Assert.AreEqual("North", Wheel().Value);
        Assert.IsTrue(ui.PerformAccessibilityAction(Wheel(), SemanticAction.Decrement));
        Assert.AreEqual("West", Wheel().Value);
        Assert.IsTrue(Set(-1));
        ui.RunAnimations();
        Assert.AreEqual(0, state.SelectedIndex);
        CollectionAssert.AreEqual(new[] { 2, 3, 0, 3, 0 }, changes);
    }

    [TestMethod]
    [DataRow(false, 3)]
    [DataRow(true, 1)]
    public void ADisabledOrSingleOptionWheelIsReadableButCannotBeAdjusted(bool enabled, int count)
    {
        var state = new MaterialScrollFieldState(count);
        using var ui = UITest.Mount(() => Column(MaterialUI.ScrollField(state, i => $"{i:00}", "Minute"))
            .Enabled(enabled), new Size(120, 160));
        var wheel = ui.FindAccessible(SemanticRole.SpinButton, "Minute");
        Assert.AreEqual("00", wheel.Value);
        Assert.IsTrue(wheel.IsReadOnly);
        Assert.AreEqual(SemanticActions.None, wheel.Actions &
            (SemanticActions.SetValue | SemanticActions.Increment | SemanticActions.Decrement));
        Assert.IsFalse(ui.PerformAccessibilityAction(wheel, SemanticAction.Increment));
        Assert.AreEqual(0, state.SelectedIndex);
    }

    [TestMethod]
    public void ADragOfOneOptionSelectsTheNextAndSnaps()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialScrollFieldState(60, 7);
        MaterialScrollFieldNode field = null!;
        using var ui = UITest.Mount(
            () => Stack(field = MaterialUI.ScrollField(state, i => $"{i:00}", "Option")).Width(120).Padding(10)
                .Theme(MaterialTheme.Light),
            new Size(160, 200));
        ui.RunUntilIdle();
        Assert.AreEqual(7, state.SelectedIndex);

        // Dragging up by one item height moves the wheel on by exactly one option.
        SwipeOneOption(ui, field);
        ui.RunAnimations();
        ui.RunUntilIdle();

        Assert.AreEqual(8, state.SelectedIndex, "the wheel settled one option on");
        Assert.AreEqual(8f, state.Position, 0.01f, "and on an option, not between two");
    }

    [TestMethod]
    public void ADisabledFieldTakesTheDisabledColoursAndIgnoresInput()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialScrollFieldState(60, 7);
        var enabled = new Signal<bool>(false);
        MaterialScrollFieldNode field = null!;
        using var ui = UITest.Mount(
            () => Stack(field = MaterialUI.ScrollField(state, i => $"{i:00}", "Option")).Width(120).Padding(10)
                .Enabled(() => enabled.Value).Background(MaterialColors.Surface).Theme(MaterialTheme.Light),
            new Size(160, 200));
        ui.RunUntilIdle();
        Rect bounds = UITest.BoundsOf(field);
        Theme theme = MaterialTheme.Light;
        // Source: ScrollFieldDefaults.colors: the disabled container is surfaceContainerLowest at DisabledAlpha.
        Color expected = Composite(MaterialStateLayer.Over(theme.Get(MaterialColors.SurfaceContainerLowest), 0.38f),
            theme.Get(MaterialColors.Surface));
        Image shot = ui.Capture();
        Assert.IsLessThanOrEqualTo(4, Pixel.Distance(Pixel.Of(expected), shot[(int)bounds.X + 4, (int)(bounds.Y + bounds.Height / 2)]),
            "the disabled container is surfaceContainerLowest at 0.38");

        SwipeOneOption(ui, field);
        ui.Window.Scroll(new ScrollEvent(UITest.CenterOf(field), 0, 120));
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(7, state.SelectedIndex, "neither a drag nor the wheel turns a disabled field");

        enabled.Value = true;
        ui.RunUntilIdle();
        SwipeOneOption(ui, field);
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(8, state.SelectedIndex, "enabled again, it turns");
    }

    [TestMethod]
    public void TheOptionUnderThePointerTakesTheHoverLayerAndTheFieldTheFocusRing()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialScrollFieldState(60, 7);
        MaterialScrollFieldNode field = null!;
        using var ui = UITest.Mount(
            () => Column(Text("Before").Clickable(() => { }).Role(Fuju.Accessibility.SemanticRole.Button).AccessibleName("Before"), Stack(field = MaterialUI.ScrollField(state, i => $"{i:00}", "Option"))
                .Width(120).Padding(10)).Theme(MaterialTheme.Light),
            new Size(160, 260));
        ui.RunUntilIdle();
        Rect bounds = UITest.BoundsOf(field);
        Theme theme = MaterialTheme.Light;
        float centreY = bounds.Y + bounds.Height / 2;
        // A point beside the text: inside the selected option's slot and inside the one above it.
        var inSelected = new Point(bounds.X + 6, centreY);
        var inAbove = new Point(bounds.X + 6, centreY - MaterialScrollFieldNode.ItemHeight);
        Pixel container = Pixel.Of(theme.Get(MaterialColors.SurfaceContainerLowest));
        Image before = ui.Capture();
        Assert.IsLessThanOrEqualTo(2, Pixel.Distance(container, before[(int)inSelected.X, (int)inSelected.Y]));

        ui.Window.Move(inAbove);
        ui.RunAnimations();
        Image hovered = ui.Capture();
        // Source: ScrollFieldImpl's pages are clickable: the hovered page takes the content colour at 0.08.
        Pixel layer = Pixel.Of(Composite(MaterialStateLayer.Over(theme.Get(MaterialColors.OnSurface), MaterialStateLayer.Hover),
            theme.Get(MaterialColors.SurfaceContainerLowest)));
        Assert.IsLessThanOrEqualTo(3, Pixel.Distance(layer, hovered[(int)inAbove.X, (int)inAbove.Y]), "the hovered option is layered");
        Assert.IsLessThanOrEqualTo(2, Pixel.Distance(container, hovered[(int)inSelected.X, (int)inSelected.Y]),
            "the option next to it is not");

        // Source: ripple(focusRingShape = ScrollFieldDefaults.shape): keyboard focus draws the inset ring, in secondary at the edge.
        ui.Window.Move(new Point(1, 1));
        ui.Focus(ui.FindAccessible(Fuju.Accessibility.SemanticRole.Button, "Before").Node!);
        ui.Window.Press(Key.FromNamed(NamedKey.Tab));
        ui.RunAnimations();
        Assert.IsTrue(field.IsFocusVisible);
        Image focused = ui.Capture();
        Assert.IsLessThanOrEqualTo(24, Pixel.Distance(Pixel.Of(theme.Get(MaterialColors.Secondary)),
            focused[(int)(bounds.X + bounds.Width / 2), (int)bounds.Y]), "the ring's outer stroke lies on the field's edge");
    }

    [TestMethod]
    public void AFieldMadeTallerThanItWasBuiltShowsOptionsAllTheWayUp()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialScrollFieldState(60, 30);
        MaterialScrollFieldNode field = null!;
        using var ui = UITest.Mount(
            () => Stack(field = MaterialUI.ScrollField(state, i => $"{i:00}", "Option").Height(400)).Width(120).Padding(10)
                .Theme(MaterialTheme.Light),
            new Size(160, 460));
        ui.RunUntilIdle();
        Rect bounds = UITest.BoundsOf(field);
        Assert.AreEqual(400f, bounds.Height);
        // The options 3 above and below the centre lie 156 from it, inside the 200 either side the field shows.
        foreach (string option in new[] { "27", "33" })
        {
            Rect label = UITest.BoundsOf(ui.FindByText(option));
            Assert.IsGreaterThan(0f, label.Height, $"option {option} is shown");
            Assert.IsTrue(label.Y >= bounds.Y && label.Bottom <= bounds.Bottom, $"option {option} lies inside the field");
        }
    }

    private static Color Composite(Color top, Color bottom)
    {
        float alpha = top.A + bottom.A * (1 - top.A);
        float bottomWeight = bottom.A * (1 - top.A);
        return new Color(
            ((top.R * top.A) + (bottom.R * bottomWeight)) / alpha,
            ((top.G * top.A) + (bottom.G * bottomWeight)) / alpha,
            ((top.B * top.A) + (bottom.B * bottomWeight)) / alpha,
            alpha);
    }

    [TestMethod]
    public void TheWheelWrapsPastItsLastOption()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialScrollFieldState(12, 11);
        MaterialScrollFieldNode field = null!;
        using var ui = UITest.Mount(
            () => Stack(field = MaterialUI.ScrollField(state, i => i.ToString(), "Hour")).Width(120).Padding(10)
                .Theme(MaterialTheme.Light),
            new Size(160, 200));
        ui.RunUntilIdle();

        SwipeOneOption(ui, field);
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(0, state.SelectedIndex, "the option after the last is the first");
        Assert.AreEqual(12f, state.Position, 0.01f, "and the wheel carried on past it rather than running back to the top");
    }

    [TestMethod]
    public void TheKeyboardMovesOneOptionAtATime()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialScrollFieldState(24, 3);
        MaterialScrollFieldNode field = null!;
        using var ui = UITest.Mount(
            () => Stack(field = MaterialUI.ScrollField(state, i => i.ToString(), "Hour")).Width(120).Padding(10)
                .Theme(MaterialTheme.Light),
            new Size(160, 200));
        ui.RunUntilIdle();

        field.Focus();
        ui.RunUntilIdle();
        ui.Press(NamedKey.ArrowDown);
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(4, state.SelectedIndex, "the down arrow moves on");

        ui.Press(NamedKey.ArrowUp);
        ui.Press(NamedKey.ArrowUp);
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(2, state.SelectedIndex, "and the up arrow back");

        ui.Press(NamedKey.End);
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(23, state.SelectedIndex, "End goes to the last option");
    }

    [TestMethod]
    public void TheStateCanMoveTheWheelItself()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialScrollFieldState(60, 0);
        MaterialScrollFieldNode field = null!;
        using var ui = UITest.Mount(
            () => Stack(field = MaterialUI.ScrollField(state, i => $"{i:00}", "Minute")).Width(120).Padding(10)
                .Theme(MaterialTheme.Light),
            new Size(160, 200));
        ui.RunUntilIdle();

        state.ScrollToOption(30);
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(30, state.SelectedIndex);
        Assert.AreEqual(30f, state.Position, 0.01f);
        Assert.IsFalse(state.IsScrollInProgress, "and it is at rest");
    }

    [TestMethod]
    public void TheFieldReportsItsSelection()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialScrollFieldState(60, 5);
        var reported = new List<int>();
        using var ui = UITest.Mount(
            () => Stack(MaterialUI.ScrollField(state, i => $"{i:00}", "Minute")).Width(120).Padding(10)
                .Theme(MaterialTheme.Light),
            new Size(160, 200));
        state.SelectedChanged += reported.Add;
        ui.RunUntilIdle();

        state.Select(6);
        ui.RunAnimations();
        ui.RunUntilIdle();
        state.Select(7);
        ui.RunAnimations();
        ui.RunUntilIdle();
        CollectionAssert.AreEqual(new[] { 6, 7 }, reported, "each new option is reported once");
    }

    [TestMethod]
    public void TheFieldTakesTheWheelBeforeThePageAroundIt()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialScrollFieldState(60, 30);
        MaterialScrollFieldNode field = null!;
        ScrollViewNode page = null!;
        using var ui = UITest.Mount(
            () => page = ScrollView(Column(
                        field = MaterialUI.ScrollField(state, i => $"{i:00}", "Minute").Width(120),
                        Spacer().Height(600))
                    .Gap(12).Padding(12), ScrollAxes.Vertical).ScrollBars(true).Theme(MaterialTheme.Light),
            new Size(300, 300));
        ui.RunUntilIdle();

        // Over the field a notch turns the wheel, and the page stays where it is.
        ui.Scroll(field, 0, 40);
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(31, state.SelectedIndex, "the notch turned the field");
        Assert.AreEqual(0f, page.ScrollOffset.Y, 0.5f, "and did not scroll the page under it");

        // Over anything else the page scrolls.
        ui.Scroll(page, 0, 40);
        ui.RunUntilIdle();
        Assert.AreEqual(31, state.SelectedIndex, "the page's own scroll leaves the field alone");
    }

    [TestMethod]
    public void TheNumbersShownAreTheWheelstPosition()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialScrollFieldState(60, 30);
        MaterialScrollFieldNode field = null!;
        using var ui = UITest.Mount(
            () => Stack(field = MaterialUI.ScrollField(state, i => $"{i:00}", "Minute")).Width(120).Padding(10)
                .Theme(MaterialTheme.Light),
            new Size(160, 200));
        ui.RunUntilIdle();
        Assert.AreEqual("30", CentreLabel(field), "the selected option is the one on the centre line");

        SwipeOneOption(ui, field);
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual("31", CentreLabel(field), "and the numbers move with the wheel");

        state.ScrollToOption(45);
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual("45", CentreLabel(field), "a state change shows on the wheel too, not only in the state");
    }

    /// <summary>The label nearest the centre line, which is the option a reader sees selected.</summary>
    private static string CentreLabel(Node wheel)
    {
        TextNode? nearest = null;
        float distance = float.MaxValue;
        foreach (Node child in wheel.Children)
        {
            if (child is not TextNode text)
                continue;
            float own = MathF.Abs(child.Bounds.Y + (child.Bounds.Height / 2) - (wheel.Bounds.Height / 2));
            if (own < distance)
            {
                distance = own;
                nearest = text;
            }
        }

        return nearest?.Content ?? "?";
    }

    [TestMethod]
    public void AWheelShownAgainStartsOnAnOption()
    {
        AppTheme.ReducesMotion = false;
        var state = new MaterialScrollFieldState(60, 5);
        MaterialScrollFieldNode field = null!;
        var visible = new Signal<bool>(true);
        using var ui = UITest.Mount(
            () => Column(Show(() => visible.Value,
                    () => field = MaterialUI.ScrollField(state, i => $"{i:00}", "Minute").Width(120),
                    () => Spacer().Height(0)))
                .Padding(10).Theme(MaterialTheme.Light),
            new Size(200, 300));
        ui.RunUntilIdle();

        // Start a drag and take the wheel away while it is between two options, as switching forms does.
        Point centre = UITest.CenterOf(field);
        ui.Window.Move(centre);
        ui.Window.Down(centre);
        ui.Window.Move(new Point(centre.X, centre.Y - 26));
        ui.RunUntilIdle();
        visible.Value = false;
        ui.RunUntilIdle();
        visible.Value = true;
        ui.RunUntilIdle();

        Assert.AreEqual(MathF.Round(state.Position), state.Position, 0.01f,
            "a wheel shown again sits on an option rather than half way between two");
        Assert.AreEqual($"{state.SelectedIndex:00}", CentreLabel(field!), "and shows the option it is on");
        ui.Window.Up(new Point(centre.X, centre.Y - 26));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(400));
        ui.RunUntilIdle();
    }

    [TestMethod]
    public void PastTheLastOptionTheWheelCarriesOn()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialScrollFieldState(60, 59);
        MaterialScrollFieldNode field = null!;
        using var ui = UITest.Mount(
            () => Stack(field = MaterialUI.ScrollField(state, i => $"{i:00}", "Minute")).Width(120).Padding(10)
                .Theme(MaterialTheme.Light),
            new Size(160, 200));
        ui.RunUntilIdle();

        // 59 to 00 is one step down, not a run back up the whole list.
        field.Focus();
        ui.RunUntilIdle();
        ui.Press(NamedKey.ArrowDown);
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(0, state.SelectedIndex, "the option after the last is the first");
        Assert.AreEqual(60f, state.Position, 0.01f, "and the position carried on past it");

        // Asking for an option moves the wheel to the nearest one of that value, which keeps the direction it was going.
        state.ScrollToOption(1);
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(1, state.SelectedIndex);
        Assert.AreEqual(61f, state.Position, 0.01f, "still going on, rather than back to the start of the list");
    }

    /// <summary>A field in a page that scrolls, with the motion on, so a settle takes frames.</summary>
    private static UITest MountInPage(MaterialScrollFieldState state, out MaterialScrollFieldNode field, out ScrollViewNode page)
    {
        AppTheme.ReducesMotion = false;
        MaterialScrollFieldNode f = null!;
        ScrollViewNode p = null!;
        UITest ui = UITest.Mount(
            () => p = ScrollView(Column(
                        f = MaterialUI.ScrollField(state, i => $"{i:00}", "Minute").Width(120),
                        Spacer().Height(600))
                    .Gap(12).Padding(12), ScrollAxes.Vertical).ScrollBars(false).Theme(MaterialTheme.Light),
            new Size(300, 300));
        ui.RunUntilIdle();
        // The pointer rests over the field before a gesture starts, so the option's hover layer has faded in and the
        // gesture's samples are timed by the gesture alone.
        ui.Window.Move(UITest.CenterOf(f));
        ui.RunUntilIdle();
        field = f;
        page = p;
        return ui;
    }

    private static void Gesture(UITest ui, Node over, float deltaY, ScrollPhase phase, bool momentum = false)
    {
        Point point = UITest.CenterOf(over);
        ui.Window.Move(point);
        ui.Window.Scroll(new ScrollEvent(point, 0, deltaY) { IsPrecise = true, Phase = phase, IsMomentum = momentum });
        ui.RunUntilIdle();
    }

    [TestMethod]
    public void ATrackpadMovesTheWheelWithTheFingersAndLandsItOnTheNearestOption()
    {
        var state = new MaterialScrollFieldState(60, 30);
        using UITest ui = MountInPage(state, out MaterialScrollFieldNode field, out ScrollViewNode page);

        // Ten small, slow movements, as a trackpad sends: one option's worth in all, not one option each.
        float step = field.ItemSize / 10;
        Gesture(ui, field, 0, ScrollPhase.Began);
        for (int i = 0; i < 5; i++)
        {
            ui.AdvanceTime(TimeSpan.FromMilliseconds(60));
            Gesture(ui, field, step, ScrollPhase.Changed);
        }

        ui.AdvanceTime(TimeSpan.FromMilliseconds(200));
        Assert.AreEqual(30.5f, state.Position, 0.01f, "while the fingers are down the wheel stays where they put it, between two options");
        for (int i = 0; i < 5; i++)
        {
            ui.AdvanceTime(TimeSpan.FromMilliseconds(60));
            Gesture(ui, field, step, ScrollPhase.Changed);
        }

        ui.AdvanceTime(TimeSpan.FromMilliseconds(200));
        // The system's momentum, which follows straight after, neither turns the wheel nor scrolls the page behind it.
        Point point = UITest.CenterOf(field);
        ui.Window.Scroll(new ScrollEvent(point, 0, 0) { IsPrecise = true, Phase = ScrollPhase.Ended });
        ui.Window.Scroll(new ScrollEvent(point, 0, 0) { IsPrecise = true, Phase = ScrollPhase.Began, IsMomentum = true });
        Gesture(ui, field, 30, ScrollPhase.Changed, momentum: true);
        Gesture(ui, field, 0, ScrollPhase.Ended, momentum: true);
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(31, state.SelectedIndex, "an option's height of trackpad turns the wheel one option");
        Assert.AreEqual(31f, state.Position, 0.01f, "and momentum leaves the landed wheel alone");
        Assert.AreEqual(0f, page.ScrollOffset.Y, 0.5f, "and does not scroll the page either");
    }

    [TestMethod]
    public void AQuickFlickLandsOnTheNextOptionAndNoFurther()
    {
        var state = new MaterialScrollFieldState(60, 30);
        using UITest ui = MountInPage(state, out MaterialScrollFieldNode field, out _);

        // A fifth of an option in 10 ms, twenty options a second: too short to be nearer the next option, fast enough to be a
        // fling to it.
        Gesture(ui, field, 0, ScrollPhase.Began);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(10));
        Gesture(ui, field, field.ItemSize / 5, ScrollPhase.Changed);
        Gesture(ui, field, 0, ScrollPhase.Ended);
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(31f, state.Position, 0.01f, "a flick lands on the next option");

        // Three options' worth in one fast stroke still lands one past where it let go, not further on.
        Gesture(ui, field, 0, ScrollPhase.Began);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(10));
        Gesture(ui, field, field.ItemSize * 2.5f, ScrollPhase.Changed);
        Gesture(ui, field, 0, ScrollPhase.Ended);
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(34f, state.Position, 0.01f, "the fling ends on the option after the one it let go past");
    }

    [TestMethod]
    public void ALandingStartsAtTheReleaseSpeedAndStopsOnItsOption()
    {
        // Source: ScrollField.kt uses the pager's snap fling (SnapFlingBehavior.kt, performFling and
        // animateWithTarget): the landing spring takes the release velocity and stops at the option.
        var state = new MaterialScrollFieldState(60, 30);
        using UITest ui = MountInPage(state, out MaterialScrollFieldNode field, out _);
        Point centre = UITest.CenterOf(field);
        float item = field.ItemSize;

        (float first, float furthest) Release(bool flick)
        {
            state.Select(30);
            ui.RunAnimations();
            ui.Window.TouchDown(centre);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
            ui.Window.TouchMove(centre.Offset(0, -12));
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
            ui.Window.TouchMove(centre.Offset(0, -12 - (item * .6f)));
            ui.AdvanceTime(TimeSpan.FromMilliseconds(flick ? 16 : 350));
            ui.Window.TouchUp(centre.Offset(0, -12 - (item * .6f)));
            float released = state.Position;
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
            float first = state.Position - released;
            float furthest = state.Position;
            for (int i = 0; i < 60; i++)
            {
                ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
                furthest = MathF.Max(furthest, state.Position);
            }
            Assert.AreEqual(31f, state.Position, .01f);
            return (first, furthest);
        }

        (float atRest, _) = Release(flick: false);
        (float flicked, float furthest) = Release(flick: true);
        Assert.IsGreaterThan(atRest * 2, flicked, $"a flick carries its speed into the landing ({flicked} against {atRest})");
        Assert.IsLessThanOrEqualTo(31.001f, furthest, "and the landing stops on the option");
    }

    [TestMethod]
    public void AGestureThatBeganOverThePageIsLeftToThePage()
    {
        var state = new MaterialScrollFieldState(60, 30);
        using UITest ui = MountInPage(state, out MaterialScrollFieldNode field, out ScrollViewNode page);

        // A scroll that began below the field and slid under the pointer keeps scrolling the page.
        Point below = new(UITest.CenterOf(field).X, field.Bounds.Bottom + 60);
        ui.Window.Move(below);
        ui.Window.Scroll(new ScrollEvent(below, 0, 0) { IsPrecise = true, Phase = ScrollPhase.Began });
        ui.RunUntilIdle();
        Gesture(ui, field, 20, ScrollPhase.Changed);
        Assert.AreEqual(30f, state.Position, 0.01f, "the field does not take a gesture it did not begin");
        Assert.IsTrue(page.ScrollOffset.Y > 0, "the page goes on scrolling");
        Gesture(ui, field, 0, ScrollPhase.Ended);
    }

    [TestMethod]
    public void APhasedGestureTakesOverAnUnphasedScrollUntilRelease()
    {
        var state = new MaterialScrollFieldState(60, 30);
        using UITest ui = MountInPage(state, out MaterialScrollFieldNode field, out _);
        ui.Scroll(field, 0, field.ItemSize / 4);
        Gesture(ui, field, field.ItemSize / 2, ScrollPhase.Began);
        ui.AdvanceTime(TimeSpan.FromSeconds(1));
        Assert.AreEqual(30.75f, state.Position, 0.01f, "the old timeout must not move a held wheel");
        Assert.IsFalse(ui.Host.Clock.IsRunning);
        Gesture(ui, field, 0, ScrollPhase.Ended);
        ui.RunAnimations();
        Assert.AreEqual(31f, state.Position, 0.01f);
    }

    [TestMethod]
    public void APhaselessPreciseScrollLandsOnceItStops()
    {
        var state = new MaterialScrollFieldState(60, 30);
        using UITest ui = MountInPage(state, out MaterialScrollFieldNode field, out _);

        ui.AdvanceTime(TimeSpan.FromSeconds(5));
        for (int i = 0; i < 3; i++)
        {
            ui.Scroll(field, 0, field.ItemSize / 4);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(20));
        }

        Assert.AreEqual(30.75f, state.Position, 0.01f, "each event moves the wheel by its own distance while they keep coming");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(31f, state.Position, 0.01f, "and once they stop the wheel lands on an option");
    }

    [TestMethod]
    public void NotchesAndKeysAddUpWhileTheWheelIsStillMoving()
    {
        var state = new MaterialScrollFieldState(60, 30);
        using UITest ui = MountInPage(state, out MaterialScrollFieldNode field, out _);

        Point point = UITest.CenterOf(field);
        ui.Window.Move(point);
        for (int i = 0; i < 3; i++)
            ui.Window.Scroll(point, 0, 40, precise: false);
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(33f, state.Position, 0.01f, "three quick notches move three options, though the first had not landed");

        field.Focus();
        ui.RunUntilIdle();
        ui.Press(NamedKey.ArrowDown);
        ui.Press(NamedKey.ArrowDown);
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(35f, state.Position, 0.01f, "two quick presses move two options, from where the first was going");
    }

    [TestMethod]
    public void AFinishedGestureLeavesTheNextOneThatBeganElsewhereToThePage()
    {
        var state = new MaterialScrollFieldState(60, 30);
        using UITest ui = MountInPage(state, out MaterialScrollFieldNode field, out ScrollViewNode page);

        // The field's own gesture, ended without momentum, and fingers that rested on it and lifted without moving.
        Gesture(ui, field, 0, ScrollPhase.Began);
        Gesture(ui, field, field.ItemSize, ScrollPhase.Changed);
        Gesture(ui, field, 0, ScrollPhase.Ended);
        Gesture(ui, field, 0, ScrollPhase.MayBegin);
        Gesture(ui, field, 0, ScrollPhase.Cancelled);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        ui.RunAnimations();
        Assert.AreEqual(31f, state.Position, 0.01f);

        // Then a scroll begun below the field slides under the pointer, and its momentum with it.
        Point below = new(UITest.CenterOf(field).X, field.Bounds.Bottom + 60);
        ui.Window.Move(below);
        ui.Window.Scroll(new ScrollEvent(below, 0, 0) { IsPrecise = true, Phase = ScrollPhase.Began });
        ui.RunUntilIdle();
        Gesture(ui, field, 20, ScrollPhase.Changed);
        float scrolled = page.ScrollOffset.Y;
        Assert.IsTrue(scrolled > 0, "the page goes on scrolling under a gesture the field did not begin");
        Gesture(ui, field, 0, ScrollPhase.Ended);
        Gesture(ui, field, 0, ScrollPhase.Began, momentum: true);
        Gesture(ui, field, 20, ScrollPhase.Changed, momentum: true);
        Gesture(ui, field, 0, ScrollPhase.Ended, momentum: true);
        Assert.IsTrue(page.ScrollOffset.Y > scrolled, "and with its momentum");
        Assert.AreEqual(31f, state.Position, 0.01f, "while the field stays where it was");
    }

    [TestMethod]
    [DataRow(PointerType.Touch)]
    [DataRow(PointerType.Pen)]
    public void AHorizontalStrokeOnAnOptionMovesItsStripWithoutTurningOrSelecting(PointerType pointer)
    {
        // Source: ScrollField.kt uses a VerticalPager. Its scrollable takes only its own axis.
        var state = new MaterialScrollFieldState(60, 30);
        int changes = 0;
        state.SelectedChanged += _ => changes++;
        var field = MaterialUI.ScrollField(state, i => $"{i:00}", "Minute").Width(120);
        var strip = ScrollView(Row(field, Stack().Width(600)), ScrollAxes.Horizontal);
        using var ui = UITest.Mount(() => strip, new Size(300, 300));
        Point middle = UITest.CenterOf(field);
        void Send(PointerEventKind kind, float x, float y) =>
            ui.Window.Pointer(new PointerEvent(kind, new Point(x, y),
                kind == PointerEventKind.Move ? PointerButton.None : PointerButton.Primary)
                { PointerType = pointer, PointerId = 2 });

        Send(PointerEventKind.Down, middle.X, middle.Y + field.ItemSize);
        ui.RunUntilIdle();
        Send(PointerEventKind.Move, middle.X - 40, middle.Y + field.ItemSize - 5);
        Send(PointerEventKind.Up, middle.X - 40, middle.Y + field.ItemSize - 5);
        ui.RunAnimations();
        Assert.AreEqual(40, strip.ScrollOffset.X, .01f);
        Assert.AreEqual(30, state.SelectedIndex);
        Assert.IsFalse(state.IsScrollInProgress);
        Assert.AreEqual(0, changes, "leaving the wheel to scroll sideways cannot click its option");

        middle = UITest.CenterOf(field);
        Send(PointerEventKind.Down, middle.X, middle.Y);
        Send(PointerEventKind.Move, middle.X + 3, middle.Y - field.ItemSize - 8);
        Send(PointerEventKind.Up, middle.X + 3, middle.Y - field.ItemSize - 8);
        ui.RunAnimations();
        Assert.AreEqual(31, state.SelectedIndex);
        Assert.AreEqual(1, changes);
        Assert.AreEqual(40, strip.ScrollOffset.X, .01f);
    }

    [TestMethod]
    public void ASidewaysGestureOverTheFieldScrollsWhateverScrollsSideways()
    {
        var state = new MaterialScrollFieldState(60, 30);
        MaterialScrollFieldNode field = null!;
        ScrollViewNode strip = null!;
        AppTheme.ReducesMotion = false;
        using var ui = UITest.Mount(
            () => strip = ScrollView(Row(
                        field = MaterialUI.ScrollField(state, i => $"{i:00}", "Minute").Width(120),
                        Spacer().Width(600))
                    .Padding(12), ScrollAxes.Horizontal).ScrollBars(false).Theme(MaterialTheme.Light),
            new Size(300, 300));
        ui.RunUntilIdle();

        Point point = UITest.CenterOf(field);
        ui.Window.Move(point);
        ui.Window.Scroll(new ScrollEvent(point, 0, 0) { IsPrecise = true, Phase = ScrollPhase.Began });
        ui.Window.Scroll(new ScrollEvent(point, 30, 2) { IsPrecise = true, Phase = ScrollPhase.Changed });
        ui.Window.Scroll(new ScrollEvent(point, 0, 0) { IsPrecise = true, Phase = ScrollPhase.Ended });
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.IsTrue(strip.ScrollOffset.X > 0, "a mostly sideways gesture scrolls the strip");
        Assert.AreEqual(30f, state.Position, 0.01f, "and leaves the wheel alone");
    }

    /// <summary>The label showing an option, wherever the wheel has put it.</summary>
    private static TextNode LabelOf(Node wheel, string text)
    {
        foreach (Node child in wheel.Children)
        {
            if (child is TextNode label && label.Content == text && label.Bounds.Bottom > 0 && label.Bounds.Y < wheel.Bounds.Height)
                return label;
        }

        throw new AssertFailedException($"No label shows {text}.");
    }

    [TestMethod]
    public void TheSelectedOptionIsLargerAndInOnSurfaceAndTheOthersInOutline()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialScrollFieldState(60, 30);
        MaterialScrollFieldNode field = null!;
        using var ui = UITest.Mount(
            () => Stack(field = MaterialUI.ScrollField(state, i => $"{i:00}", "Minute")).Width(140).Padding(10)
                .Theme(MaterialTheme.Light),
            new Size(200, 200));
        ui.RunUntilIdle();

        Assert.AreEqual(MaterialScrollFieldNode.FieldHeight, field.Bounds.Height, 0.01f, "the field is 120 tall by default");
        Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.SurfaceContainerLowest), field.ResolvedColors.Background,
            "on a surfaceContainerLowest container");
        TextNode selected = LabelOf(field, "30");
        TextNode below = LabelOf(field, "31");
        Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.OnSurface), selected.ResolvedColors.Foreground);
        Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.Outline), below.ResolvedColors.Foreground);
        Assert.AreEqual(64f, selected.Bounds.Height, 0.5f, "the selected option is emphasized display large, taller than its slot");
        Assert.AreEqual(52f, below.Bounds.Height, 0.5f, "its neighbours display medium");
        Assert.AreEqual(1f, below.GroupOpacity, 0.001f, "and they do not fade with distance");
        Assert.AreEqual(field.ItemSize, (below.Bounds.Y + (below.Bounds.Height / 2)) - (selected.Bounds.Y + (selected.Bounds.Height / 2)),
            0.5f, "each option a slot below the last, centred in it");

        // The option that comes to the centre takes the selected look, and keeps the label it had while it came.
        field.Focus();
        ui.RunUntilIdle();
        ui.Press(NamedKey.ArrowDown);
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreSame(below, LabelOf(field, "31"), "an option keeps its label as the wheel turns");
        Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.OnSurface), below.ResolvedColors.Foreground);
        Assert.AreEqual(64f, below.Bounds.Height, 0.5f);
        Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.Outline), selected.ResolvedColors.Foreground,
            "and the one that left it goes back to outline");
        Assert.AreEqual(52f, selected.Bounds.Height, 0.5f);
    }

    [TestMethod]
    public void ANewSelectionGrowsOnTheFastSpatialSpring()
    {
        AppTheme.ReducesMotion = false;
        var state = new MaterialScrollFieldState(60, 30);
        MaterialScrollFieldNode field = null!;
        using var ui = UITest.Mount(
            () => Stack(field = MaterialUI.ScrollField(state, i => $"{i:00}", "Minute")).Width(140).Padding(10)
                .Theme(MaterialTheme.Light),
            new Size(200, 200));
        ui.RunUntilIdle();

        // Move the wheel just past half an option, where the next one becomes the selected one, and hold it there.
        Gesture(ui, field, 0, ScrollPhase.Began);
        Gesture(ui, field, field.ItemSize * 0.6f, ScrollPhase.Changed);
        TextNode next = LabelOf(field, "31");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        float early = next.Bounds.Height;
        Assert.IsTrue(early > 52.5f && early < 63.5f, $"the new selection grows over frames rather than at once: {early}");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        Assert.AreEqual(64f, next.Bounds.Height, 0.5f, "and settles at the selected size");
        Gesture(ui, field, 0, ScrollPhase.Ended);
    }

    [TestMethod]
    public void AMouseClickSelectsTheOptionItStaysOver()
    {
        var state = new MaterialScrollFieldState(60, 30);
        using UITest ui = MountInPage(state, out MaterialScrollFieldNode field, out _);

        // A click on the option below the centre selects it.
        Point below = new(UITest.CenterOf(field).X, UITest.CenterOf(field).Y + field.ItemSize);
        ui.Window.Move(below);
        ui.Window.Down(below);
        ui.Window.Up(below);
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(31f, state.Position, 0.01f, "the option clicked comes to the centre");

        // A mouse that moves over the option it pressed still clicks it, with the same motion.
        Point above = new(UITest.CenterOf(field).X, UITest.CenterOf(field).Y - field.ItemSize);
        ui.Window.Move(above);
        ui.Window.Down(above);
        ui.Window.Move(new Point(above.X, above.Y + 5));
        Assert.AreEqual(31f, state.Position, 0.01f, "a mouse does not drag the wheel");
        ui.Window.Up(new Point(above.X, above.Y + 5));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(48));
        Assert.IsTrue(state.Position is > 30.01f and < 30.99f, $"the wheel turns to the option, but was at {state.Position}");
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(30f, state.Position, 0.01f);

        // One that leaves the option clicks nothing, back over it or not.
        ui.Window.Move(above);
        ui.Window.Down(above);
        ui.Window.Move(UITest.CenterOf(field));
        ui.Window.Move(above);
        ui.Window.Up(above);
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(30f, state.Position, 0.01f);

        // And a press released away from the field leaves no click behind for a later release over it.
        Point centre = UITest.CenterOf(field);
        Point away = new(centre.X, field.Bounds.Bottom + 200);
        ui.Window.Move(below);
        ui.Window.Down(below);
        ui.Window.Up(away);
        ui.Window.Down(away);
        ui.Window.Move(below);
        ui.Window.Up(below);
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(30f, state.Position, 0.01f);
    }

    [TestMethod]
    public void APressCatchesAMovingWheelAndCancellingLandsItOnTheNearestOption()
    {
        var state = new MaterialScrollFieldState(60, 30);
        using UITest ui = MountInPage(state, out MaterialScrollFieldNode field, out _);
        ui.Window.Scroll(UITest.CenterOf(field), 0, 40, precise: false);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(48));
        float caught = state.Position;
        Assert.IsTrue(caught is > 30 and < 31);
        Point point = UITest.CenterOf(field);
        ui.Window.TouchDown(point);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(400));
        Assert.AreEqual(caught, state.Position, .001f, "the numbers stay under the finger until it moves");
        ui.Window.TouchCancel(point);
        ui.RunAnimations();
        Assert.AreEqual(MathF.Round(caught), state.Position, .001f);
        Assert.AreEqual((int)MathF.Round(caught), state.SelectedIndex);
        Assert.IsFalse(state.IsScrollInProgress);
    }

    [TestMethod]
    public void ADriftingFingerStillSelectsTheOptionItTouched()
    {
        var state = new MaterialScrollFieldState(60, 30);
        using UITest ui = MountInPage(state, out MaterialScrollFieldNode field, out _);
        Point centre = UITest.CenterOf(field);
        Point below = new(centre.X, centre.Y + field.ItemSize);
        Point drift = new(below.X, below.Y - 5);
        ui.Window.TouchDown(below);
        ui.Window.TouchMove(drift);
        ui.Window.TouchUp(drift);
        ui.RunAnimations();
        Assert.AreEqual(31, state.SelectedIndex);
    }

    [TestMethod]
    public void AScrollFieldTakesOnlyTouchTravelPastSlopAndDoesNotFlingACancellation()
    {
        var state = new MaterialScrollFieldState(60, 30);
        using UITest ui = MountInPage(state, out MaterialScrollFieldNode field, out _);
        Point start = UITest.CenterOf(field);
        Point end = new(start.X, start.Y - 20);
        for (int i = 0; i < 2; i++)
        {
            ui.Window.TouchDown(start);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(20));
            ui.Window.TouchMove(end);
            ui.RunUntilIdle();
            Assert.AreEqual(30 + (12 / field.ItemSize), state.Position, .002f,
                "the first eight pixels keep an unsteady tap from moving the wheel");
            if (i == 0)
                ui.Window.TouchCancel(end);
            else
                ui.Window.TouchUp(end);
            ui.RunAnimations();
            Assert.AreEqual(30 + i, state.SelectedIndex, "only a released flick carries the wheel to the next item");
        }
    }

    [TestMethod]
    public void APressThatDriftsSidewaysIsStillAClickOnItsOption()
    {
        // Source: DragGestureDetector.kt, TouchSlopDetector: with an orientation the slop is finalChange.mainAxis() alone.
        var state = new MaterialScrollFieldState(60, 30);
        using UITest ui = MountInPage(state, out MaterialScrollFieldNode field, out _);

        Point below = new(UITest.CenterOf(field).X, UITest.CenterOf(field).Y + field.ItemSize);
        ui.Window.Move(below);
        ui.Window.Down(below);
        ui.Window.Move(new Point(below.X + 3, below.Y));
        ui.Window.Up(new Point(below.X + 3, below.Y));
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(31f, state.Position, 0.01f, "the option pressed comes to the centre");
    }

    [TestMethod]
    public void AnOptionOutsideTheListIsTakenAsItsFirstOrLast()
    {
        // Source: ScrollField.kt, rememberScrollFieldState and ScrollFieldState.scrollToOption: coerceIn(0, itemCount - 1).
        Assert.AreEqual(0, new MaterialScrollFieldState(60, -1).SelectedIndex);
        Assert.AreEqual(59, new MaterialScrollFieldState(60, 75).SelectedIndex);
        var state = new MaterialScrollFieldState(60, 30);
        state.ScrollToOption(60);
        Assert.AreEqual(59, state.SelectedIndex);
        state.ScrollToOption(-4);
        Assert.AreEqual(0, state.SelectedIndex);
    }

    /// <summary>Turns a wheel on by one option with a finger; a mouse does not drag it.</summary>
    internal static void SwipeOneOption(UITest ui, Node field)
    {
        Point start = UITest.CenterOf(field);
        float distance = MaterialScrollFieldNode.ItemHeight + MaterialPointerSlop.Touch;
        ui.Window.TouchDown(start);
        for (int i = 1; i <= 8; i++)
        {
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
            ui.Window.TouchMove(new Point(start.X, start.Y - (distance * i / 8)));
        }

        ui.AdvanceTime(TimeSpan.FromMilliseconds(200)); // Held still: no fling.
        ui.Window.TouchUp(new Point(start.X, start.Y - distance));
    }
}
