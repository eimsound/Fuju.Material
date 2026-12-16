using Fuju.Accessibility;
using Fuju.Input;
using Fuju.Testing;
using Fuju.Theming;
using Fuju.Graphics;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialButtonGroupTests
{
    [TestCleanup]
    public void Cleanup() => AppTheme.ReducesMotion = null;

    [TestMethod]
    public void GalleryBoldItalicLeadingButtonKeepsShapeAndFocusRingAlignedAcrossPointerStates()
    {
        using var insetRing = InsetFocusRing.Use();
        AppTheme.ReducesMotion = true;
        foreach (bool initiallySelected in new[] { false, true })
        {
            var bold = new Signal<bool>(initiallySelected);
            var italic = new Signal<bool>(false);
            Node first = MaterialUI.FilledToggleButton("Bold", () => bold.Value, value => bold.Value = value);
            Node second = MaterialUI.FilledToggleButton("Italic", () => italic.Value, value => italic.Value = value);
            Node group = MaterialUI.ConnectedToggleButtonGroup(
                new MaterialButtonGroupItem(first, () => bold.Value),
                new MaterialButtonGroupItem(second, () => italic.Value));
            using var ui = UITest.Mount(() => Column(group).Padding(24).Background(Color.White), new Size(320, 120));
            Node visual = first.Children[0];

            void AssertCorners(float outer, float inner, string state)
            {
                CornerRadii r = visual.CornerRadii;
                Assert.AreEqual(outer, r.TopLeft, 0.01f, $"{state} outer leading top corner");
                Assert.AreEqual(inner, r.TopRight, 0.01f, $"{state} inner top corner");
                Assert.AreEqual(inner, r.BottomRight, 0.01f, $"{state} inner bottom corner");
                Assert.AreEqual(outer, r.BottomLeft, 0.01f, $"{state} outer leading bottom corner");
            }

            Point center = UITest.CenterOf(first);
            Assert.IsTrue(ui.Tab(), "first Tab focuses leading Bold");
            Assert.IsTrue(first.IsFocused);
            ui.RunUntilIdle();
            AssertCorners(20, initiallySelected ? 20 : 8, "keyboard focus");
            List<Quad> keyboardRings = FocusBorderQuads(ui);
            Assert.AreEqual(2, keyboardRings.Count, "focus-visible renders the two-tone focus ring");
            Rect boldBounds = UITest.BoundsOf(visual);
            Assert.IsTrue(keyboardRings.Any(q => MathF.Abs(q.Bounds.X - boldBounds.X) < 0.01f &&
                MathF.Abs(q.Bounds.Y - boldBounds.Y) < 0.01f && MathF.Abs(q.Bounds.Width - boldBounds.Width) < 0.01f &&
                MathF.Abs(q.Bounds.Height - boldBounds.Height) < 0.01f),
                "the outer focus stroke follows Bold's outer visual bounds");
            Assert.IsTrue(keyboardRings.Any(q => MathF.Abs(q.Bounds.X - (boldBounds.X + 1)) < 0.01f &&
                MathF.Abs(q.Bounds.Y - (boldBounds.Y + 1)) < 0.01f && MathF.Abs(q.Bounds.Width - (boldBounds.Width - 2)) < 0.01f &&
                MathF.Abs(q.Bounds.Height - (boldBounds.Height - 2)) < 0.01f),
                "the inner focus stroke is inset by exactly 1dp from the same shape");
            Image keyboardFocus = ui.Capture();
            Assert.IsLessThanOrEqualTo(1, Pixel.Distance(Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Secondary)),
                keyboardFocus[(int)boldBounds.X + 1, (int)(boldBounds.Y + boldBounds.Height / 2)]),
                "the leading-edge focus pixel is the outer secondary stroke");

            ui.Window.Move(center);
            ui.RunUntilIdle();
            _ = ui.Capture(); // Focus + hover frame.
            Assert.IsTrue(first.IsFocused, "pointer movement must not move keyboard focus away from Bold");
            Assert.AreEqual(2, FocusBorderQuads(ui).Count,
                "pointer hover preserves focus-visible styling while Bold remains keyboard-focused");
            AssertCorners(20, initiallySelected ? 20 : 8, "focus plus hover");

            ui.Window.Down(center);
            ui.RunUntilIdle();
            ui.AdvanceTime(TimeSpan.FromMilliseconds(24));
            _ = ui.Capture();
            Assert.AreEqual(0, FocusBorderQuads(ui).Count,
                "pointer press switches modality and removes the keyboard focus ring");
            // Source: ToggleButton.kt, shapeByInteraction: the pressed shape is taken before the checked one.
            AssertCorners(20, 4, "pressed");

            ui.Window.Up(center);
            ui.RunUntilIdle();
            _ = ui.Capture();
            Assert.AreEqual(!initiallySelected, bold.Value, "pointer release toggles Bold");
            AssertCorners(20, !initiallySelected ? 20 : 8, "release after toggling selection");

            Point outside = new(300, 100);
            ui.Window.Move(outside);
            ui.RunUntilIdle();
            ui.Window.Move(center);
            ui.RunUntilIdle();
            Image hover = ui.Capture();
            Assert.IsTrue(first.IsFocused);
            Assert.AreEqual(0, FocusBorderQuads(ui).Count,
                "after pointer activation, ordinary mouse hover does not keep keyboard focus-visible styling");
            AssertCorners(20, !initiallySelected ? 20 : 8, "post-release mouse hover");

            Rect firstBounds = UITest.BoundsOf(visual);
            Rect secondBounds = UITest.BoundsOf(second.Children[0]);
            foreach (Quad ring in keyboardRings)
                Assert.IsTrue(ring.Bounds.Right < secondBounds.X,
                    $"Bold focus ring must not cross into adjacent Italic: ring={ring.Bounds.X},{ring.Bounds.Width}; italic={secondBounds.X},{secondBounds.Width}");
            Assert.IsTrue(firstBounds.Right < secondBounds.Right);
        }
    }

    private static List<Quad> FocusBorderQuads(UITest ui)
    {
        List<Quad> result = [];
        foreach (Quad q in ui.Scene.Quads)
            if (q.BorderColor.A > 0 && (q.BorderWidths.Left > 0 || q.BorderWidths.Top > 0)) result.Add(q);
        return result;
    }

    [TestMethod]
    public void GalleryBoldItalicConnectedToggleMorphsInRtlWithoutClippingFocusRing()
    {
        using var insetRing = InsetFocusRing.Use();
        AppTheme.ReducesMotion = false;
        var bold = new Signal<bool>(false);
        var italic = new Signal<bool>(false);
        Node first = MaterialUI.FilledToggleButton("Bold", () => bold.Value, value => bold.Value = value);
        Node second = MaterialUI.FilledToggleButton("Italic", () => italic.Value, value => italic.Value = value);
        Node group = MaterialUI.ConnectedToggleButtonGroup(
            new MaterialButtonGroupItem(first, () => bold.Value),
            new MaterialButtonGroupItem(second, () => italic.Value));
        using var ui = UITest.Mount(
            () => Column(group).Direction(LayoutDirection.RightToLeft).Padding(24).Background(Color.White), new Size(320, 120));
        Node visual = first.Children[0];
        Rect bounds = UITest.BoundsOf(visual);
        Assert.AreEqual(8, visual.CornerRadii.TopLeft, 0.01f, "RTL mirrors Bold's inner leading corner");
        Assert.AreEqual(20, visual.CornerRadii.TopRight, 0.01f, "RTL keeps Bold's physical outer corner pill shaped");

        Assert.IsTrue(ui.Tab(), "first Tab focuses Bold in RTL too");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(80));
        List<Quad> focusRings = FocusBorderQuads(ui);
        Assert.AreEqual(2, focusRings.Count);
        Assert.IsTrue(focusRings.All(ring => ring.Bounds.X >= bounds.X && ring.Bounds.Right <= bounds.Right &&
            ring.Bounds.Y >= bounds.Y && ring.Bounds.Bottom <= bounds.Bottom),
            "both RTL focus strokes stay inside the same connected visual clip bounds");

        Point point = UITest.CenterOf(first);
        ui.Window.Move(point);
        ui.Window.Down(point);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(24));
        CornerRadii pressed = visual.CornerRadii;
        Assert.AreEqual(20, pressed.TopRight, 0.01f, "outer RTL corner remains a pill while pressed");
        Assert.IsGreaterThan(4, pressed.TopLeft, "inner RTL corner begins at Small");
        Assert.IsLessThan(8, pressed.TopLeft, "inner RTL corner morphs toward ExtraSmall");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(120));
        Assert.IsTrue(FocusBorderQuads(ui).All(ring => ring.Bounds.X >= bounds.X && ring.Bounds.Right <= bounds.Right &&
            ring.Bounds.Y >= bounds.Y && ring.Bounds.Bottom <= bounds.Bottom),
            "the focus-ring exit remains clipped to Bold while the spring runs");
        ui.Window.Up(point);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(80));
    }

    [TestMethod]
    public void StandardGroupKeepsEachButtonIndependentlyOperableAndUsesTwelvePixelGap()
    {
        int first = 0, second = 0;
        Node a = MaterialUI.FilledButton("First", () => first++);
        Node b = MaterialUI.FilledButton("Second", () => second++);
        Node group = MaterialUI.ButtonGroup(a, b);
        using var ui = UITest.Mount(() => group, new Size(400, 120));

        Assert.AreEqual(12, UITest.BoundsOf(b).X - (UITest.BoundsOf(a).X + UITest.BoundsOf(a).Width), 0.01f);
        ui.Click(a);
        Assert.AreEqual(1, first);
        Assert.AreEqual(0, second);
        Assert.AreEqual(SemanticRole.Button, ui.FindAccessible(SemanticRole.Button, "First").Role);
    }

    [TestMethod]
    public void ConnectedGroupUsesTwoPixelGapAndDoesNotShareToggleActions()
    {
        bool one = false, two = false;
        Node a = MaterialUI.FilledToggleButton("One", () => one, value => one = value);
        Node b = MaterialUI.FilledToggleButton("Two", () => two, value => two = value);
        Node group = MaterialUI.ConnectedButtonGroup(a, b);
        using var ui = UITest.Mount(() => group, new Size(400, 120));

        Assert.AreEqual(2, UITest.BoundsOf(b).X - (UITest.BoundsOf(a).X + UITest.BoundsOf(a).Width), 0.01f);
        ui.Click(b);
        Assert.IsFalse(one);
        Assert.IsTrue(two);
        Assert.AreEqual(SemanticRole.CheckBox, ui.FindAccessible(SemanticRole.CheckBox, "Two").Role);
    }

    [TestMethod]
    public void ConnectedCornersAreOuterPillsInnerTokenCornersAndMirrorInRtl()
    {
        Node a = MaterialUI.FilledToggleButton("One", static () => false, static _ => { });
        Node b = MaterialUI.FilledToggleButton("Two", static () => false, static _ => { });
        using (var ui = UITest.Mount(() => MaterialUI.ConnectedButtonGroup(a, b), new Size(360, 120)))
        {
            Assert.AreEqual(a.Children[0].Bounds.Height / 2, a.Children[0].CornerRadii.TopLeft, 0.01f);
            Assert.AreEqual(8, a.Children[0].CornerRadii.TopRight, 0.01f);
            Assert.AreEqual(8, b.Children[0].CornerRadii.TopLeft, 0.01f);
            Assert.AreEqual(b.Children[0].Bounds.Height / 2, b.Children[0].CornerRadii.TopRight, 0.01f);
        }

        a = MaterialUI.FilledToggleButton("One", static () => false, static _ => { });
        b = MaterialUI.FilledToggleButton("Two", static () => false, static _ => { });
        using var rtl = UITest.Mount(
            () => Column(MaterialUI.ConnectedButtonGroup(a, b)).Direction(LayoutDirection.RightToLeft), new Size(360, 120));
        Assert.AreEqual(8, a.Children[0].CornerRadii.TopLeft, 0.01f);
        Assert.AreEqual(a.Children[0].Bounds.Height / 2, a.Children[0].CornerRadii.TopRight, 0.01f);
        Assert.AreEqual(b.Children[0].Bounds.Height / 2, b.Children[0].CornerRadii.TopLeft, 0.01f);
        Assert.AreEqual(8, b.Children[0].CornerRadii.TopRight, 0.01f);
    }

    [TestMethod]
    public void ConnectedPressedInnerCornerMorphsThroughAnIntermediateFrame()
    {
        Node a = MaterialUI.FilledToggleButton("One", static () => false, static _ => { });
        Node b = MaterialUI.FilledToggleButton("Two", static () => false, static _ => { });
        using var ui = UITest.Mount(() => MaterialUI.ConnectedButtonGroup(a, b), new Size(360, 120));
        Point point = UITest.CenterOf(a);
        ui.Window.Move(point);
        ui.Window.Down(point);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(24));
        float inner = a.Children[0].CornerRadii.TopRight;
        Assert.IsGreaterThan(4, inner);
        Assert.IsLessThan(8, inner, "the connected pressed corner moves from Small toward ExtraSmall");
        ui.Window.Up(point);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
    }

    [TestMethod]
    public void ConnectedSelectionMorphsTheSelectedSegmentToTheFullCheckedShape()
    {
        var first = new Signal<bool>(false);
        var second = new Signal<bool>(false);
        Node a = MaterialUI.FilledToggleButton("One", () => first.Value, value => first.Value = value);
        Node b = MaterialUI.FilledToggleButton("Two", () => second.Value, value => second.Value = value);
        using var ui = UITest.Mount(() => Column(MaterialUI.ConnectedToggleButtonGroup(
            new MaterialButtonGroupItem(a, () => first.Value),
            new MaterialButtonGroupItem(b, () => second.Value))).Padding(16)
            .Background(Color.White).Theme(MaterialTheme.Light), new Size(360, 120));

        first.Value = true;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(24));
        float intermediate = a.Children[0].CornerRadii.TopRight;
        Assert.IsGreaterThan(8, intermediate);
        Assert.IsLessThan(a.Children[0].Bounds.Height / 2, intermediate, "the selected checked shape rounds the inner corners to Full");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        Assert.AreEqual(a.Children[0].Bounds.Height / 2, a.Children[0].CornerRadii.TopRight, 0.01f);
        Rect selected = UITest.BoundsOf(a.Children[0]);
        // Inside the toggle's own checked square (12 px) but outside the group's Full pill (20 px): the container must
        // be the group shape, not the button's private morph.
        Pixel corner = ui.Capture()[(int)(selected.Right - 6), (int)(selected.Y + 2)];
        Assert.AreEqual(Pixel.Of(Color.White), corner, "the selected container is the group's Full pill");
    }

    [TestMethod]
    public void PressedStandardItemBumpsWidthAndCompressesNeighborBetweenFrames()
    {
        Node a = MaterialUI.FilledButton("Save", static () => { });
        Node b = MaterialUI.OutlinedButton("More options", static () => { });
        using var ui = UITest.Mount(() => MaterialUI.ButtonGroup(a, b), new Size(400, 120));
        float initialA = UITest.BoundsOf(a).Width;
        float initialB = UITest.BoundsOf(b).Width;
        Point center = UITest.CenterOf(a);
        ui.Window.Move(center);
        ui.Window.Down(center);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(24));
        float intermediateA = UITest.BoundsOf(a).Width;
        float intermediateB = UITest.BoundsOf(b).Width;
        Assert.IsGreaterThan(initialA, intermediateA, "FastSpatial starts the pressed width bump");
        Assert.IsLessThan(initialB, intermediateB, "the adjacent item contracts in the same frame");
        ui.Window.Up(center);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
    }

    [TestMethod]
    public void QuickClickStillShowsMostOfTheBumpBeforeItCollapses()
    {
        // Source: ButtonGroup.kt, EnlargeOnPressNode: on release, `waitUntil { pressedAnimatable.value > 0.75f }` and only
        // then animate back to 0.
        Node a = MaterialUI.FilledButton("Save the document", static () => { });
        Node b = MaterialUI.OutlinedButton("More options", static () => { });
        using var ui = UITest.Mount(() => MaterialUI.ButtonGroup(a, b), new Size(500, 120));
        float initial = UITest.BoundsOf(a).Width;
        float full = MathF.Min(MaterialButtonGroupTokens.ExpandedRatio * initial, MaterialButtonGroupTokens.CompressionLimit);
        Point center = UITest.CenterOf(a);
        ui.Window.Move(center);
        ui.Window.Down(center);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        float atRelease = UITest.BoundsOf(a).Width - initial;
        Assert.IsLessThan(0.75f * full, atRelease, "the click is released before the bump is three quarters grown");
        ui.Window.Up(center);
        float peak = atRelease;
        for (int frame = 0; frame < 40; frame++)
        {
            ui.AdvanceTime(TimeSpan.FromMilliseconds(8));
            peak = MathF.Max(peak, UITest.BoundsOf(a).Width - initial);
        }
        Assert.IsGreaterThan(0.75f * full - 1, peak, "the bump goes on past three quarters after the release");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(1000));
        Assert.AreEqual(initial, UITest.BoundsOf(a).Width, 0.5f, "and then collapses");
    }

    [TestMethod]
    public void BumpTakesUpToTheContentPaddingFromANeighbourWhateverItsWidth()
    {
        // Source: ButtonGroup.kt: targetGrowth = progress * min(expandedRatio * width, compressionLimit), the limit being
        // ButtonDefaults.ContentPadding's end padding (24), and the neighbour gives up to its whole width.
        AppTheme.ReducesMotion = true;
        Node wide = MaterialUI.FilledButton("A label long enough for the limit to bind", static () => { });
        Node small = MaterialUI.FilledIconButton("More", Glyphs.More, static () => { });
        using var ui = UITest.Mount(() => MaterialUI.ButtonGroup(wide, small), new Size(700, 120));
        float initialWide = UITest.BoundsOf(wide).Width;
        float initialSmall = UITest.BoundsOf(small).Width;
        Assert.IsGreaterThan(24 / MaterialButtonGroupTokens.ExpandedRatio, initialWide);
        Assert.AreEqual(48, initialSmall, 0.01f);
        Point center = UITest.CenterOf(wide);
        ui.Window.Move(center);
        ui.Window.Down(center);
        ui.RunUntilIdle();
        Assert.AreEqual(initialWide + 24, UITest.BoundsOf(wide).Width, 0.5f, "the pressed button grows by the 24 px limit");
        Assert.AreEqual(initialSmall - 24, UITest.BoundsOf(small).Width, 0.5f, "which its 48 px neighbour gives up");
        ui.Window.Up(center);
        ui.RunUntilIdle();
    }

    [TestMethod]
    public void OverflowTriggerStaysOutOfTheRowWhenEveryActionFits()
    {
        Node a = MaterialUI.FilledButton("Copy", static () => { });
        Node b = MaterialUI.FilledTonalButton("Paste", static () => { });
        Node c = MaterialUI.OutlinedButton("Cut", static () => { });
        Node group = MaterialUI.ButtonGroupWithOverflow(
            new MaterialButtonGroupAction(a, "Copy", static () => { }),
            new MaterialButtonGroupAction(b, "Paste", static () => { }),
            new MaterialButtonGroupAction(c, "Cut", static () => { }));
        using var ui = UITest.Mount(() => Column(group), new Size(500, 120));
        ui.RunUntilIdle();
        Node trigger = group.Children[^1];

        Assert.IsGreaterThanOrEqualTo(group.Bounds.Right, trigger.Bounds.X,
            "a trigger the row does not need is placed past the group's edge, where the group clips it");
        Assert.IsFalse(trigger.IsFocusable, "and it cannot be reached");
        Assert.Throws<UITestException>(() => ui.FindAccessible(SemanticRole.Button, "More options"));
        Assert.IsTrue(a.Bounds.Right <= group.Bounds.Right && c.Bounds.Right <= group.Bounds.Right,
            "every action stays in the row");
    }

    [TestMethod]
    public void OverflowTriggerIsTheFilledMoreOptionsButtonUnderAPlainTooltip()
    {
        Node a = MaterialUI.FilledButton("Copy", static () => { });
        Node b = MaterialUI.FilledTonalButton("Paste", static () => { });
        Node group = MaterialUI.ButtonGroupWithOverflow(
            [
                new MaterialButtonGroupAction(a, "Copy", static () => { }),
                new MaterialButtonGroupAction(b, "Paste", static () => { }),
            ]).Width(120);
        using var ui = UITest.Mount(() => Column(group).Theme(MaterialTheme.Light), new Size(300, 160));
        ui.RunUntilIdle();

        // ButtonGroupDefaults.OverflowIndicator: a filled icon button whose content description is the "More options"
        // string, inside a plain tooltip that says the same.
        Node trigger = ui.FindAccessible(SemanticRole.Button, MaterialButtonGroup.OverflowName).Node!;
        Image shot = ui.Capture();
        Rect bounds = UITest.BoundsOf(trigger);
        Pixel primary = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Primary));
        Assert.IsLessThan(6, Pixel.Distance(primary, shot[(int)bounds.X + 5, (int)(bounds.Y + (bounds.Height / 2))]),
            "the trigger's container is filled with the primary role");

        Point centre = UITest.CenterOf(trigger);
        ui.Window.Move(centre);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(900));
        Assert.IsNotNull(ToolTipBehaviour.Of(trigger), "the trigger carries a tooltip");
        Assert.IsNotNull(ui.FindByText(MaterialButtonGroup.OverflowName), "and it reads More options");
        ui.Platform.Locale = UiLocale.FromPreferences(["zh-CN"]);
        ui.RunUntilIdle();
        Assert.AreSame(trigger, ui.FindAccessible(SemanticRole.Button, "更多选项").Node);
        Assert.IsNotNull(ui.FindByText("更多选项"));
    }

    [TestMethod]
    public void PressedLastVisibleOverflowActionDoesNotUseHiddenNeighborToGrowPastTrigger()
    {
        Node a = MaterialUI.FilledButton("A", static () => { });
        Node b = MaterialUI.FilledButton("B", static () => { });
        Node c = MaterialUI.FilledButton("C", static () => { });
        Node group = MaterialUI.ButtonGroupWithOverflow(
            new MaterialButtonGroupAction(a, "A", static () => { }),
            new MaterialButtonGroupAction(b, "B", static () => { }),
            new MaterialButtonGroupAction(c, "C", static () => { }));
        using var ui = UITest.Mount(() => Column(group), new Size(190, 120));
        Node overflow = ui.FindAccessible(SemanticRole.Button, "More options").Node!;
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.Button, "B"),
            $"the boundary fixture must expose A and B before C overflows; A={a.Bounds.Width}, B={b.Bounds.Width}, trigger={overflow.Bounds.Width}");
        Assert.Throws<UITestException>(() => ui.FindAccessible(SemanticRole.Button, "C"));
        float beforeA = a.Bounds.Width;
        float beforeB = b.Bounds.Width;
        Point center = UITest.CenterOf(b);

        ui.Window.Move(center);
        ui.Window.Down(center);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(24));

        Assert.IsGreaterThan(beforeB, b.Bounds.Width, "the pressed visible item begins its width bump");
        Assert.IsLessThan(beforeA, a.Bounds.Width, "compression is taken from its visible neighbour");
        Assert.IsLessThanOrEqualTo(190, overflow.Bounds.Right,
            $"the overflow target remains inside the constrained row while pressed: A={a.Bounds.Width}, B={b.Bounds.Width}, trigger={overflow.Bounds.X}..{overflow.Bounds.Right}");
        Assert.IsLessThanOrEqualTo(190, group.Bounds.Width);
        ui.Window.Up(center);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
    }

    [TestMethod]
    public void ReducedMotionSnapsTheGroupBumpAndDisabledButtonsDoNotBumpOrActivate()
    {
        AppTheme.ReducesMotion = true;
        int clicks = 0;
        Node a = MaterialUI.FilledButton("Save", () => clicks++);
        Node b = MaterialUI.OutlinedButton("More", static () => { }).Enabled(false);
        using var ui = UITest.Mount(() => MaterialUI.ButtonGroup(a, b), new Size(400, 120));
        float initialA = UITest.BoundsOf(a).Width;
        Point center = UITest.CenterOf(a);
        ui.Window.Move(center);
        ui.Window.Down(center);
        ui.RunUntilIdle();
        Assert.IsGreaterThan(initialA, UITest.BoundsOf(a).Width, "reduced motion snaps to the bumped width");
        ui.Window.Up(center);
        Assert.AreEqual(1, clicks, "the enabled action still activates exactly once");
        ui.Click(b);
        Assert.AreEqual(1, clicks, "the disabled neighbour cannot activate it");
        Assert.IsTrue(ui.Tab());
        Assert.IsTrue(a.IsFocused, "the enabled button receives focus");
    }

    [TestMethod]
    public void StandardWithOverflowKeepsHiddenActionsOutOfTheRowAndRestoresFocusAfterMenuDismissal()
    {
        int[] calls = new int[4];
        MaterialButtonGroupAction[] actions = Enumerable.Range(0, 4).Select(i =>
        {
            string label = $"Action {i + 1}";
            return new MaterialButtonGroupAction(MaterialUI.FilledButton(label, () => calls[i]++), label, () => calls[i]++);
        }).ToArray();
        Node group = MaterialUI.ButtonGroupWithOverflow(actions);
        using var ui = UITest.Mount(() => Column(group), new Size(180, 120));
        Node overflow = ui.FindAccessible(SemanticRole.Button, "More options").Node!;

        Assert.IsLessThanOrEqualTo(180, UITest.BoundsOf(group).Width);
        Assert.IsTrue(UITest.BoundsOf(overflow).Right <= 180);
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.Button, "Action 1"));
        Assert.Throws<UITestException>(() => ui.FindAccessible(SemanticRole.Button, "Action 4"));
        Assert.IsFalse(actions[3].Button.IsFocused);

        Assert.IsTrue(ui.Focus(actions[0].Button));
        ui.Size = new Size(120, 120);
        ui.RunUntilIdle();
        Assert.IsTrue(overflow.IsFocused, "resizing a focused action out of the row transfers focus to overflow");
        ui.Size = new Size(180, 120);
        ui.RunUntilIdle();
        Assert.IsTrue(actions[0].Button.IsFocused, "widening restores focus to the action that was hidden");
        Assert.IsTrue(ui.Press(Key.Tab));
        Assert.IsTrue(overflow.IsFocused, "Tab follows visible buttons to the overflow trigger");
        Assert.IsTrue(ui.Press(Key.Enter));
        Assert.AreEqual(1, ui.Host.OpenPopupHosts.Count);
        Assert.Throws<UITestException>(() => ui.FindAccessible(SemanticRole.MenuItem, "Action 1"),
            "visible inline actions are not duplicated in the overflow menu");
        Assert.IsTrue(ui.FindAccessible(SemanticRole.MenuItem, "Action 4").Bounds.Height > 0);
        Assert.IsTrue(ui.Press(Key.Escape));
        Assert.AreEqual(0, ui.Host.OpenPopupHosts.Count);
        Assert.AreSame(overflow, overflow.WindowHost?.FocusedNode);

        ui.Click(overflow);
        Assert.AreEqual(1, ui.Host.OpenPopupHosts.Count);
        ui.Size = new Size(120, 120);
        ui.RunUntilIdle();
        Assert.AreEqual(0, ui.Host.OpenPopupHosts.Count,
            "resizing while the flyout is open closes its snapshot before the hidden set changes");
        overflow = ui.FindAccessible(SemanticRole.Button, "More options").Node!;
        ui.Click(overflow);
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.MenuItem, "Action 1"),
            "reopening after resize regenerates entries from the current hidden set");
        ui.Click(ui.FindAccessible(SemanticRole.MenuItem, "Action 4").Node!);
        Assert.AreEqual(1, calls[3], "the overflow menu invokes the caller-supplied action once");
        Assert.AreEqual(0, calls.Take(3).Sum());

        Assert.IsTrue(ui.Focus(overflow));
        Assert.IsTrue(ui.Press(Key.Enter), "Enter opens the overflow menu from its trigger");
        Assert.IsTrue(ui.Press(Key.FromNamed(NamedKey.End)), "End moves to the last hidden action");
        Assert.IsTrue(ui.Press(Key.Enter), "Enter invokes the focused hidden action");
        Assert.AreEqual(2, calls[3], "keyboard selection also invokes the equivalent action once");

        ui.Size = new Size(500, 120);
        ui.RunUntilIdle();
        Assert.Throws<UITestException>(() => ui.FindAccessible(SemanticRole.Button, "More options"));
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.Button, "Action 4"), "widening restores the original button");
        Assert.IsTrue(actions[0].Button.IsFocused, "widening returns focus from the disappearing overflow trigger");
    }

    [TestMethod]
    public void StandardWithOverflowShowsEveryButtonWhenWideAndPreservesDisabledState()
    {
        var calls = new int[3];
        var actions = Enumerable.Range(0, 3).Select(i =>
        {
            var button = MaterialUI.FilledButton($"Wide {i}", () => calls[i]++);
            if (i == 2) button.Enabled(false);
            return new MaterialButtonGroupAction(button, $"Wide {i}", () => calls[i]++);
        }).ToArray();
        Node group = MaterialUI.ButtonGroupWithOverflow(actions);
        using var ui = UITest.Mount(() => Column(group), new Size(500, 120));
        Assert.Throws<UITestException>(() => ui.FindAccessible(SemanticRole.Button, "More options"));
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Button, "Wide 0").Bounds.X < ui.FindAccessible(SemanticRole.Button, "Wide 1").Bounds.X,
            "wide LTR resize preserves logical action order");
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Button, "Wide 0").Bounds.Width >= MaterialButton.TouchTargetSize);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Button, "Wide 1").Bounds.Width >= MaterialButton.TouchTargetSize);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Button, "Wide 2").IsDisabled);
        Assert.IsTrue(ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.Button, "Wide 0"), SemanticAction.Click));
        Assert.IsFalse(ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.Button, "Wide 2"), SemanticAction.Click));
        Assert.AreEqual(1, calls[0]);
        Assert.AreEqual(0, calls[2]);

        ui.Size = new Size(120, 120);
        ui.RunUntilIdle();
        Node overflow = ui.FindAccessible(SemanticRole.Button, "More options").Node!;
        Assert.IsTrue(UITest.BoundsOf(overflow).Width > 0);
        ui.Click(overflow);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.MenuItem, "Wide 2").IsDisabled,
            "a hidden disabled button remains disabled in its overflow action");
        ui.Press(Key.Escape);
        ui.Size = new Size(500, 120);
        ui.RunUntilIdle();
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Button, "Wide 0").Bounds.X < ui.FindAccessible(SemanticRole.Button, "Wide 1").Bounds.X,
            "widening back to LTR keeps the original order");
    }

    [TestMethod]
    public void StandardWithOverflowPlacesItsTriggerAtLogicalTrailingEdgeInRtl()
    {
        var actions = Enumerable.Range(0, 4).Select(i =>
        {
            string label = $"RTL {i}";
            return new MaterialButtonGroupAction(MaterialUI.FilledButton(label, static () => { }), label, static () => { });
        }).ToArray();
        Node group = MaterialUI.ButtonGroupWithOverflow(actions);
        using var ui = UITest.Mount(() => Column(group).Direction(LayoutDirection.RightToLeft), new Size(180, 120));
        Node overflow = ui.FindAccessible(SemanticRole.Button, "More options").Node!;
        Node first = ui.FindAccessible(SemanticRole.Button, "RTL 0").Node!;
        Assert.IsTrue(UITest.BoundsOf(overflow).X < UITest.BoundsOf(first).X,
            $"the RTL trigger is physically before the first action at logical trailing edge: trigger={UITest.BoundsOf(overflow).X}, first={UITest.BoundsOf(first).X}");
    }

    [TestMethod]
    public void StandardWithOverflowMirrorsOnceAndKeepsLtrOrderThroughResize()
    {
        var actions = Enumerable.Range(0, 4).Select(i =>
        {
            string label = $"LTR {i}";
            return new MaterialButtonGroupAction(MaterialUI.FilledButton(label, static () => { }), label, static () => { });
        }).ToArray();
        Node group = MaterialUI.ButtonGroupWithOverflow(actions);
        using var ui = UITest.Mount(() => Column(group), new Size(180, 120));
        Node overflow = ui.FindAccessible(SemanticRole.Button, "More options").Node!;
        Node first = ui.FindAccessible(SemanticRole.Button, "LTR 0").Node!;
        Assert.IsTrue(first.Bounds.Right < overflow.Bounds.X,
            $"LTR actions lead the trigger: first={first.Bounds.X}..{first.Bounds.Right}, trigger={overflow.Bounds.X}..{overflow.Bounds.Right}");

        ui.Size = new Size(500, 120);
        ui.RunUntilIdle();
        Assert.Throws<UITestException>(() => ui.FindAccessible(SemanticRole.Button, "More options"));
        Assert.IsTrue(UITest.BoundsOf(actions[0].Button).X < UITest.BoundsOf(actions[1].Button).X,
            $"wide LTR resize restores natural start-to-end order: first={UITest.BoundsOf(actions[0].Button)}, second={UITest.BoundsOf(actions[1].Button)}, group={UITest.BoundsOf(group)}");
    }

    [TestMethod]
    public void StandardWithOverflowRestoresCallerFocusableAndSemanticHiddenSettings()
    {
        Node explicitlyNotFocusable = MaterialUI.FilledButton("Not focusable", static () => { }).Focusable(false);
        Node explicitlyHidden = MaterialUI.FilledButton("Hidden semantic", static () => { }).AccessibilityHidden(true);
        var actions = new[]
        {
            new MaterialButtonGroupAction(MaterialUI.FilledButton("One", static () => { }), "One", static () => { }),
            new MaterialButtonGroupAction(MaterialUI.FilledButton("Two", static () => { }), "Two", static () => { }),
            new MaterialButtonGroupAction(explicitlyNotFocusable, "Not focusable", static () => { }),
            new MaterialButtonGroupAction(explicitlyHidden, "Hidden semantic", static () => { })
        };
        Node group = MaterialUI.ButtonGroupWithOverflow(actions);
        using var ui = UITest.Mount(() => Column(group), new Size(500, 120));
        Assert.IsFalse(explicitlyNotFocusable.IsFocusable);
        Assert.Throws<UITestException>(() => ui.FindAccessible(SemanticRole.Button, "Hidden semantic"));

        ui.Size = new Size(180, 120);
        ui.RunUntilIdle();
        ui.Size = new Size(500, 120);
        ui.RunUntilIdle();

        Assert.IsFalse(explicitlyNotFocusable.IsFocusable,
            "restoring a row item preserves the caller's explicit Focusable(false)");
        Assert.Throws<UITestException>(() => ui.FindAccessible(SemanticRole.Button, "Hidden semantic"),
            "restoring a row item preserves the caller's explicit AccessibilityHidden(true)");
    }

    [TestMethod]
    public void StandardWithOverflowClipsPointerHitsOutsideItsVisibleRow()
    {
        int hiddenCalls = 0;
        Node group = MaterialUI.ButtonGroupWithOverflow(
            new MaterialButtonGroupAction(MaterialUI.FilledButton("A", static () => { }), "A", static () => { }),
            new MaterialButtonGroupAction(MaterialUI.FilledButton("B", static () => { }), "B", static () => { }),
            new MaterialButtonGroupAction(MaterialUI.FilledButton("C", () => hiddenCalls++), "C", () => hiddenCalls++))
            .Width(120);
        using var ui = UITest.Mount(() => Column(group), new Size(300, 100));
        Assert.Throws<UITestException>(() => ui.FindAccessible(SemanticRole.Button, "C"));
        ui.Window.Click(new Point(160, 24));
        Assert.AreEqual(0, hiddenCalls,
            "a click inside the window but beyond the clipped row cannot reach the hidden original button");
    }

    [TestMethod]
    public void ClickingAConnectedToggleDoesNotFirstMoveTowardTheUnselectedShape()
    {
        var first = new Signal<bool>(false);
        Node a = MaterialUI.FilledToggleButton("One", () => first.Value, value => first.Value = value);
        Node b = MaterialUI.FilledToggleButton("Two", static () => false, static _ => { });
        using var ui = UITest.Mount(() => MaterialUI.ConnectedToggleButtonGroup(
            new MaterialButtonGroupItem(a, () => first.Value),
            new MaterialButtonGroupItem(b, static () => false)), new Size(360, 120));

        Point point = UITest.CenterOf(a);
        ui.Window.Move(point);
        ui.Window.Down(point);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        float pressed = a.Children[0].CornerRadii.TopRight;
        Assert.IsLessThan(8, pressed, "the press takes the connected inner corner toward the pressed token");

        ui.Window.Up(point);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(48));
        float released = a.Children[0].CornerRadii.TopRight;
        Assert.IsGreaterThan(8, released, "the release goes straight to the selected Full shape");
        Assert.IsGreaterThan(pressed, released, "the shape never moves back toward the unselected rest corner first");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        Assert.AreEqual(a.Children[0].Bounds.Height / 2, a.Children[0].CornerRadii.TopRight, 0.01f);
    }
}
