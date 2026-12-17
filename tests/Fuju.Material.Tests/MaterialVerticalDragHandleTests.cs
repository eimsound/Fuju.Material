using Fuju.Graphics;
using Fuju.Platform;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>Covers the vertical drag handle: its three looks, its minimum box and the drag it reports.</summary>
[TestClass]
public sealed class MaterialVerticalDragHandleTests
{
    [TestInitialize]
    public void Setup() => AppTheme.ReducesMotion = true;

    [TestCleanup]
    public void Cleanup() => AppTheme.ReducesMotion = null;

    private static UITest Mount(MaterialVerticalDragHandleNode handle) => UITest.Mount(
        () => Column(handle).AlignItems(Align.Center).Padding(40)
            .Background(MaterialColors.Surface).Theme(MaterialTheme.Light),
        new Size(200, 200));

    // MaterialRippleSurface puts the bar between its fill and its feedback layer.
    private static Node Bar(MaterialVerticalDragHandleNode handle) => handle.Children[0].Children[1];

    [TestMethod]
    public void AtRestItIsAFourByFortyEightOutlineCapsuleInAFortyEightBox()
    {
        // Source: DragHandleTokens.kt, Width 4, Height 48, Color Outline, Shape CornerFull; DragHandle.kt,
        // minimumInteractiveComponentSize.
        MaterialVerticalDragHandleNode handle = MaterialUI.VerticalDragHandle();
        using UITest ui = Mount(handle);
        ui.RunUntilIdle();

        Assert.AreEqual(new Size(48, 48), handle.Bounds.Size, "the handle's box is the minimum interactive size");
        Assert.AreEqual(new Size(4, 48), handle.HandleSize);
        Rect bar = UITest.BoundsOf(Bar(handle));
        Rect box = UITest.BoundsOf(handle);
        Assert.AreEqual(new Size(4, 48), bar.Size, "the capsule is measured at exactly its size");
        Assert.AreEqual(box.X + 22, bar.X, 0.01f, "and is centred in its box");
        Assert.AreEqual(MaterialColors.Outline, handle.HandleColor);
        Assert.AreEqual(MaterialCorners.Full, handle.HandleShape);

        Image shot = ui.Capture();
        Pixel outline = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Outline));
        Pixel surface = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Surface));
        Assert.IsTrue(Pixel.Distance(shot[(int)bar.X + 2, (int)bar.Y + 24], outline) < 6, "the capsule is the outline role");
        Assert.IsTrue(Pixel.Distance(shot[(int)bar.X + 0, (int)bar.Y + 0], outline) > 20, "and its ends are round: the corner pixel is not filled");
        Assert.IsTrue(Pixel.Distance(shot[(int)box.X + 8, (int)box.Y + 24], surface) < 6, "the rest of the box is bare");
    }

    [TestMethod]
    public void APressGrowsItToTwelveByFiftyTwoInOnSurfaceAtOnce()
    {
        // Source: DragHandleTokens.kt, PressedWidth 12, PressedHeight 52, PressedColor OnSurface, PressedShape
        // CornerMedium; DragHandle.kt, pressable and the `when` over isDragged and isPressed.
        MaterialVerticalDragHandleNode handle = MaterialUI.VerticalDragHandle();
        using UITest ui = Mount(handle);
        ui.RunUntilIdle();
        Point centre = UITest.CenterOf(handle);

        // Twenty pixels beside the capsule, inside the 48 px box: the box is the press target.
        ui.Window.Down(new Point(centre.X + 20, centre.Y));
        ui.RunUntilIdle();

        Assert.IsTrue(handle.IsHandlePressed);
        Assert.IsFalse(handle.IsHandleDragged, "a press that has not moved is not a drag");
        Assert.AreEqual(new Size(12, 52), handle.HandleSize);
        Assert.AreEqual(new Size(48, 52), handle.Bounds.Size, "the box grows with the capsule past 48");
        Assert.AreEqual(new Size(12, 52), UITest.BoundsOf(Bar(handle)).Size);
        Assert.AreEqual(MaterialColors.OnSurface, handle.HandleColor);
        Assert.AreEqual(MaterialCorners.Medium, handle.HandleShape);

        ui.Window.Up(new Point(centre.X + 20, centre.Y));
        ui.RunUntilIdle();

        Assert.IsFalse(handle.IsHandlePressed);
        Assert.AreEqual(new Size(4, 48), handle.HandleSize, "and it goes back when the press ends");
        Assert.AreEqual(new Size(48, 48), handle.Bounds.Size);
    }

    [TestMethod]
    public void ItReportsADragOnceThePointerHasMovedAndShowsTheDraggedLook()
    {
        var phases = new List<DragPhase>();
        float total = 0;
        MaterialVerticalDragHandleNode handle = MaterialUI.VerticalDragHandle(e =>
        {
            phases.Add(e.Phase);
            total = e.Total.X;
        }, sizes: new MaterialDragHandleSizes(new Size(4, 48), new Size(12, 52), new Size(20, 60)));
        using UITest ui = Mount(handle);
        ui.RunUntilIdle();
        Point centre = UITest.CenterOf(handle);

        ui.Window.Down(centre);
        ui.Window.Move(new Point(centre.X + 2, centre.Y));
        ui.RunUntilIdle();
        Assert.AreEqual(0, phases.Count, "two pixels are within the slop");
        Assert.AreEqual(new Size(12, 52), handle.HandleSize, "so the handle is pressed, not dragged");

        ui.Window.Move(new Point(centre.X + 30, centre.Y));
        ui.RunUntilIdle();
        Assert.IsTrue(handle.IsHandleDragged);
        Assert.AreEqual(new Size(20, 60), handle.HandleSize, "the dragged size wins over the pressed one");
        Assert.AreEqual(DragPhase.Started, phases[0]);
        Assert.AreEqual(30f, total, 0.01f, "the drag is measured from the press");

        ui.Window.Up(new Point(centre.X + 30, centre.Y));
        ui.RunUntilIdle();
        Assert.AreEqual(DragPhase.Ended, phases[^1]);
        Assert.IsFalse(handle.IsHandleDragged);
        Assert.AreEqual(new Size(4, 48), handle.HandleSize);
    }

    [TestMethod]
    [DataRow(PointerType.Touch)]
    [DataRow(PointerType.Pen)]
    public void ADragHandleTakesHorizontalDragsAndLeavesVerticalPanningToThePage(PointerType pointer)
    {
        // Source: DragHandle.kt, VerticalDragHandle conveys horizontal movement for pane expansion.
        var phases = new List<DragPhase>();
        MaterialVerticalDragHandleNode handle = MaterialUI.VerticalDragHandle(e => phases.Add(e.Phase));
        var page = ScrollView(Column(Stack().Height(80), handle, Stack().Height(500)).AlignItems(Align.Center));
        using var ui = UITest.Mount(() => page, new Size(240, 240));
        Point at = UITest.CenterOf(handle);
        void Send(PointerEventKind kind, float dx, float dy) =>
            ui.Window.Pointer(new PointerEvent(kind, new Point(at.X + dx, at.Y + dy),
                kind == PointerEventKind.Move ? PointerButton.None : PointerButton.Primary)
                { PointerType = pointer, PointerId = 1 });

        Send(PointerEventKind.Down, 0, 0);
        Send(PointerEventKind.Move, 4, -60);
        Send(PointerEventKind.Up, 4, -60);
        ui.RunUntilIdle();
        Assert.AreEqual(60, page.ScrollOffset.Y, 1f);
        Assert.AreEqual(0, phases.Count);
        Assert.IsFalse(handle.IsHandlePressed || handle.IsHandleDragged);

        page.ScrollTo(0, 0);
        ui.RunUntilIdle();
        Send(PointerEventKind.Down, 0, 0);
        Send(PointerEventKind.Move, 6, 0);
        Assert.IsFalse(handle.IsHandleDragged, "the scroller and handle decide at the same touch threshold");
        Send(PointerEventKind.Move, 30, 2);
        Assert.IsTrue(handle.IsHandleDragged);
        Send(PointerEventKind.Move, 35, -50);
        Send(PointerEventKind.Cancel, 35, -50);
        ui.RunUntilIdle();
        Assert.AreEqual(0, page.ScrollOffset.Y);
        CollectionAssert.AreEqual(new[] { DragPhase.Started, DragPhase.Moved, DragPhase.Cancelled }, phases);
        Assert.IsFalse(handle.IsHandleDragged || handle.IsHandlePressed);
    }

    [TestMethod]
    public void AHandleThatOnlyReflectsAnExternalDragLeavesTheDragToItsParent()
    {
        var active = new Signal<bool>(false);
        var handle = MaterialUI.VerticalDragHandle(isDragged: () => active.Value);
        var group = Stack(handle).Draggable(e => active.Value = e.Phase is DragPhase.Started or DragPhase.Moved,
            threshold: 4, axis: Orientation.Horizontal);
        using var ui = UITest.Mount(() => group, new Size(160, 160));
        Point down = UITest.CenterOf(handle);
        Point moved = new(down.X + 40, down.Y);

        ui.Window.TouchDown(down);
        ui.Window.TouchMove(moved);
        ui.RunUntilIdle();
        Assert.IsTrue(active.Value, "the caller owns the gesture");
        Assert.IsTrue(handle.IsHandleDragged);
        ui.Window.TouchUp(moved);
        ui.RunUntilIdle();
        Assert.IsFalse(active.Value || handle.IsHandleDragged);
    }

    [TestMethod]
    public void TheCallersDragStateShowsTheDraggedLook()
    {
        var dragged = new Signal<bool>(false);
        MaterialVerticalDragHandleNode handle = MaterialUI.VerticalDragHandle(isDragged: () => dragged.Value,
            colors: new MaterialDragHandleColors(MaterialColors.Outline, MaterialColors.OnSurface, MaterialColors.Primary));
        using UITest ui = Mount(handle);
        ui.RunUntilIdle();
        Assert.AreEqual(new Size(4, 48), handle.HandleSize);

        dragged.Value = true;
        ui.RunUntilIdle();

        Assert.IsTrue(handle.IsHandleDragged);
        Assert.AreEqual(new Size(12, 52), handle.HandleSize);
        Assert.AreEqual(MaterialColors.Primary, handle.HandleColor);
        Rect bar = UITest.BoundsOf(Bar(handle));
        Image shot = ui.Capture();
        Pixel primary = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Primary));
        Assert.IsTrue(Pixel.Distance(shot[(int)bar.X + 6, (int)bar.Y + 26], primary) < 6, "the capsule is drawn in the dragged role");
        // Source: DragHandleTokens.kt, DraggedShape CornerMedium: 12 dp on a 12 px wide capsule is half its width.
        Pixel surface = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Surface));
        Assert.IsTrue(Pixel.Distance(shot[(int)bar.X, (int)bar.Y], surface) < 6, "with its corners still rounded");

        dragged.Value = false;
        ui.RunUntilIdle();
        Assert.AreEqual(new Size(4, 48), handle.HandleSize);
    }

    [TestMethod]
    public void ItHasNoRoleAndTakesNoFocus()
    {
        // Source: DragHandle.kt, VerticalDragHandle: hoverable, pressable and an indication; no semantics, no focusable.
        MaterialVerticalDragHandleNode handle = MaterialUI.VerticalDragHandle();
        using UITest ui = Mount(handle);
        ui.RunUntilIdle();
        Assert.IsFalse(handle.IsFocusable);
        Assert.IsFalse(ui.Focus(handle));
    }
}
