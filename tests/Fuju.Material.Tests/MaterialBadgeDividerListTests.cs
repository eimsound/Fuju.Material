using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Theming;
using Fuju.Testing;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialBadgeDividerListTests
{
    [TestCleanup]
    public void Cleanup() => AppTheme.ReducesMotion = null;

    [TestMethod]
    public void BadgeColorsAreTheCallers()
    {
        Node badge = MaterialUI.ValueBadge("9", MaterialColors.Tertiary, MaterialColors.OnTertiary);
        using var ui = UITest.Mount(() => Column(badge), new Size(80, 60));
        ui.RunUntilIdle();
        Image image = ui.Capture();
        Rect bounds = UITest.BoundsOf(badge);
        Pixel expected = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Tertiary));
        bool painted = false;
        for (int y = (int)bounds.Top; y < (int)bounds.Bottom && !painted; y++)
            for (int x = (int)bounds.Left; x < (int)bounds.Right; x++)
                if (Pixel.Distance(image[x, y], expected) <= 2)
                {
                    painted = true;
                    break;
                }

        Assert.IsTrue(painted, "the custom container role paints");
        Assert.AreEqual("9", ui.FindAccessible(SemanticRole.Label, "9").Name);
    }

    [TestMethod]
    public void BadgeContentUpdatesAndAttachedPlacementMirrorsAtLogicalEnd()
    {
        var value = new Signal<string>("7");
        Node anchor = Stack().Width(48).Height(48).Background(MaterialColors.Primary);
        Node badge = MaterialUI.ValueBadge(() => value.Value);
        Node attached = MaterialUI.AttachBadge(anchor, badge);
        using (var ui = UITest.Mount(() => Column(attached), new Size(120, 80)))
        {
            Node badgeVisual = ((DynamicNode)badge).Content!;
            Assert.AreEqual(48, attached.Bounds.Width, 0.1f);
            Assert.IsTrue(badgeVisual.Bounds.Right > anchor.Bounds.Right - 14,
                $"badge x={badgeVisual.Bounds.X} width={badgeVisual.Bounds.Width} should overlap anchor x={anchor.Bounds.X} width={anchor.Bounds.Width}");
            Assert.IsTrue(badgeVisual.Bounds.Top < anchor.Bounds.Top, "content badge should overhang the anchor's top edge");
            value.Value = "99+";
            ui.RunUntilIdle();
            badgeVisual = ((DynamicNode)badge).Content!;
            Assert.IsTrue(badgeVisual.Bounds.Width > MaterialBadgeTokens.LargeSize);
            Assert.AreEqual("99+", ui.FindAccessible(SemanticRole.Label, "99+").Name);
        }

        Node rtlAnchor = Stack().Width(48).Height(48);
        Node rtlBadge = MaterialUI.DotBadge();
        Node rtl = MaterialUI.AttachBadge(rtlAnchor, rtlBadge).Direction(LayoutDirection.RightToLeft);
        using var rtlUi = UITest.Mount(() => Column(rtl), new Size(120, 80));
        Assert.IsTrue(rtlBadge.Bounds.Left < rtlAnchor.Bounds.Left + 10, "RTL badge should attach to logical start (physical left).");
    }

    [TestMethod]
    public void BadgeAndDividerTokensResolveInAllMaterialThemesAndDividerInsetsMeasureCorrectly()
    {
        foreach (Theme theme in new[] { MaterialTheme.Light, MaterialTheme.Dark, MaterialTheme.HighContrast })
        {
            _ = theme.Get(MaterialBadgeTokens.Container);
            _ = theme.Get(MaterialBadgeTokens.Content);
            _ = theme.Get(MaterialDividerTokens.Color);
            Node horizontal = MaterialUI.HorizontalDivider(startInset: 12, endInset: 20);
            using var ui = UITest.Mount(() => Column(horizontal).Width(200).Theme(theme), new Size(200, 40));
            Assert.AreEqual(200, horizontal.Bounds.Width, 0.1f);
            Assert.AreEqual(MaterialDividerTokens.Thickness, horizontal.Bounds.Height, 0.1f);
            Quad line = default;
            foreach (Quad quad in ui.Scene.Quads)
                if (quad.Background == theme.Get(MaterialDividerTokens.Color)) { line = quad; break; }
            Assert.AreEqual(horizontal.Bounds.Left + 12, line.Bounds.Left, 0.1f);
            Assert.AreEqual(horizontal.Bounds.Right - 20, line.Bounds.Right, 0.1f);
        }

        Node vertical = MaterialUI.VerticalDivider(topInset: 8, bottomInset: 12);
        using var verticalUi = UITest.Mount(() => Row(vertical).Height(100), new Size(40, 100));
        Assert.AreEqual(MaterialDividerTokens.Thickness, vertical.Bounds.Width, 0.1f);
        Assert.AreEqual(100, vertical.Bounds.Height, 0.1f);
        Quad verticalLine = default;
        foreach (Quad quad in verticalUi.Scene.Quads)
            if (quad.Background == MaterialTheme.Light.Get(MaterialDividerTokens.Color)) { verticalLine = quad; break; }
        Assert.AreEqual(vertical.Bounds.Top + 8, verticalLine.Bounds.Top, 0.1f);
        Assert.AreEqual(vertical.Bounds.Bottom - 12, verticalLine.Bounds.Bottom, 0.1f);
    }

    [TestMethod]
    public void ListItemsUseCommonHeightsSupportGroupingAndExposeReactiveSelectableState()
    {
        Node one = MaterialUI.ListItem(Text("One"));
        Node two = MaterialUI.ListItem(Text("Two"), supporting: Text("Supporting"));
        Node three = MaterialUI.ListItem(Text("Three"), overline: Text("Overline"), supporting: Text("More support"));
        Node twoWithOverline = MaterialUI.ListItem(Text("Overline only"), overline: Text("Overline"));
        var selected = new Signal<bool>(false);
        Node selectable = MaterialUI.SelectableListItem(Text("Selectable"), () => selected.Value, v => selected.Value = v,
            leading: Text("L"), trailing: Text("T"), accessibleName: "Selectable row");
        Node disabled = MaterialUI.SelectableListItem(Text("Disabled"), () => false, _ => Assert.Fail("Disabled item activated."), enabled: false);
        using (var ui = UITest.Mount(() => Column(MaterialUI.ListGroup(false, one, two, twoWithOverline, three, selectable, disabled)).Width(340).Theme(MaterialTheme.Light), new Size(360, 440)))
        {

        Assert.AreEqual(MaterialListTokens.OneLineHeight, one.Bounds.Height, 0.1f);
        Assert.AreEqual(MaterialListTokens.TwoLineHeight, two.Bounds.Height, 0.1f);
        Assert.AreEqual(MaterialListTokens.TwoLineHeight, twoWithOverline.Bounds.Height, 0.1f);
        Assert.AreEqual(MaterialListTokens.ThreeLineHeight, three.Bounds.Height, 0.1f);
        AccessibleElement item = ui.FindAccessible(SemanticRole.CheckBox, "Selectable row");
        Assert.IsFalse(item.Toggled);
        Assert.IsTrue(ui.PerformAccessibilityAction(item, SemanticAction.Click));
        Assert.IsTrue(selected.Value);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.CheckBox, "Selectable row").Toggled);
        ui.RunAnimations(); // the container's colour moves on the default effects spring
        bool selectedFill = false;
        foreach (Quad quad in ui.Scene.Quads)
            if (quad.Background == MaterialTheme.Light.Get(MaterialListTokens.SelectedContainer)) selectedFill = true;
        Assert.IsTrue(selectedFill, "checked state switches to the selected container token");
        ui.Tab();
        ui.Window.KeyDown(Key.Space);
        ui.Window.KeyUp(Key.Space);
        Assert.IsFalse(selected.Value);
        AccessibleElement disabledItem = ui.FindAccessible(SemanticRole.CheckBox, "Disabled");
        Assert.IsTrue(disabledItem.IsDisabled);
        Assert.IsFalse(ui.PerformAccessibilityAction(disabledItem, SemanticAction.Click));
        ui.Click(disabled);
        Assert.IsFalse(selected.Value);
        }

        Node segmentA = MaterialUI.ListItem(Text("Segment A"), segmented: true);
        Node segmentB = MaterialUI.ListItem(Text("Segment B"), segmented: true);
        Node segmented = MaterialUI.ListGroup(true, segmentA, segmentB);
        using var segmentedUi = UITest.Mount(() => Column(segmented).Width(300), new Size(320, 150));
        Assert.AreEqual(MaterialListTokens.SegmentedGap, segmented.Bounds.Height - segmentA.Bounds.Height - segmentB.Bounds.Height, 0.1f);
    }

    [TestMethod]
    public void ListItemWrapsAtNarrowWidthsAndShowsHoverAndBoundedPressFeedback()
    {
        Node support = Text("Supporting copy long enough to wrap across a very narrow list item");
        Node item = MaterialUI.SelectableListItem(Text("A long headline that also wraps"), () => false, _ => { }, supporting: support,
            accessibleName: "Wrapped item");
        using var ui = UITest.Mount(() => Column(item).Width(180).Theme(MaterialTheme.Light), new Size(200, 180));
        Assert.IsTrue(support.Bounds.Height > 20, "supporting text wraps into multiple lines at narrow widths");
        Assert.IsTrue(item.Bounds.Height > MaterialListTokens.TwoLineHeight, "wrapped content grows beyond the common two-line minimum");

        Point point = UITest.CenterOf(item);
        Pixel rest = ui.Capture()[(int)point.X, (int)point.Y];
        ui.Hover(item);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(30));
        Pixel hover = ui.Capture()[(int)point.X, (int)point.Y];
        Assert.AreNotEqual(rest, hover, "hover state feedback is visible");
        ui.Window.Down(point);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        Pixel press = ui.Capture()[(int)point.X, (int)point.Y];
        Assert.AreNotEqual(hover, press, "bounded press ripple is visible");
        ui.Window.Up(point);
        ui.RunUntilIdle();
    }

    [TestMethod]
    public void ListHoverStateSnapsToItsTargetWhenReducedMotionIsEnabled()
    {
        AppTheme.ReducesMotion = true;
        Node item = MaterialUI.SelectableListItem(Text("Reduced motion"), () => false, _ => { });
        using var ui = UITest.Mount(() => Column(item).Width(220).Theme(MaterialTheme.Light), new Size(240, 100));
        Point point = UITest.CenterOf(item);
        ui.Hover(item);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(1));
        Pixel first = ui.Capture()[(int)point.X, (int)point.Y];
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        Pixel settled = ui.Capture()[(int)point.X, (int)point.Y];
        Assert.AreEqual(first, settled, "the hover state layer snaps instead of transitioning over 15 ms");
    }

    [TestMethod]
    public void ASingleDigitIsCentredInItsBadge()
    {
        Node badge = MaterialUI.ValueBadge("1");
        using var ui = UITest.Mount(() => Column(badge).AlignItems(Align.Start), new Size(80, 60));
        Rect bounds = UITest.BoundsOf(badge);
        Rect digit = UITest.BoundsOf(ui.FindByText("1"));
        Assert.AreEqual(16f, bounds.Width, 0.01f, "BadgeTokens.LargeSize");
        Assert.AreEqual(16f, bounds.Height, 0.01f);
        Assert.IsLessThan(8f, digit.Width, "one digit is narrower than the room the padding leaves");
        Assert.AreEqual(bounds.X + 8, digit.X + digit.Width / 2, 0.5f, "Badge.kt: horizontalArrangement = Arrangement.Center");
        Assert.AreEqual(bounds.Y + 8, digit.Y + digit.Height / 2, 0.5f, "Badge.kt: verticalAlignment = CenterVertically");
    }

    [TestMethod]
    public void ABadgeShowsFourCharactersAtMost()
    {
        Node small = MaterialUI.ValueBadge("12");
        Node big = MaterialUI.CountBadge(1234);
        Node longText = MaterialUI.ValueBadge("Pending");
        using var ui = UITest.Mount(() => Column(small, big, longText), new Size(200, 120));
        ui.RunUntilIdle();

        Assert.AreEqual("12", ui.FindAllContainingText("12")[0].Content, "a short value is shown as it is");
        Assert.AreEqual("999+", ui.FindAllContainingText("999+")[0].Content,
            "a count past 999 shows three digits and a plus, as the spec's example does");
        Assert.AreEqual("Pen+", ui.FindAllContainingText("Pen+")[0].Content,
            "a longer text keeps three characters and a plus, so a badge never passes four characters");
    }

    [TestMethod]
    public void ASingleChoiceListAnnouncesRadioButtons()
    {
        Node radio = MaterialUI.RadioListItem(Text("Comfortable"), static () => true, static _ => { });
        Node check = MaterialUI.SelectableListItem(Text("Grid"), static () => true, static _ => { });
        using var ui = UITest.Mount(() => Column(radio, check), new Size(320, 200));
        ui.RunUntilIdle();

        Assert.IsNotNull(ui.FindAccessible(SemanticRole.RadioButton, "Comfortable").Node,
            "a single choice is announced as a radio button");
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.CheckBox, "Grid").Node,
            "and an independent option stays a check box");
    }
}
