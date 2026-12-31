using Fuju.Graphics;
using Fuju.Input;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>The core's data controls as <see cref="MaterialDesign"/> draws them.</summary>
[TestClass]
public sealed class MaterialDataViewTests
{
    private static readonly string[] s_items = ["one", "two", "three"];

    private static readonly string[] s_parent = ["all"];

    private readonly Design _design = AppTheme.Design;

    [TestCleanup]
    public void Cleanup()
    {
        AppTheme.ReducesMotion = null;
        AppTheme.Design = _design;
    }

    private static UITest Mount(Func<Node> content, Theme? theme = null)
    {
        MaterialDesign.Install();
        AppTheme.ReducesMotion = true;
        // The surface is the content's own: the window's is of the application's theme, not of the one set here.
        var ui = UITest.Mount(() => Column(content()).AlignItems(Align.Stretch).Grow().Background(MaterialColors.Surface).Theme(theme ?? MaterialTheme.Light), new Size(300, 300));
        ui.RunUntilIdle();
        return ui;
    }

    private static Point Center(Rect bounds) => new(bounds.Left + (bounds.Width / 2), bounds.Top + (bounds.Height / 2));

    private static bool Paints(UITest ui, Rect within, Color color)
    {
        foreach (Quad quad in ui.Scene.Quads)
        {
            if (quad.Background == color && within.Contains(Center(quad.Bounds)))
                return true;
        }

        return false;
    }

    [TestMethod]
    [DataRow("list")]
    [DataRow("tree")]
    [DataRow("table")]
    [DataRow("grid")]
    public void ASelectedItemHasTheSelectedContainerOfTheThemesOwnScheme(string kind)
    {
        // A scheme other than the baseline, whose colours nothing can hold as constants.
        Theme theme = MaterialTheme.Dynamic(Color.Hex(0x00695C), ThemeVariant.Light); // Ours: any seed that is not the baseline's.
        var selected = new HashSet<string> { "two" };
        Node[] rows = new Node[1];
        Node Content(string s)
        {
            Node text = Text(s);
            if (s == "two")
                rows[0] = text;
            return text;
        }

        using UITest ui = Mount(() => kind switch
        {
            "list" => ListView(() => s_items, s => s, Content).Selects(SelectionMode.Multiple, () => selected, _ => { }).Height(200),
            "tree" => TreeView(() => s_items, s => s, _ => null, Content).Selects(SelectionMode.Multiple, () => selected, _ => { }).Height(200),
            "table" => TableView(() => s_items, s => s, TableViewColumn("Name", (string s) => Content(s), Star))
                .Selects(SelectionMode.Multiple, () => selected, _ => { }).Height(200),
            _ => GridView(() => s_items, s => s, Content).Selects(SelectionMode.Multiple, () => selected, _ => { }).Height(280),
        }, theme);
        ui.RunAnimations();

        Rect text = UITest.BoundsOf(rows[0]);
        bool found = false;
        foreach (Quad quad in ui.Scene.Quads)
            found |= quad.Background == theme.Get(MaterialColors.SecondaryContainer) && quad.Bounds.Contains(Center(text));
        Assert.IsTrue(found, "the selected container is behind the selected item");
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void ARowHasMaterialsHoverLayerAndCheckBox(bool tree)
    {
        Node? first = null;
        Node Content(string s)
        {
            Node text = Text(s);
            if (s == "one")
                first = text;
            return text;
        }

        var boxes = new Signal<bool>(false);
        using UITest ui = Mount(() => tree
            ? TreeView(() => s_items, s => s, _ => null, Content).Selects(SelectionMode.Toggle).CheckBoxes(() => boxes.Value).Height(200)
            : ListView(() => s_items, s => s, Content).Selects(SelectionMode.Toggle).CheckBoxes(() => boxes.Value).Height(200));
        float start = UITest.BoundsOf(first!).Left;
        Point at = Center(UITest.BoundsOf(first!));
        Color content = MaterialTheme.Light.Get(MaterialColors.OnSurface);

        ui.Window.Move(at);
        ui.RunUntilIdle();
        ui.RunAnimations();
        Color surface = MaterialTheme.Light.Get(MaterialColors.Surface);
        const float Layer = MaterialStateLayer.Hover;
        var expected = Pixel.Of(new Color(surface.R + ((content.R - surface.R) * Layer), surface.G + ((content.G - surface.G) * Layer),
            surface.B + ((content.B - surface.B) * Layer), 1));
        Pixel shown = ui.Capture()[280, 16];
        Assert.IsTrue(Pixel.Distance(shown, expected) <= 3, $"the hover layer: {shown}, not {expected}");

        boxes.Value = true;
        ui.RunUntilIdle();
        ui.RunAnimations();
        Assert.IsTrue(UITest.BoundsOf(first!).Left >= start + MaterialCheckbox.BoxSize, $"the check box takes its place before the content: from {start} to {UITest.BoundsOf(first!).Left}");
        ui.Click(first!);
        ui.RunUntilIdle();
        ui.RunAnimations();
        Assert.IsTrue(Paints(ui, new Rect(0, 0, 60, 40), MaterialTheme.Light.Get(MaterialColors.Primary)), "the box of a selected row is checked");
    }

    // A parent of which only some children are checked has the indeterminate box: the container's fill under a line, which is
    // drawn across the box's middle where a check mark leaves the container showing at both sides.
    [TestMethod]
    public void AParentPartlySelectedHasMaterialsIndeterminateBox()
    {
        var selected = new Signal<HashSet<string>>(["one", "two"]);
        using UITest ui = Mount(() => TreeView(() => s_parent, s => s, s => s == "all" ? s_items : null, s => Text(s))
            .Expanded(static _ => true, static (_, _) => { }).Selects(SelectionMode.Toggle, () => selected.Value, keys => selected.Value = [.. keys])
            .CheckBoxes(static () => true).Height(200));
        ui.RunAnimations();
        Color container = MaterialTheme.Light.Get(MaterialColors.Primary), mark = MaterialTheme.Light.Get(MaterialColors.OnPrimary);
        Rect box = default;
        foreach (Quad quad in ui.Scene.Quads)
        {
            if (quad.Background == container && (box == default || quad.Bounds.Top < box.Top))
                box = quad.Bounds;
        }

        Assert.AreEqual(MaterialCheckbox.BoxSize, box.Width, 0.1f, "the parent's box is filled");
        AssertMark(line: true, "partly selected");

        ui.Click(ui.FindByText("three"));
        ui.RunUntilIdle();
        ui.RunAnimations();
        Assert.IsTrue(selected.Value.Contains("three"));
        AssertMark(line: false, "wholly selected");

        void AssertMark(bool line, string state)
        {
            Image image = ui.Capture();
            int y = (int)Center(box).Y, left = (int)box.Left + 6, right = (int)box.Right - 7;
            Assert.AreEqual(line, Pixel.Distance(image[left, y], Pixel.Of(mark)) < 40 && Pixel.Distance(image[right, y], Pixel.Of(mark)) < 40,
                $"{state}: {image[left, y]} and {image[right, y]} at the ends of the line");
        }
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void TheRowTheKeyboardIsOnHasMaterialsFocusLayer(bool tree)
    {
        using UITest ui = Mount(() => tree
            ? TreeView(() => s_items, s => s, _ => null, s => Text(s)).Selects(SelectionMode.None).Height(200)
            : ListView(() => s_items, s => s, s => Text(s)).Selects(SelectionMode.None).Height(200));
        int second = tree ? 48 : 60;
        Pixel rest = ui.Capture()[280, second];
        ui.Press(Key.Tab);
        ui.Press(Key.ArrowDown);
        ui.RunUntilIdle();
        ui.RunAnimations();
        Pixel focused = ui.Capture()[280, second];
        Assert.IsTrue(Pixel.Distance(rest, focused) > 2, "the focused row is marked");
        ui.Press(Key.ArrowUp);
        ui.RunUntilIdle();
        ui.RunAnimations();
        Assert.IsTrue(Pixel.Distance(rest, ui.Capture()[280, second]) <= 2, "and no longer when the keyboard leaves it");
    }

    [TestMethod]
    public void APressOnARowStartsARipple()
    {
        Node? first = null;
        using UITest ui = Mount(() => ListView(() => s_items, s => s, s =>
        {
            Node text = Text(s);
            first ??= text;
            return text;
        }).Selects(SelectionMode.Single).Height(200));
        AppTheme.ReducesMotion = false;
        Point at = Center(UITest.BoundsOf(first!));
        ui.Window.Move(at);
        ui.RunUntilIdle();
        ui.RunAnimations();
        Image hovered = ui.Capture();
        ui.Window.Down(at);
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(60)); // Ours: while the ripple grows.
        Image growing = ui.Capture();
        int near = (int)at.X;
        Assert.IsTrue(Pixel.Distance(hovered[near, 8], growing[near, 8]) > 0, "the ripple starts at the pointer");
        Assert.AreEqual(hovered[290, 20], growing[290, 20], "and has not reached the row's end");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(400)); // Ours: past the ripple's growth.
        Assert.IsTrue(Pixel.Distance(hovered[290, 20], ui.Capture()[290, 20]) > 2, "which it covers when grown");
        ui.Window.Up(at);
    }

    [TestMethod]
    public void ARowOfTheListsDefaultHeightKeepsItsContentWithinIt()
    {
        Node? first = null;
        using UITest ui = Mount(() => ListView(() => s_items, s => s, s =>
        {
            Node text = Text(s);
            first ??= text;
            return text;
        }).Height(200));
        Rect text = UITest.BoundsOf(first!);
        Assert.AreEqual(40f / 2, Center(text).Y, 1f);
        Assert.IsTrue(text.Top >= 0 && text.Height >= 20, $"the text is whole: {text}");
        Assert.AreEqual(MaterialListTokens.HorizontalPadding, text.Left, 0.5f);
    }

    [TestMethod]
    public void TheSelectionIndicatorIsATabRowsPrimaryIndicator()
    {
        using UITest ui = Mount(() => SelectionIndicator(
            Row(Stack().Width(100).Height(48).Selectable(() => true, () => { }), Stack().Width(100).Height(48)), Orientation.Horizontal));
        bool found = false;
        foreach (Quad quad in ui.Scene.Quads)
        {
            if (quad.Background == MaterialTheme.Light.Get(MaterialColors.Primary))
            {
                Assert.AreEqual(3, quad.Bounds.Height, 0.1f);
                Assert.AreEqual(24, quad.Bounds.Width, 0.1f);
                found = true;
            }
        }

        Assert.IsTrue(found, "the bar is primary");
    }
}
