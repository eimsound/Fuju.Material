using Fuju.Graphics;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>Covers the label: where it is placed, what shows it and that it takes nothing from its anchor.</summary>
[TestClass]
public sealed class MaterialLabelTests
{
    [TestInitialize]
    public void Setup() => AppTheme.ReducesMotion = true;

    [TestCleanup]
    public void Cleanup() => AppTheme.ReducesMotion = null;

    private static Node Anchor(string id) => Stack().Width(60).Height(30).Background(MaterialColors.Primary).TestId(id);

    private static UITest Mount(params Node[] nodes) => UITest.Mount(
        () => Column(nodes).Gap(40).Padding(new Insets(120, 120, 120, 40)).AlignItems(Align.Start)
            .Background(MaterialColors.Surface).Theme(MaterialTheme.Light),
        new Size(400, 400));

    [TestMethod]
    public void AHoverShowsTheLabelCentredFourPixelsAboveItsAnchor()
    {
        // Source: Label.kt, Label and HandleInteractions; Tooltip.kt, abovePositioning and SpacingBetweenTooltipAndAnchor.
        Node anchor = MaterialUI.Label(Anchor("anchor"), () => "Forty-two");
        using UITest ui = Mount(anchor);
        ui.RunUntilIdle();
        Assert.AreEqual(0, ui.Window.Popups.Count, "no label at rest");

        ui.Hover(anchor);
        ui.RunUntilIdle();

        Assert.AreEqual(1, ui.Window.Popups.Count, "a hover shows the label");
        Rect popup = ui.Window.Popups[0].Placement.Bounds;
        Rect bounds = UITest.BoundsOf(anchor);
        Assert.AreEqual(bounds.Y - MaterialLabel.Gap, popup.Bottom, 0.5f, "four pixels above the anchor");
        Assert.AreEqual(bounds.X + (bounds.Width / 2), popup.X + (popup.Width / 2), 0.75f, "and centred on it");
        // Source: Tooltip.kt, PlainTooltip: sizeIn(minWidth = TooltipMinWidth, minHeight = TooltipMinHeight).
        Assert.IsTrue(popup.Width >= 40 && popup.Height >= 24, $"a plain tooltip's least size, got {popup.Size}");
        Image shot = ui.Window.Popups[0].TestRenderer.Capture();
        Pixel inverse = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.InverseSurface));
        Assert.IsTrue(Pixel.Distance(shot[shot.Width / 2, 2], inverse) < 6, "on a plain tooltip's inverse surface");

        ui.Unhover();
        ui.RunUntilIdle();
        Assert.AreEqual(0, ui.Window.Popups.Count, "and it goes when the hover ends");
    }

    [TestMethod]
    public void APressShowsTheLabel()
    {
        Node anchor = MaterialUI.Label(Anchor("anchor").Clickable(static () => { }), () => "Pressed");
        using UITest ui = Mount(anchor);
        ui.RunUntilIdle();
        Point centre = UITest.CenterOf(anchor);

        ui.Window.Down(centre);
        ui.RunUntilIdle();
        Assert.AreEqual(1, ui.Window.Popups.Count, "a press shows the label");

        ui.Window.Up(centre);
        ui.Unhover();
        ui.RunUntilIdle();
        Assert.AreEqual(0, ui.Window.Popups.Count, "and it goes once the press and the hover have ended");
    }

    [TestMethod]
    public void ALabelGivenADragsConditionStaysUntilTheDragEnds()
    {
        // Source: Label.kt, HandleInteractions: a hover that ends while a drag is in progress does not dismiss it.
        var dragging = new Signal<bool>(false);
        Node anchor = Anchor("anchor").Draggable(e => dragging.Value = e.Phase is DragPhase.Started or DragPhase.Moved);
        MaterialUI.Label(anchor, () => MaterialUI.LabelSurface(() => "Dragging"), () => dragging.Value);
        using UITest ui = Mount(anchor);
        ui.RunUntilIdle();
        Point centre = UITest.CenterOf(anchor);

        ui.Window.Down(centre);
        ui.Window.Move(new Point(centre.X + 200, centre.Y + 150));
        ui.RunUntilIdle();
        Assert.AreEqual(1, ui.Window.Popups.Count, "the label stays while the drag goes on outside the anchor");

        ui.Window.Up(new Point(centre.X + 200, centre.Y + 150));
        ui.RunUntilIdle();
        Assert.AreEqual(0, ui.Window.Popups.Count, "and goes with the release");
    }

    [TestMethod]
    public void APersistentLabelAlwaysShows()
    {
        // Source: Label.kt, LabelStateImpl: isVisible = true.
        Node anchor = MaterialUI.Label(Anchor("anchor"), () => "Always", isPersistent: true);
        using UITest ui = Mount(anchor);
        ui.RunUntilIdle();
        Assert.AreEqual(1, ui.Window.Popups.Count, "a persistent label shows without any interaction");

        ui.Hover(anchor);
        ui.Unhover();
        ui.RunUntilIdle();
        Assert.AreEqual(1, ui.Window.Popups.Count, "and an interaction ending does not dismiss it");
    }

    [TestMethod]
    public void TheLabelFollowsAnotherNodesInteractions()
    {
        Node source = Anchor("source");
        Node anchor = MaterialUI.Label(Anchor("anchor"), () => Text("Custom").Padding(6), interactionSource: source);
        using UITest ui = Mount(source, anchor);
        ui.RunUntilIdle();

        ui.Hover(anchor);
        ui.RunUntilIdle();
        Assert.AreEqual(0, ui.Window.Popups.Count, "the anchor's own hover does not show a label that follows another node");

        ui.Hover(source);
        ui.RunUntilIdle();
        Assert.AreEqual(1, ui.Window.Popups.Count, "the source's hover does");
        Rect popup = ui.Window.Popups[0].Placement.Bounds;
        Assert.AreEqual(UITest.BoundsOf(anchor).Y - MaterialLabel.Gap, popup.Bottom, 0.5f, "and the label is still at its anchor");
    }

    [TestMethod]
    public void TheLabelTakesNoRoomAndNoFocus()
    {
        Node plain = Anchor("plain");
        Node labelled = MaterialUI.Label(Anchor("labelled").Focusable(), () => "Label", isPersistent: true);
        using UITest ui = Mount(plain, labelled);
        ui.RunUntilIdle();

        Assert.AreEqual(UITest.BoundsOf(plain).Size, UITest.BoundsOf(labelled).Size, "the labelled node keeps its own size");
        Assert.IsTrue(ui.Focus(labelled));
        ui.RunUntilIdle();
        Assert.AreSame(labelled, ui.Host.FocusedNode, "the window keeps the keyboard focus while the label shows");
    }

    [TestMethod]
    public void ASlidersValueLabelStaysWhileItsDragLeavesTheSlider()
    {
        // Source: Label.kt, HandleInteractions: the label shows while a DragInteraction is active, wherever the pointer is.
        var value = new Signal<double>(0.4);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v, name: "Volume")
            .ValueLabel(() => "label");
        using UITest ui = UITest.Mount(
            () => Column(slider).Padding(60).Background(MaterialColors.Surface).Theme(MaterialTheme.Light), new Size(320, 300));
        ui.RunUntilIdle();
        Rect bounds = UITest.BoundsOf(slider);
        var press = new Point(bounds.X + 80, bounds.Y + (bounds.Height / 2));
        int resting = HandleWidth(ui, slider);

        ui.Window.Down(press);
        ui.Window.Move(new Point(press.X + 20, press.Y + 120));
        ui.RunAnimations();
        ui.RunUntilIdle();

        Assert.AreEqual(1, ui.Window.Popups.Count, "the label stays while the slider is dragged from outside its box");
        // Source: Slider.kt, SliderDefaults.Thumb: the handle is half as wide while an interaction is active.
        Assert.IsTrue(HandleWidth(ui, slider) < resting,
            $"and the handle stays narrow: {HandleWidth(ui, slider)} against {resting} at rest");
        ui.Window.Up(new Point(press.X + 20, press.Y + 120));
        ui.RunUntilIdle();
        Assert.AreEqual(0, ui.Window.Popups.Count, "and goes when the drag ends");
    }

    /// <summary>How many pixels of the handle's row are the handle's colour.</summary>
    private static int HandleWidth(UITest ui, MaterialSliderNode slider)
    {
        Image shot = ui.Capture();
        Rect thumb = UITest.BoundsOf(slider.Thumb);
        Pixel primary = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Primary));
        int y = (int)(thumb.Y + 3), count = 0;
        for (int x = (int)thumb.X - 4; x < (int)thumb.Right + 4; x++)
        {
            if (Pixel.Distance(shot[x, y], primary) < 40)
                count++;
        }

        return count;
    }
}
