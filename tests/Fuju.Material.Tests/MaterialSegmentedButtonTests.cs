using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialSegmentedButtonTests
{
    [TestCleanup]
    public void Cleanup() => AppTheme.ReducesMotion = null;

    [TestMethod]
    public void SingleChoiceIsReactiveAccessibleAndActivatesByKeyboard()
    {
        var selected = new Signal<int>(0);
        Node group = MaterialUI.SingleChoiceSegmentedButton(() => selected.Value, value => selected.Value = value,
            new("Day"), new("Week", enabled: false, selectedIcon: Glyphs.Checkmark), new("Month"));
        using var ui = UITest.Mount(() => Column(group).Padding(12), new Size(320, 100));

        Assert.AreEqual(SemanticRole.RadioGroup, ui.FindAccessible(SemanticRole.RadioGroup).Role);
        Assert.AreEqual(0, selected.Value);
        ui.Tab();
        ui.Press(Key.FromNamed(NamedKey.ArrowRight));
        Assert.AreEqual(2, selected.Value, "ArrowRight selects the next enabled item, skipping Week.");
        Assert.IsTrue(group.Children[2].IsFocused);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.RadioButton, "Month").Toggled);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.RadioButton, "Week").IsDisabled);
        Assert.IsFalse(ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.RadioButton, "Week"), SemanticAction.Click));
        Assert.AreEqual(2, selected.Value);
        Assert.IsTrue(ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.RadioButton, "Day"), SemanticAction.Click));
        Assert.AreEqual(0, selected.Value);
        ui.Click(group.Children[2]);
        Assert.AreEqual(2, selected.Value, "Pointer activation selects the segment.");
    }

    [TestMethod]
    public void MultiChoiceTogglesIndependentlyAndDisabledItemStaysDisabled()
    {
        var selected = new Signal<HashSet<int>>(new HashSet<int>());
        Node group = MaterialUI.MultiChoiceSegmentedButton(() => selected.Value,
            (index, value) =>
            {
                var next = new HashSet<int>(selected.Value);
                if (value) next.Add(index); else next.Remove(index);
                selected.Value = next;
            }, new("Bold"), new("Italic"), new("Underline", enabled: false));
        using var ui = UITest.Mount(() => Column(group).Padding(12), new Size(360, 100));

        ui.Click(group.Children[0]);
        ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.CheckBox, "Italic"), SemanticAction.Click);
        Assert.IsTrue(selected.Value.SetEquals([0, 1]));
        Assert.IsTrue(ui.FindAccessible(SemanticRole.CheckBox, "Bold").Toggled);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.CheckBox, "Italic").Toggled);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.CheckBox, "Underline").IsDisabled);
        Assert.IsFalse(ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.CheckBox, "Underline"), SemanticAction.Click));
        Assert.IsTrue(selected.Value.SetEquals([0, 1]));
    }

    [TestMethod]
    public void ConnectedSegmentsOverlapOutlinesAndUseOuterCornersInLtrAndRtl()
    {
        Node group = MaterialUI.SingleChoiceSegmentedButton(() => 0, _ => { }, new("One"), new("Two"), new("Three"));
        using (var ui = UITest.Mount(() => Column(group).Padding(12), new Size(360, 100)))
        {
            Node first = group.Children[0], middle = group.Children[1], last = group.Children[2];
            Assert.AreEqual(MaterialSegmentedButton.TouchTargetHeight, first.Bounds.Height, 0.01f);
            Assert.AreEqual(MaterialSegmentedButton.Height, first.Children[0].Bounds.Height, 0.01f);
            Assert.AreEqual(-MaterialSegmentedButton.BorderWidth, middle.Bounds.X - (first.Bounds.X + first.Bounds.Width), 0.01f);
            Assert.AreEqual(-MaterialSegmentedButton.BorderWidth, last.Bounds.X - (middle.Bounds.X + middle.Bounds.Width), 0.01f);
            AssertPaintedEdges(ui, leadingOnRight: false);
        }

        Node rtlGroup = MaterialUI.SingleChoiceSegmentedButton(() => 0, _ => { }, new("One"), new("Two"), new("Three"));
        using var rtl = UITest.Mount(() => Column(rtlGroup).Padding(12).Direction(LayoutDirection.RightToLeft), new Size(360, 100));
        Assert.IsGreaterThan(rtlGroup.Children[2].Bounds.X, rtlGroup.Children[0].Bounds.X,
            "In RTL, the first logical segment occupies the right outer edge and the last occupies the left edge.");
        AssertPaintedEdges(rtl, leadingOnRight: true);
    }

    [TestMethod]
    public void SelectedIconSubstitutesIntoTheLeadingSlotAndMirrorsWithRtl()
    {
        var selected = new Signal<int>(0);
        Node group = MaterialUI.SingleChoiceSegmentedButton(() => selected.Value, value => selected.Value = value,
            new("Find", icon: Glyphs.Search, selectedIcon: Glyphs.Checkmark), new("Other"));
        using (var ltr = UITest.Mount(() => Column(group).Padding(8), new Size(280, 100)))
        {
            Node target = group.Children[0];
            IconNode icon = Find<IconNode>(target, "");
            TextNode text = Find<TextNode>(target, "Find");
            Assert.AreSame(Glyphs.Checkmark, icon.IconPath, "The active glyph replaces the inactive icon at the leading edge.");
            Assert.IsLessThan(text.Bounds.X, icon.Bounds.X, "LTR places the selected icon before its label.");
            Assert.IsGreaterThanOrEqualTo(MaterialSegmentedButton.MinimumWidth, target.Bounds.Width);
            Assert.AreEqual(MaterialSegmentedButton.TouchTargetHeight, target.Bounds.Height, 0.01f);

            selected.Value = 1;
            ltr.AdvanceTime(TimeSpan.FromMilliseconds(500));
            IconNode inactive = ltr.FindByTestId<IconNode>("segmented-inactive-glyph");
            Assert.AreSame(Glyphs.Search, inactive.IconPath);
            Assert.AreEqual(1, inactive.GroupOpacity, 0.01f);
            Assert.AreEqual(0, icon.GroupOpacity, 0.01f);
        }
        Node rtlGroup = MaterialUI.SingleChoiceSegmentedButton(() => 0, _ => { },
            new MaterialSegmentedButtonItem("Find", icon: Glyphs.Search, selectedIcon: Glyphs.Checkmark),
            new MaterialSegmentedButtonItem("Disabled", enabled: false), new MaterialSegmentedButtonItem("Last"));
        using var rtl = UITest.Mount(() => Column(rtlGroup).Padding(8).Direction(LayoutDirection.RightToLeft), new Size(220, 100));
        Node rtlTarget = rtlGroup.Children[0];
        Assert.IsGreaterThan(Find<TextNode>(rtlTarget, "Find").Bounds.X, Find<IconNode>(rtlTarget, "").Bounds.X,
            "RTL mirrors the icon to the right of its label.");
        rtl.Tab();
        rtl.Press(Key.FromNamed(NamedKey.ArrowLeft));
        Assert.IsTrue(rtlGroup.Children[2].IsFocused, "RTL ArrowLeft advances to the next enabled segment, skipping the disabled item.");
    }

    [TestMethod]
    public void LabelOnlySegmentReservesLeadingSlotAndKeepsItsWidthWhenSelected()
    {
        var selected = new Signal<int>(-1);
        Node group = MaterialUI.SingleChoiceSegmentedButton(() => selected.Value, value => selected.Value = value,
            new MaterialSegmentedButtonItem("Sort"));
        using var ui = UITest.Mount(() => Column(group).Padding(8), new Size(180, 100));
        Node target = group.Children[0];
        float width = target.Bounds.Width;
        Rect visualBounds = UITest.BoundsOf(target.Children[0]);
        Rect labelBounds = UITest.BoundsOf(Find<TextNode>(target, "Sort"));
        Assert.AreEqual(visualBounds.X + (visualBounds.Width / 2), labelBounds.X + (labelBounds.Width / 2), 0.01f,
            "With no inactive icon, the label is centered while the leading icon slot remains reserved.");

        selected.Value = 0;
        ui.RunUntilIdle();
        Assert.AreEqual(width, target.Bounds.Width, 0.01f, "Selecting replaces the reserved slot with a checkmark without resizing the segment.");
    }

    [TestMethod]
    public void LabelOnlySelectionMovesLabelThroughAnAnimatedMiddleFrameWithoutResizing()
    {
        var selected = new Signal<int>(-1);
        Node group = MaterialUI.SingleChoiceSegmentedButton(() => selected.Value, value => selected.Value = value,
            new MaterialSegmentedButtonItem("Sort"));
        using var ui = UITest.Mount(() => Column(group).Padding(8), new Size(180, 100));
        Node target = group.Children[0];
        Node glyph = ui.FindByTestId("segmented-active-glyph");
        float width = target.Bounds.Width;
        float travel = (MaterialSegmentedButton.IconSize + MaterialSegmentedButton.IconGap) / 2;
        float start = UITest.BoundsOf(Find<TextNode>(target, "Sort")).X;
        Assert.AreEqual(0, glyph.GroupOpacity, 0.01f);
        selected.Value = 0;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(60));
        float middle = UITest.BoundsOf(Find<TextNode>(target, "Sort")).X;
        Assert.IsTrue(middle > start && middle < start + travel, $"label position during entry: {middle}");
        Assert.IsTrue(glyph.GroupOpacity > 0 && glyph.GroupOpacity < 1);
        Assert.AreEqual(width, target.Bounds.Width, 0.01f);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        float end = UITest.BoundsOf(Find<TextNode>(target, "Sort")).X;
        Assert.AreEqual(start + travel, end, 0.1f);
        Assert.AreEqual(1, glyph.GroupOpacity, 0.01f);
        Assert.AreEqual(width, target.Bounds.Width, 0.01f);
    }

    [TestMethod]
    public void CustomGlyphsCrossfadeInPlaceAndReverseFromTheirCurrentProgress()
    {
        var selected = new Signal<int>(-1);
        Node group = MaterialUI.SingleChoiceSegmentedButton(() => selected.Value, value => selected.Value = value,
            new MaterialSegmentedButtonItem("Find", icon: Glyphs.Search, selectedIcon: Glyphs.Checkmark));
        using var ui = UITest.Mount(() => Column(group).Padding(8), new Size(220, 100));
        Node active = ui.FindByTestId("segmented-active-glyph"), inactive = ui.FindByTestId("segmented-inactive-glyph");
        TextNode label = Find<TextNode>(group.Children[0], "Find");
        float startX = label.Bounds.X, width = group.Children[0].Bounds.Width;
        selected.Value = 0;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(60));
        Assert.IsTrue(active.GroupOpacity > 0 && active.GroupOpacity < 1);
        float beforeReverse = active.GroupOpacity;
        Assert.AreEqual(1 - active.GroupOpacity, inactive.GroupOpacity, 0.01f);
        Assert.AreEqual(UITest.BoundsOf(active), UITest.BoundsOf(inactive), "both glyphs occupy the same slot");
        Assert.AreEqual(startX, label.Bounds.X, 0.01f, "An inactive glyph keeps the label at the end of its leading slot.");
        Assert.AreEqual(width, group.Children[0].Bounds.Width, 0.01f);
        selected.Value = -1;
        ui.RunUntilIdle();
        Assert.AreEqual(beforeReverse, active.GroupOpacity, 0.01f, "reversal starts from the current visual progress");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(32));
        Assert.IsTrue(active.GroupOpacity > 0 && active.GroupOpacity < beforeReverse, "reversal has an intermediate frame");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        Assert.AreEqual(0, active.GroupOpacity, 0.01f);
        Assert.AreEqual(1, inactive.GroupOpacity, 0.01f);
        Assert.AreEqual(startX, label.Bounds.X, 0.01f);
        Assert.AreEqual(width, group.Children[0].Bounds.Width, 0.01f);
    }

    [TestMethod]
    public void RtlSelectionAndDeselectionMirrorLabelMotionAndReducedMotionSnaps()
    {
        var selected = new Signal<int>(1);
        Node group = MaterialUI.SingleChoiceSegmentedButton(() => selected.Value, value => selected.Value = value,
            new("Sort"), new("Other", icon: Glyphs.Search));
        using var ui = UITest.Mount(() => Column(group).Padding(8).Direction(LayoutDirection.RightToLeft), new Size(300, 100));
        ui.Host.Clock.ReducesMotion = false;
        Node target = group.Children[0], sibling = group.Children[1];
        TextNode label = Find<TextNode>(target, "Sort");
        float start = UITest.BoundsOf(label).X;
        Rect siblingBounds = UITest.BoundsOf(sibling);
        float end = start - (MaterialSegmentedButton.IconSize + MaterialSegmentedButton.IconGap) / 2;

        ui.Click(target);
        Assert.AreEqual(0, selected.Value);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(60));
        float middle = UITest.BoundsOf(label).X;
        Assert.IsTrue(middle < start && middle > end, $"RTL label moves left in the middle frame: {middle}");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        Assert.AreEqual(end, UITest.BoundsOf(label).X, 0.1f);

        ui.Click(sibling);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(60));
        middle = UITest.BoundsOf(label).X;
        Assert.IsTrue(middle > end && middle < start, $"deselection moves the RTL label back: {middle}");
        Assert.AreSame(label, Find<TextNode>(target, "Sort"));
        Assert.AreEqual(siblingBounds, UITest.BoundsOf(sibling), "the neighboring segment stays in place");

        ui.Host.Clock.ReducesMotion = true;
        ui.Click(target);
        Assert.AreEqual(end, UITest.BoundsOf(label).X, 0.1f, "reduced motion reaches the selected position without a time step");
        Node inactive = ui.FindByTestId("segmented-inactive-glyph");
        Assert.AreEqual(1, inactive.GroupOpacity, 0.01f, "the other segment also snaps its glyph to the deselected state");
    }

    [TestMethod]
    public void RippleShowsRenderedPressFeedbackAndDisabledColorsMatchOutlinedTokens()
    {
        AppTheme.ReducesMotion = true;
        var selected = new Signal<int>(0);
        Node group = MaterialUI.SingleChoiceSegmentedButton(() => selected.Value, value => selected.Value = value,
            new("Selected", enabled: false), new("Unselected", enabled: false));
        Node active = MaterialUI.MultiChoiceSegmentedButton(() => new HashSet<int>(), static (_, _) => { }, new MaterialSegmentedButtonItem("Press me"));
        using var ui = UITest.Mount(() => Column(group, active).Padding(8).Background(Color.White).Theme(MaterialTheme.Light), new Size(320, 140));

        Node selectedTarget = group.Children[0], unselectedTarget = group.Children[1];
        Node selectedSurface = selectedTarget.Children[0], unselectedSurface = unselectedTarget.Children[0];
        Assert.AreEqual(MaterialSegmentedButton.TouchTargetHeight, selectedTarget.Bounds.Height, 0.01f);
        Assert.AreEqual(MaterialSegmentedButton.Height, selectedSurface.Bounds.Height, 0.01f);
        Assert.IsTrue(HasQuad(ui, selectedSurface, MaterialTheme.Light.Get(MaterialColors.SecondaryContainer),
            MaterialTheme.Light.Get(MaterialColors.Outline).WithAlpha(0.12f)),
            "SegmentedButtonDefaults.colors fades OutlineColor, not the token file's DisabledOutlineColor.");
        Assert.IsTrue(HasQuad(ui, unselectedSurface, Color.Transparent,
            MaterialTheme.Light.Get(MaterialColors.Outline).WithAlpha(0.12f)));
        Assert.IsTrue(HasTextColor(ui, Find<TextNode>(selectedTarget, "Selected"),
            MaterialTheme.Light.Get(MaterialColors.OnSurface).WithAlpha(0.38f)));
        Assert.IsTrue(HasTextColor(ui, Find<TextNode>(unselectedTarget, "Unselected"),
            MaterialTheme.Light.Get(MaterialColors.OnSurface).WithAlpha(0.38f)));
        Assert.IsTrue(ui.FindAccessible(SemanticRole.RadioButton, "Selected").IsDisabled);

        // The test checks painted pixels while the pointer is held on an enabled sibling row.
        Node activeTarget = active.Children[0];
        Point press = UITest.CenterOf(activeTarget);
        Image atRest = ui.Capture();
        ui.Window.Move(press);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(20));
        Image hovered = ui.Capture();
        Assert.IsGreaterThan(0, DifferentPixels(atRest, hovered), "Hover paints the Material state layer.");
        ui.Window.Down(press);
        ui.RunUntilIdle();
        Assert.IsTrue(activeTarget.IsPressed, "The touch target keeps its pressed interaction while the pointer is down.");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(120));
        Image pressed = ui.Capture();
        ui.Window.Up(press);
        ui.RunUntilIdle();
        Assert.IsGreaterThan(0, DifferentPixels(hovered, pressed),
            "The held press paints additional pixels from the ripple and pressed state layer.");
    }

    [TestMethod]
    public void SegmentsShareTheRowEquallyAtTheWidthOfTheWidestOne()
    {
        Node group = MaterialUI.SingleChoiceSegmentedButton(() => 0, _ => { },
            new("Day"), new("Week"), new("Every other month"));
        using var ui = UITest.Mount(() => Row(group).Padding(8), new Size(700, 100));
        Node day = group.Children[0], week = group.Children[1], month = group.Children[2];
        TextNode label = Find<TextNode>(month, "Every other month");
        float expected = 2 * MaterialSegmentedButton.HorizontalInset + MaterialSegmentedButton.IconSize +
            MaterialSegmentedButton.IconGap + label.Bounds.Width;
        Assert.IsGreaterThan(MaterialSegmentedButton.MinimumWidth, expected);
        Assert.AreEqual(expected, month.Bounds.Width, 0.01f, "The widest segment is as wide as its content and insets.");
        Assert.AreEqual(expected, day.Bounds.Width, 0.01f, "Every segment takes the widest one's width.");
        Assert.AreEqual(expected, week.Bounds.Width, 0.01f);
        Assert.AreEqual(expected, day.Children[0].Bounds.Width, 0.01f, "The drawn surface fills its segment.");
        Assert.AreEqual(3 * expected - 2 * MaterialSegmentedButton.BorderWidth, group.Bounds.Width, 0.01f);
        Rect surface = UITest.BoundsOf(week.Children[0]), text = UITest.BoundsOf(Find<TextNode>(week, "Week"));
        Assert.AreEqual(surface.X + surface.Width / 2, text.X + text.Width / 2, 0.51f, "A short unselected label is centred in its wider segment.");
    }

    [TestMethod]
    public void EverySegmentTakesThePointerOverItsWholeArea()
    {
        var selected = new Signal<int>(1);
        Node group = MaterialUI.SingleChoiceSegmentedButton(() => selected.Value, value => selected.Value = value,
            new("Day"), new("Week"), new("Every other month"));
        using var ui = UITest.Mount(() => Row(group).Padding(8), new Size(700, 100));
        Rect first = UITest.BoundsOf(group.Children[0]);
        // The labels the row measures for width are placed at its start and must not be in the pointer's way.
        var corner = new Point(first.X + 6, first.Y + 6);
        ui.Window.Move(corner);
        ui.Window.Down(corner);
        ui.Window.Up(corner);
        ui.RunUntilIdle();
        Assert.AreEqual(0, selected.Value);
    }

    [TestMethod]
    public void ALongLabelFitsANarrowSegmentAndKeepsItsFullAccessibleName()
    {
        const string label = "Expressive loading indicator";
        foreach (LayoutDirection direction in new[] { LayoutDirection.LeftToRight, LayoutDirection.RightToLeft })
        {
            var selected = new Signal<int>(1);
            Node row = MaterialUI.SingleChoiceSegmentedButton(() => selected.Value, value => selected.Value = value,
                new("Classic"), new(label)).Width(196).Direction(direction);
            using var ui = UITest.Mount(() => Row(row), new Size(240, 80));
            Node item = row.Children[1];
            TextNode text = Find<TextNode>(item, label);
            Assert.IsTrue(text.IsTrimmed, "a long label must not paint through the neighbouring segment");
            Assert.AreEqual(label, ui.AccessibleElementOf(item)!.Name);
            Rect bounds = UITest.BoundsOf(item);
            Rect caption = UITest.BoundsOf(text);
            Assert.IsTrue(caption.X >= bounds.X && caption.Right <= bounds.Right);
            selected.Value = 0;
            ui.RunAnimations();
            Assert.IsTrue(text.IsTrimmed);
            Assert.AreEqual(label, ui.AccessibleElementOf(item)!.Name);
        }
    }

    [TestMethod]
    public void SegmentsShareAGivenWidthEqually()
    {
        Node group = MaterialUI.SingleChoiceSegmentedButton(() => 0, _ => { },
            new("Day"), new("Week"), new("Every other month")).Width(500);
        using var ui = UITest.Mount(() => Row(group).Padding(8), new Size(700, 100));
        // 502 px with the two overlaps: 167 each, and the remaining pixel to the first, as Compose's Row shares it.
        float[] expected = [168, 167, 167];
        for (int i = 0; i < 3; i++)
        {
            Assert.AreEqual(expected[i], group.Children[i].Bounds.Width, 0.01f);
            Assert.AreEqual(expected[i], group.Children[i].Children[0].Bounds.Width, 0.01f);
        }
        Assert.AreEqual(500, group.Bounds.Width, 0.01f);
        Assert.AreEqual(group.Bounds.Width, group.Children[2].Bounds.X + group.Children[2].Bounds.Width - group.Children[0].Bounds.X, 0.01f);
    }

    private static T Find<T>(Node root, string label) where T : Node
    {
        if (root is T match && (match is not TextNode text || text.Content == label))
            return match;
        foreach (Node child in root.Children)
            if (TryFind(child, label, out T? found))
                return found!;
        Assert.Fail($"Could not find {typeof(T).Name} '{label}'.");
        return null!;
    }

    private static bool TryFind<T>(Node node, string label, out T? found) where T : Node
    {
        if (node is T match && (match is not TextNode text || text.Content == label))
        {
            found = match;
            return true;
        }
        foreach (Node child in node.Children)
            if (TryFind(child, label, out found))
                return true;
        found = null;
        return false;
    }

    private static bool HasQuad(UITest ui, Node node, Color background, Color border)
    {
        Rect bounds = UITest.BoundsOf(node);
        foreach (Quad quad in ui.Scene.Quads)
            if (Near(quad.Bounds, bounds) && quad.Background == background && quad.BorderColor == border)
                return true;
        return false;
    }

    private static bool HasTextColor(UITest ui, TextNode node, Color color)
    {
        Rect bounds = UITest.BoundsOf(node);
        foreach (MonoSprite sprite in ui.Scene.MonoSprites)
            if (sprite.Color == color && sprite.Bounds.X < bounds.X + bounds.Width && sprite.Bounds.X + sprite.Bounds.Width > bounds.X &&
                sprite.Bounds.Y < bounds.Y + bounds.Height && sprite.Bounds.Y + sprite.Bounds.Height > bounds.Y)
                return true;
        return false;
    }

    private static int DifferentPixels(Image a, Image b)
    {
        int changed = 0;
        for (int y = 0; y < a.Height; y++)
            for (int x = 0; x < a.Width; x++)
                if (a[x, y] != b[x, y])
                    changed++;
        return changed;
    }

    private static bool Near(Rect a, Rect b) => MathF.Abs(a.X - b.X) < .01f && MathF.Abs(a.Y - b.Y) < .01f &&
        MathF.Abs(a.Width - b.Width) < .01f && MathF.Abs(a.Height - b.Height) < .01f;

    private static void AssertPaintedEdges(UITest ui, bool leadingOnRight)
    {
        bool leading = false, trailing = false, inner = false;
        foreach (Quad quad in ui.Scene.Quads)
        {
            CornerRadii c = quad.CornerRadii;
            leading |= leadingOnRight ? c.TopRight > 19 && c.BottomRight > 19 : c.TopLeft > 19 && c.BottomLeft > 19;
            trailing |= leadingOnRight ? c.TopLeft > 19 && c.BottomLeft > 19 : c.TopRight > 19 && c.BottomRight > 19;
            inner |= c.TopLeft == 0 && c.TopRight == 0 && c.BottomLeft == 0 && c.BottomRight == 0;
        }
        Assert.IsTrue(leading, "The leading outer edge has full corners.");
        Assert.IsTrue(trailing, "The trailing outer edge has full corners.");
        Assert.IsTrue(inner, "Interior edges are square for the shared outline.");
    }
}
