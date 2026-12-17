using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>List items against ListItem.kt's InteractiveListItem and ListItemDefaults.</summary>
[TestClass]
public sealed class MaterialListItemTests
{
    private static readonly ColorToken Backdrop = MaterialColors.SurfaceContainerHighest;

    private static UITest Mount(Node content, float width = 320, float height = 400) =>
        UITest.Mount(() => Column(content).Width(width).AlignItems(Align.Stretch).Padding(20).Background(Backdrop)
            .Theme(MaterialTheme.Light), new Size(width + 40, height));

    private static Pixel Light(ColorToken token) => Pixel.Of(MaterialTheme.Light.Get(token));

    /// <summary>Whether the pixel <paramref name="dx"/>, <paramref name="dy"/> in from a corner of the item is the backdrop's.</summary>
    private static bool Outside(Image shot, Node item, int dx, int dy, bool bottom = false)
    {
        Rect bounds = UITest.BoundsOf(item);
        int x = (int)bounds.Left + dx;
        int y = bottom ? (int)bounds.Bottom - 1 - dy : (int)bounds.Top + dy;
        return shot[x, y] == Light(Backdrop);
    }

    /// <summary>The corner radius a corner of the item is drawn with: 4, 12 or 16.</summary>
    private static int Corner(Image shot, Node item, bool bottom = false)
    {
        // The pixel (2,2) is inside a corner of 4 only; (4,3) is inside one of 12 and outside one of 16.
        if (!Outside(shot, item, 2, 2, bottom))
            return 4;
        return Outside(shot, item, 4, 3, bottom) ? 16 : 12;
    }

    private static bool Has(Image shot, Node node, Pixel colour, int tolerance = 0)
    {
        Rect bounds = UITest.BoundsOf(node);
        for (int y = (int)bounds.Top; y < (int)bounds.Bottom; y++)
        {
            for (int x = (int)bounds.Left; x < (int)bounds.Right; x++)
            {
                if (Pixel.Distance(shot[x, y], colour) <= tolerance)
                    return true;
            }
        }

        return false;
    }

    private static byte Mix(byte under, byte over) => (byte)MathF.Round(under + ((over - under) * 0.38f));

    [TestMethod]
    public void AnItemPadsItsContentAsListItemDefaultsDoes()
    {
        // Source: ListItemDefaults.ContentPadding (16 at the sides, 10 above and below) and ListItem.kt
        // InteractiveListInternalSpacing (12 between the leading or trailing content and the text).
        Node leading = Stack().Width(24).Height(24);
        Node trailing = Stack().Width(24).Height(24);
        Node headline = Text("Headline");
        Node item = MaterialUI.ListItem(headline, leading: leading, trailing: trailing);
        using var ui = Mount(item);
        Rect bounds = UITest.BoundsOf(item);
        Assert.AreEqual(MaterialListTokens.OneLineHeight, bounds.Height, 0.1f);
        Assert.AreEqual(bounds.Left + 16, UITest.BoundsOf(leading).Left, 0.1f, "the leading content is 16 in");
        Assert.AreEqual(bounds.Left + 16 + 24 + 12, UITest.BoundsOf(headline).Left, 0.1f, "the text is 12 past the leading content");
        Assert.AreEqual(bounds.Right - 16, UITest.BoundsOf(trailing).Right, 0.1f, "the trailing content ends 16 in");
        Assert.AreEqual(bounds.Top + 16, UITest.BoundsOf(leading).Top, 0.1f, "a one-line item centres its parts");
    }

    [TestMethod]
    public void SupportingTextOfSeveralLinesMakesAThreeLineItemAlignedAtItsTop()
    {
        // Source: ListItemType.invoke (isSupportingMultiline), InteractiveListItemMeasurePolicy.calculateHeight and
        // ListItemDefaults.verticalAlignment(): top from an inner height of 60.
        Node leading = Stack().Width(24).Height(24);
        Node trailing = Stack().Width(24).Height(24);
        var supporting = Text("Supporting text that is long enough to take two lines here");
        Node item = MaterialUI.ListItem(Text("Headline"), leading: leading, supporting: supporting, trailing: trailing);
        Node shortLeading = Stack().Width(24).Height(24);
        Node two = MaterialUI.ListItem(Text("Headline"), leading: shortLeading, supporting: Text("One line"));
        using var ui = Mount(Column(item, two).AlignItems(Align.Stretch));
        Assert.AreEqual(2, supporting.LineCount, "the supporting text takes two lines");
        Rect bounds = UITest.BoundsOf(item);
        Assert.AreEqual(MaterialListTokens.ThreeLineHeight, bounds.Height, 0.1f, "which makes the item a three-line one");
        Assert.AreEqual(bounds.Top + 10, UITest.BoundsOf(leading).Top, 0.1f, "whose leading content is at the top");
        Assert.AreEqual(bounds.Top + 10, UITest.BoundsOf(trailing).Top, 0.1f, "as its trailing content is");

        Rect twoBounds = UITest.BoundsOf(two);
        Assert.AreEqual(MaterialListTokens.TwoLineHeight, twoBounds.Height, 0.1f);
        Assert.AreEqual(twoBounds.Top + 24, UITest.BoundsOf(shortLeading).Top, 0.1f, "a two-line item centres its parts");
    }

    [TestMethod]
    public void AnItemGrowsToThreeLinesInTheFrameItsSupportingTextWraps()
    {
        var width = new Signal<float>(600);
        var supporting = Text("Supporting text that is long enough to take two lines here");
        Node item = MaterialUI.ListItem(Text("Headline"), supporting: supporting);
        using var ui = UITest.Mount(() => Column(Column(item).Width(() => width.Value).AlignItems(Align.Stretch))
            .AlignItems(Align.Start).Theme(MaterialTheme.Light), new Size(700, 200));
        Assert.AreEqual(1, supporting.LineCount);
        Assert.AreEqual(MaterialListTokens.TwoLineHeight, UITest.BoundsOf(item).Height, 0.1f);

        width.Value = 288;
        ui.RunUntilIdle();
        Assert.AreEqual(288, UITest.BoundsOf(item).Width, 0.1f);
        Assert.AreEqual(2, supporting.LineCount);
        Assert.AreEqual(MaterialListTokens.ThreeLineHeight, UITest.BoundsOf(item).Height, 0.1f,
            "the line count read is the one of the layout that is running");

        // BodyMedium tracking takes the last word onto a third supporting line here.
        width.Value = 240;
        ui.RunUntilIdle();
        Assert.AreEqual(3, supporting.LineCount);
        Assert.IsTrue(UITest.BoundsOf(item).Height > MaterialListTokens.ThreeLineHeight);
        Assert.IsTrue(UITest.BoundsOf(supporting).Bottom <= UITest.BoundsOf(item).Bottom);

        width.Value = 600;
        ui.RunUntilIdle();
        Assert.AreEqual(1, supporting.LineCount);
        Assert.AreEqual(MaterialListTokens.TwoLineHeight, UITest.BoundsOf(item).Height, 0.1f);
    }

    [TestMethod]
    public void TheSlotsTakeListItemDefaultsColours()
    {
        // Source: ListItemDefaults.colors: the content on-surface, the other parts on-surface-variant; every part
        // on-secondary-container in a selected item; every part on-surface at 0.38 in a disabled one.
        var selected = new Signal<bool>(false);
        Node trailing = Text("III");
        Node headline = Text("III");
        Node item = MaterialUI.SelectableListItem(headline, () => selected.Value, v => selected.Value = v, trailing: trailing);
        Node offTrailing = Text("III");
        Node offSupporting = Text("III");
        Node off = MaterialUI.ListItem(Text("Off"), supporting: offSupporting, trailing: offTrailing, enabled: false);
        using var ui = Mount(Column(item, off).AlignItems(Align.Stretch));
        Image shot = ui.Capture();
        Assert.IsTrue(Has(shot, headline, Light(MaterialColors.OnSurface)), "the content is on-surface");
        Assert.IsTrue(Has(shot, trailing, Light(MaterialColors.OnSurfaceVariant)), "the trailing content is on-surface-variant");
        Assert.IsFalse(Has(shot, trailing, Light(MaterialColors.OnSurface)));

        Pixel surface = Light(MaterialColors.Surface), on = Light(MaterialColors.OnSurface);
        var disabled = new Pixel(Mix(surface.R, on.R), Mix(surface.G, on.G), Mix(surface.B, on.B), 255);
        Assert.IsTrue(Has(shot, offTrailing, disabled, 2), "a disabled item's trailing content is on-surface at 0.38");
        Assert.IsTrue(Has(shot, offSupporting, disabled, 2), "as its supporting content is");

        selected.Value = true;
        ui.RunAnimations();
        shot = ui.Capture();
        Assert.IsTrue(Has(shot, item, Light(MaterialColors.SecondaryContainer)), "a selected item's container is the secondary container");
        Assert.IsTrue(Has(shot, headline, Light(MaterialColors.OnSecondaryContainer)), "and its content on-secondary-container");
        Assert.IsTrue(Has(shot, trailing, Light(MaterialColors.OnSecondaryContainer)), "as its trailing content is");
    }

    [TestMethod]
    public void AnItemsShapeFollowsItsSelectionAndThePointer()
    {
        // Source: ListItemDefaults.shapes() and ListItemShapes.shapeForInteraction: extra small at rest, medium under the
        // pointer, large while selected or pressed.
        var selected = new Signal<bool>(false);
        Node plain = MaterialUI.ListItem(Text("Plain"));
        Node item = MaterialUI.SelectableListItem(Text("Item"), () => selected.Value, v => selected.Value = v);
        int clicks = 0;
        Node clicked = MaterialUI.ListItem(Text("Clicked"), onClick: () => clicks++);
        using var ui = Mount(Column(plain, item, clicked).Gap(8).AlignItems(Align.Stretch));
        Image shot = ui.Capture();
        Assert.AreEqual(4, Corner(shot, plain), "an item's corners are extra small");
        Assert.AreEqual(4, Corner(shot, item));

        ui.Hover(item);
        ui.RunAnimations();
        Assert.AreEqual(12, Corner(ui.Capture(), item), "medium under the pointer");

        ui.Window.Down(UITest.CenterOf(item));
        ui.RunAnimations();
        Assert.AreEqual(16, Corner(ui.Capture(), item), "large while pressed");
        ui.Window.Up(UITest.CenterOf(item));
        Assert.IsTrue(selected.Value);
        ui.Hover(plain);
        ui.RunAnimations();
        shot = ui.Capture();
        Assert.AreEqual(16, Corner(shot, item), "and large while selected");
        Assert.AreEqual(4, Corner(shot, plain), "an item that takes no interaction keeps its shape under the pointer");

        ui.Click(clicked);
        Assert.AreEqual(1, clicks, "an item given a click runs it");
        ui.RunAnimations();
        Assert.AreEqual(12, Corner(ui.Capture(), clicked), "and takes the hovered shape as a selectable one does");
    }

    [TestMethod]
    public void ASegmentedListRoundsItsFirstItemsTopAndItsLastItemsBottom()
    {
        // Source: ListItemDefaults.segmentedShapes(index, count) and ListItemDefaults.SegmentedGap.
        Node first = MaterialUI.ListItem(Text("First"), segmented: true);
        Node middle = MaterialUI.ListItem(Text("Middle"), segmented: true);
        Node last = MaterialUI.ListItem(Text("Last"), segmented: true);
        Node only = MaterialUI.ListItem(Text("Only"), segmented: true);
        using var ui = Mount(Column(MaterialUI.ListGroup(true, first, middle, last), MaterialUI.ListGroup(true, only))
            .Gap(16).AlignItems(Align.Stretch));
        Image shot = ui.Capture();
        Assert.AreEqual(16, Corner(shot, first), "the first item's top is the list's");
        Assert.AreEqual(4, Corner(shot, first, bottom: true));
        Assert.AreEqual(4, Corner(shot, middle));
        Assert.AreEqual(4, Corner(shot, middle, bottom: true));
        Assert.AreEqual(4, Corner(shot, last));
        Assert.AreEqual(16, Corner(shot, last, bottom: true), "the last item's bottom is the list's");
        Assert.AreEqual(16, Corner(shot, only), "an only item has all of them");
        Assert.AreEqual(16, Corner(shot, only, bottom: true));
        Assert.AreEqual(2, UITest.BoundsOf(middle).Top - UITest.BoundsOf(first).Bottom, 0.1f);
    }
}
