using Fuju.Styling;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>
/// The scaffold through a fake window: the rows its bars take, the space the content is given, and the placement of the
/// floating action button and the snackbar in each applicable configuration.
/// </summary>
[TestClass]
public sealed class MaterialScaffoldTests
{
    private const float Width = 400;
    private const float Height = 320;

    private static Node Bar(float height) => Stack().Height(height).Width(Width);

    private static Node Fab() => Stack().Width(56).Height(56);

    private static Node Snackbar() => Stack().Width(200).Height(48);

    private static UITest Show(MaterialScaffoldNode scaffold) =>
        UITest.Mount(() => scaffold, new Size((int)Width, (int)Height));

    [TestMethod]
    public void TheBarsTakeTheirRowsAndTheContentFillsBetweenThem()
    {
        Node content = Stack();
        MaterialScaffoldNode scaffold = MaterialUI.Scaffold(content)
            .WithTopBar(Bar(64))
            .WithBottomBar(Bar(80));
        using UITest ui = Show(scaffold);
        ui.RunUntilIdle();

        Rect top = UITest.BoundsOf(scaffold.TopBar!);
        Rect bottom = UITest.BoundsOf(scaffold.BottomBar!);
        Rect body = UITest.BoundsOf(content);

        Assert.AreEqual(new Rect(0, 0, Width, 64), top, "the top bar takes the window's first row");
        Assert.AreEqual(new Rect(0, Height - 80, Width, 80), bottom, "the bottom bar closes the window");
        Assert.AreEqual(new Rect(0, 64, Width, Height - 144), body, "the content fills what the bars leave");
        Assert.AreEqual(new Insets(0, 64, 0, 80), scaffold.BarsPadding, "and the bars' heights are reported");
    }

    [TestMethod]
    public void TheFabSitsAtTheLogicalEndAboveTheBottomBar()
    {
        MaterialScaffoldNode scaffold = MaterialUI.Scaffold(Stack()).WithBottomBar(Bar(80)).WithFab(Fab());
        using UITest ui = Show(scaffold);
        ui.RunUntilIdle();

        Rect fab = UITest.BoundsOf(scaffold.FloatingActionButton!);
        Assert.AreEqual(Width - MaterialScaffold.FabSpacing - 56, fab.X, 0.01f, "16 px from the end");
        Assert.AreEqual(Height - (80 + 56 + MaterialScaffold.FabSpacing), fab.Y, 0.01f,
            "and above the bottom bar by its own height and the spacing");
    }

    [TestMethod]
    public void EndOverlayPutsTheFabOverTheBottomBar()
    {
        MaterialScaffoldNode scaffold = MaterialUI.Scaffold(Stack()).WithBottomBar(Bar(80))
            .WithFab(Fab(), MaterialFabPosition.EndOverlay);
        using UITest ui = Show(scaffold);
        ui.RunUntilIdle();

        Rect fab = UITest.BoundsOf(scaffold.FloatingActionButton!);
        Assert.AreEqual(Height - (56 + MaterialScaffold.FabSpacing), fab.Y, 0.01f,
            "an overlay FAB ignores the bar and keeps its 16 px from the bottom");
    }

    [TestMethod]
    public void TheFabFollowsThePositionAndTheWindowDirection()
    {
        MaterialScaffoldNode start = MaterialUI.Scaffold(Stack()).WithFab(Fab(), MaterialFabPosition.Start);
        using (UITest ui = Show(start))
        {
            ui.RunUntilIdle();
            Assert.AreEqual(MaterialScaffold.FabSpacing, UITest.BoundsOf(start.FloatingActionButton!).X, 0.01f,
                "Start puts it 16 px from the logical start");
        }

        MaterialScaffoldNode centered = MaterialUI.Scaffold(Stack()).WithFab(Fab(), MaterialFabPosition.Center);
        using (UITest ui = Show(centered))
        {
            ui.RunUntilIdle();
            Assert.AreEqual((Width - 56) / 2, UITest.BoundsOf(centered.FloatingActionButton!).X, 0.01f,
                "Center centres it");
        }

        // Source: Scaffold.kt places the FAB with the layout direction: End is the left edge in right-to-left.
        MaterialScaffoldNode mirrored = MaterialUI.Scaffold(Stack()).WithFab(Fab());
        mirrored.Direction(LayoutDirection.RightToLeft);
        using (UITest ui = Show(mirrored))
        {
            ui.RunUntilIdle();
            Assert.AreEqual(MaterialScaffold.FabSpacing, UITest.BoundsOf(mirrored.FloatingActionButton!).X, 0.01f,
                "a right-to-left scaffold puts the end position 16 px from the left");
        }

        MaterialScaffoldNode mirroredStart = MaterialUI.Scaffold(Stack()).WithFab(Fab(), MaterialFabPosition.Start);
        mirroredStart.Direction(LayoutDirection.RightToLeft);
        using (UITest ui = Show(mirroredStart))
        {
            ui.RunUntilIdle();
            Assert.AreEqual(Width - MaterialScaffold.FabSpacing - 56,
                UITest.BoundsOf(mirroredStart.FloatingActionButton!).X, 0.01f,
                "and the start position 16 px from the right");
        }
    }

    [TestMethod]
    public void TheSnackbarIsCentredAboveTheFabOrTheBar()
    {
        MaterialScaffoldNode aboveFab = MaterialUI.Scaffold(Stack()).WithBottomBar(Bar(80)).WithFab(Fab())
            .WithSnackbar(() => Snackbar());
        using (UITest ui = Show(aboveFab))
        {
            ui.RunUntilIdle();
            Rect snackbar = UITest.BoundsOf(aboveFab.ShownSnackbar!);
            Assert.AreEqual((Width - 200) / 2, snackbar.X, 0.01f, "the snackbar is centred");
            Assert.AreEqual(Height - (MaterialScaffold.SnackbarInset + 48 + 56 + MaterialScaffold.FabSpacing + 80),
                snackbar.Y, 0.01f, "and sits its 12 dp inset above the FAB, which is above the bar");
        }

        MaterialScaffoldNode aboveBar = MaterialUI.Scaffold(Stack()).WithBottomBar(Bar(80))
            .WithSnackbar(() => Snackbar());
        using (UITest ui = Show(aboveBar))
        {
            ui.RunUntilIdle();
            Assert.AreEqual(Height - (MaterialScaffold.SnackbarInset + 48 + 80),
                UITest.BoundsOf(aboveBar.ShownSnackbar!).Y, 0.01f, "without a FAB it sits above the bottom bar");
        }
    }

    [TestMethod]
    public void TheSnackbarSlotFollowsItsTrackedRead()
    {
        var shown = new Signal<bool>(false);
        MaterialScaffoldNode scaffold = MaterialUI.Scaffold(Stack()).WithBottomBar(Bar(80))
            .WithSnackbar(() => shown.Value ? Snackbar() : null);
        using UITest ui = Show(scaffold);
        ui.RunUntilIdle();
        Assert.IsNull(scaffold.ShownSnackbar, "nothing is shown at first");

        shown.Value = true;
        ui.RunUntilIdle();
        Rect snackbar = UITest.BoundsOf(scaffold.ShownSnackbar!);
        Assert.AreEqual(Height - (MaterialScaffold.SnackbarInset + 48 + 80), snackbar.Y, 0.01f,
            "showing it lays the scaffold out again");

        shown.Value = false;
        ui.RunUntilIdle();
        Assert.IsNull(scaffold.ShownSnackbar, "and hiding it takes it away");
    }

    [TestMethod]
    public void TheSlotsKeepOneOrderWhateverOrderTheyAreGivenIn()
    {
        var shown = new Signal<bool>(false);
        Node content = MaterialUI.TextButton("Content", () => { });
        Node top = MaterialUI.TextButton("Top", () => { });
        Node bottom = MaterialUI.TextButton("Bottom", () => { });
        Node fab = MaterialUI.Fab("Add", Glyphs.More, () => { });
        Node? snackbar = null;
        MaterialScaffoldNode scaffold = MaterialUI.Scaffold(content)
            .WithFab(fab)
            .WithSnackbar(() => shown.Value ? snackbar ??= Snackbar() : null)
            .WithBottomBar(bottom)
            .WithTopBar(top);
        using UITest ui = UITest.Mount(() => scaffold.Theme(MaterialTheme.Light), new Size((int)Width, (int)Height));
        shown.Value = true;
        ui.RunUntilIdle();

        // Scaffold.kt paints content, top bar, snackbar, bottom bar, button and tabs top bar, content, snackbar, button,
        // bottom bar; one child order serves both except for the button, which must be painted over the bottom bar.
        CollectionAssert.AreEqual(new[] { top, content, snackbar!, bottom, fab }, scaffold.Children.ToArray());

        ui.Tab();
        Assert.IsTrue(top.IsFocused, "the top bar is reached before the content");
        ui.Tab();
        Assert.IsTrue(content.IsFocused);

        Pixel background = ui.Capture()[8, (int)Height / 2];
        Assert.AreEqual(new Pixel(0xFE, 0xF7, 0xFF, 0xFF), background, "the scaffold is a Background surface");
    }
    [TestMethod]
    public void AnEdgeToEdgeScaffoldKeepsItsPartsClearOfTheSafeAreaAndItsBarsReachUnderIt()
    {
        // The audit's window: 390 by 760, a bottom safe area of 40 and a status bar of 24.
        Node content = Stack();
        Node title = Text("Inbox");
        Node top = MaterialUI.SmallAppBar(title);
        Node bottom = MaterialUI.NavigationBar(() => 0, _ => { },
            [MaterialNavigationEntry.Destination("Mail"), MaterialNavigationEntry.Destination("Chat")]).Padding(start: 4);
        MaterialScaffoldNode scaffold = MaterialUI.Scaffold(content).WithTopBar(top).WithBottomBar(bottom)
            .WithFab(Fab()).WithWindowInsets();
        using UITest ui = UITest.Mount(new Window("Test", new Size(390, 760), () => scaffold) { EdgeToEdge = true });
        ui.Window.SetSafeAreaInsets(new Edges(8, 24, 12, 40));
        ui.RunUntilIdle();

        Rect bar = UITest.BoundsOf(top);
        Assert.AreEqual(0, bar.Y, .01f, "the top bar reaches under the status bar");
        Assert.AreEqual(64 + 24, bar.Height, .01f, "and grows by it");
        Assert.IsTrue(UITest.BoundsOf(title).Y >= 24, "its content is clear of the status bar");
        Rect lower = UITest.BoundsOf(bottom);
        Assert.AreEqual(760, lower.Bottom, .01f, "the bottom bar reaches the window's bottom");
        Assert.AreEqual(80 + 40, lower.Height, .01f, "and grows by the safe area");
        Rect item = UITest.BoundsOf(ui.FindByTestId("navigation-item-0"));
        Assert.IsTrue(item.Bottom <= 720 + .01f, $"its content is above the safe area, at {item.Bottom}");
        Assert.AreEqual(8 + 4, item.X, .01f, "and keeps its own padding inside the side's inset");

        Rect fab = UITest.BoundsOf(scaffold.FloatingActionButton!);
        Assert.AreEqual(760 - 120 - MaterialScaffold.FabSpacing, fab.Bottom, .01f, "the button is above the bar");
        Assert.AreEqual(390 - 12 - MaterialScaffold.FabSpacing, fab.Right, .01f, "and clear of the end's inset");
        Rect body = UITest.BoundsOf(content);
        Assert.AreEqual(new Rect(8, 88, 390 - 20, 760 - 88 - 120), body);
        Assert.AreEqual(new Insets(8, 88, 12, 120), scaffold.BarsPadding);

        scaffold.WithBottomBar(null);
        ui.RunUntilIdle();
        Assert.AreEqual(new Insets(4, 0, 0, 0), bottom.ContentPadding, "a bar given back has its own padding again");
        fab = UITest.BoundsOf(scaffold.FloatingActionButton!);
        Assert.AreEqual(720 - MaterialScaffold.FabSpacing, fab.Bottom, .01f, "without a bar the button keeps clear of the safe area");
        Assert.AreEqual(720, UITest.BoundsOf(content).Bottom, .01f, "and so does the content");

        scaffold.WithWindowInsets(false);
        ui.RunUntilIdle();
        Assert.AreEqual(64, UITest.BoundsOf(top).Height, .01f, "left off, the bars are as they were");
        Assert.AreEqual(760 - MaterialScaffold.FabSpacing, UITest.BoundsOf(scaffold.FloatingActionButton!).Bottom, .01f);
    }

    [TestMethod]
    public void AnEdgeToEdgeScaffoldsBarsFollowAChangeOfDirection()
    {
        Node top = MaterialUI.SmallAppBar(Text("Inbox"));
        var direction = new Signal<LayoutDirection>(LayoutDirection.LeftToRight);
        MaterialScaffoldNode scaffold = MaterialUI.Scaffold(Stack()).WithTopBar(top).WithWindowInsets();
        using UITest ui = UITest.Mount(new Window("Test", new Size(390, 760),
            () => Stack(scaffold).Direction(() => direction.Value)) { EdgeToEdge = true });
        ui.Window.SetSafeAreaInsets(new Edges(8, 24, 12, 40));
        ui.RunUntilIdle();
        Assert.AreEqual((8f, 12f), (top.ContentPadding.Start, top.ContentPadding.End));
        direction.Value = LayoutDirection.RightToLeft;
        ui.RunUntilIdle();
        Assert.AreEqual((12f, 8f), (top.ContentPadding.Start, top.ContentPadding.End),
            "in right-to-left the right inset is the bar's start");
    }

    [TestMethod]
    public void AScaffoldInAnOrdinaryWindowIsLaidOutInsideTheSafeAreaOnce()
    {
        MaterialScaffoldNode scaffold = MaterialUI.Scaffold(Stack()).WithFab(Fab());
        using UITest ui = UITest.Mount(() => scaffold, new Size(390, 760));
        ui.Window.SetSafeAreaInsets(new Edges(0, 24, 0, 40));
        ui.RunUntilIdle();
        Assert.AreEqual(720 - MaterialScaffold.FabSpacing, UITest.BoundsOf(scaffold.FloatingActionButton!).Bottom, .01f,
            "the window keeps the page clear of the safe area; the scaffold adds nothing");
    }
}
