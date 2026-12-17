using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialExposedDropdownMenuTests
{
    private static readonly string[] Options = ["Daily", "Weekly", "Monthly"];

    private const string Id = "repeat";

    [TestInitialize]
    public void Setup() => AppTheme.ReducesMotion = false;

    [TestCleanup]
    public void Cleanup() => AppTheme.ReducesMotion = null;

    private static Node Field(Func<int>? selected = null, Action<int>? onSelected = null, string? label = "Repeat")
    {
        Func<int> index = selected ?? (static () => 0);
        Action<int> set = onSelected ?? (static _ => { });
        return MaterialUI.OutlinedExposedDropdownMenu(index, set, Options, label, testId: Id);
    }

    [TestMethod]
    public void TheFieldShowsTheSelectedOptionAndOpensTheOthers()
    {
        int index = 1;
        Node field = Field(() => index, v => index = v);
        using UITest ui = UITest.Mount(() => Column(field).Padding(20).Theme(MaterialTheme.Light), new Size(360, 320));
        ui.RunUntilIdle();

        AccessibleElement combo = ui.FindAccessible(SemanticRole.ComboBox, "Repeat");
        Assert.AreEqual("Weekly", combo.Value, "the field shows the selected option as its value");
        Assert.IsFalse(combo.DescendantsAndSelf().Any(e => e.Role == SemanticRole.TextInput),
            "the selected value is not a second text input");

        ui.Click(field);
        ui.RunUntilIdle();
        Assert.AreEqual(1, ui.Window.Popups.Count, "the menu opens under the field");
        foreach (string option in Options)
            Assert.IsNotNull(ui.FindByText(option), $"{option} is offered in the menu");
    }

    [TestMethod]
    public void ChoosingAnOptionWritesItOnceClosesAndReturnsFocus()
    {
        int index = 0;
        int writes = 0;
        Node field = Field(() => index, v => { index = v; writes++; });
        using UITest ui = UITest.Mount(() => Column(field).Padding(20).Theme(MaterialTheme.Light), new Size(360, 320));
        ui.RunUntilIdle();

        ui.Click(field);
        ui.RunUntilIdle();
        ui.Click(ui.FindByText("Monthly"));
        ui.RunUntilIdle();

        Assert.AreEqual(2, index, "the chosen option becomes the value");
        Assert.AreEqual(1, writes, "the value is written once");
        Assert.AreEqual(0, ui.Window.Popups.Count, "the menu closes on selection");
        Assert.IsTrue(field.IsFocused, "focus returns to the field");
        Assert.AreEqual("Monthly", ui.FindAccessible(SemanticRole.ComboBox, "Repeat").Value, "the field shows the new option");
    }

    [TestMethod]
    public void TabStopsOnceAtTheReadOnlyDropdown()
    {
        Node field = Field(static () => -1);
        Node next = MaterialUI.TextButton("Next", static () => { });
        using UITest ui = UITest.Mount(() => Column(field, next).Theme(MaterialTheme.Light), new Size(360, 320));
        ui.RunUntilIdle();

        TextNode label = ui.FindByText("Repeat");
        float resting = UITest.BoundsOf(label).Y;
        ui.Tab();
        ui.RunAnimations();
        Assert.IsTrue(field.IsFocused, "the field owns the menu and handles Enter");
        Assert.IsTrue(UITest.BoundsOf(label).Y < resting, "the empty field floats its label on focus");
        ui.Tab();
        Assert.IsTrue(next.IsFocused, "the read-only editor is part of the same tab stop");
        ui.RunAnimations();
        Assert.AreEqual(resting, UITest.BoundsOf(label).Y, 0.01f);
    }

    [TestMethod]
    public void KeyboardOpensMovesAndSelects()
    {
        int index = 0;
        Node field = Field(() => index, v => index = v);
        using UITest ui = UITest.Mount(() => Column(field).Padding(20).Theme(MaterialTheme.Light), new Size(360, 320));
        ui.RunUntilIdle();

        field.Focus();
        ui.RunUntilIdle();
        Assert.IsTrue(field.IsFocused, "the field takes focus");

        ui.Press(Key.Enter);
        ui.RunUntilIdle();
        Assert.AreEqual(1, ui.Window.Popups.Count, "Enter opens the menu");

        ui.Press(Key.FromNamed(NamedKey.ArrowDown));
        ui.Press(Key.Enter);
        ui.RunUntilIdle();
        Assert.AreEqual(1, index, "the arrow moved to the second option and Enter chose it");
        Assert.AreEqual(0, ui.Window.Popups.Count, "choosing closes the menu");
        Assert.IsTrue(field.IsFocused, "and focus stays with the field");
    }

    [TestMethod]
    public void AnIndexOutsideTheOptionsShowsAnEmptyFieldInsteadOfThrowing()
    {
        Node field = Field(static () => 7);
        using UITest ui = UITest.Mount(() => Column(field).Padding(20).Theme(MaterialTheme.Light), new Size(360, 320));
        ui.RunUntilIdle();

        Assert.ThrowsExactly<UITestException>(() => ui.FindByText("Daily"), "no option is shown as selected");
        Assert.IsTrue(string.IsNullOrEmpty(ui.FindAccessible(SemanticRole.ComboBox, "Repeat").Value), "the field is empty");
    }

    [TestMethod]
    public void TheChevronTurnsOverWhileTheMenuOpens()
    {
        Node field = Field();
        using UITest ui = UITest.Mount(() => Column(field).Padding(20).Theme(MaterialTheme.Light), new Size(360, 320));
        ui.RunUntilIdle();
        Rect slot = UITest.BoundsOf(ui.FindByTestId(Id + "-chevron"));
        Image closed = Crop(ui, slot);
        field.Focus();
        ui.RunUntilIdle();

        // Enter dispatches without running the animations, so the frames after it show the chevron mid-turn.
        ui.Press(Key.Enter);
        var turning = new List<byte[]>();
        for (int frame = 0; frame < 8; frame++)
        {
            ui.AdvanceTime(TimeSpan.FromMilliseconds(8));
            turning.Add(Crop(ui, slot).Bytes);
        }

        ui.RunAnimations();
        Image open = Crop(ui, slot);

        CollectionAssert.AreNotEqual(closed.Bytes, open.Bytes, "the open arrow faces the other way");
        Assert.IsTrue(turning.Exists(frame =>
                !frame.SequenceEqual(closed.Bytes) && !frame.SequenceEqual(open.Bytes)),
            "a frame shows the chevron between its two angles, not snapped to either");
    }

    [TestMethod]
    public void RightToLeftPutsTheChevronAtTheLogicalEnd()
    {
        float leftToRight;
        {
            Node field = Field();
            using UITest ui = UITest.Mount(() => Column(field).Padding(20).Theme(MaterialTheme.Light), new Size(360, 320));
            ui.RunUntilIdle();
            leftToRight = UITest.BoundsOf(ui.FindByTestId(Id + "-chevron")).X;
        }

        float rightToLeft;
        {
            Node field = Field();
            using UITest ui = UITest.Mount(
                () => Column(field.Direction(LayoutDirection.RightToLeft)).Padding(20).Theme(MaterialTheme.Light),
                new Size(360, 320));
            ui.RunUntilIdle();
            rightToLeft = UITest.BoundsOf(ui.FindByTestId(Id + "-chevron")).X;
        }

        Assert.IsLessThan(leftToRight, rightToLeft,
            "the chevron sits at the trailing edge, which mirrors to the left in a right-to-left field");
    }

    [TestMethod]
    public void ExpressiveOptionsKeepTheExposedMenuInsetsAndMoveTheCheckWithSelection()
    {
        Design previous = AppTheme.Design;
        try
        {
            MaterialDesign.Install();
            foreach (MaterialMenus.Variant variant in new[] { MaterialMenus.Variant.Standard, MaterialMenus.Variant.Vibrant })
            {
                var selection = new Signal<int>(1);
                Node field = MaterialUI.FilledExposedDropdownMenu(variant, () => selection.Value,
                    index => selection.Value = index, Options, "Repeat");
                using UITest ui = UITest.Mount(() => Column(field.Width(320)).AlignItems(Align.Start)
                    .Padding(20).Theme(MaterialTheme.Light), new Size(400, 400));
                ui.Click(field);
                ui.RunAnimations();

                // Source: ExposedDropdownMenuSamples.kt, ExposedDropdownMenuSample uses selectable items in
                // DropdownMenuContent, so the menu keeps its 8 dp padding and each item its 48 dp touch target.
                Rect popup = ui.Window.Popups[0].Placement.Bounds;
                Assert.AreEqual(320, popup.Width);
                Assert.AreEqual(2 * 8 + 3 * 48, popup.Height);
                Rect Item(string text) => UITest.BoundsOf(ui.FindAccessible(SemanticRole.MenuItemRadio, text).Node!);
                float Inset(string text) => UITest.BoundsOf(ui.FindAllContainingText(text)[^1]).X - Item(text).X;
                // Source: Menu.kt, DropdownMenuSelectableItemPadding and MenuArrangement. The leading box
                // expands to 20 dp for the selected icon, followed by the 8 dp gap and the label.
                Assert.AreEqual(320 - 2 * 4, Item("Weekly").Width);
                Assert.AreEqual(44, Item("Weekly").Height);
                Assert.AreEqual(16 + 8 + 20, Inset("Weekly"));
                Assert.AreEqual(16 + 8, Inset("Daily"));
                selection.Value = 0;
                ui.RunUntilIdle();
                ui.AdvanceTime(TimeSpan.FromMilliseconds(48));
                float moving = Inset("Daily");
                Assert.IsTrue(moving > 24 && moving < 44, $"the check expands into place ({moving})");
                ui.RunAnimations();
                Assert.AreEqual(16 + 8, Inset("Weekly"));
                Assert.AreEqual(16 + 8 + 20, Inset("Daily"));
                Assert.AreEqual(true, ui.FindAccessible(SemanticRole.MenuItemRadio, "Daily").Toggled);
                AppTheme.ReducesMotion = true;
                ui.RunUntilIdle();
                selection.Value = 2;
                ui.RunUntilIdle();
                Assert.AreEqual(16 + 8 + 20, Inset("Monthly"), "reduced motion places the check at once");
                AppTheme.ReducesMotion = false;
            }
        }
        finally
        {
            AppTheme.Design = previous;
        }
    }

    [TestMethod]
    public void TheMenuIsAsWideAsTheFieldAndItsItemsArePaddedAsTheFieldIs()
    {
        Design previous = AppTheme.Design;
        try
        {
            MaterialDesign.Install();
            Node field = Field();
            using UITest ui = UITest.Mount(
                () => Column(field.Width(300)).AlignItems(Align.Start).Padding(20).Theme(MaterialTheme.Light), new Size(400, 360));
            ui.RunUntilIdle();
            ui.Click(field);
            ui.RunAnimations();

            Node item = ui.FindAccessible(SemanticRole.MenuItemRadio, "Weekly").Node!;
            Rect row = UITest.BoundsOf(item);
            Rect label = UITest.BoundsOf(ui.FindAllContainingText("Weekly")[^1]);
            // Source: ExposedDropdownMenu.kt, exposedDropdownSize(matchAnchorWidth = true) and
            // ExposedDropdownMenuDefaults.ItemContentPadding (16 dp); its items carry no mark.
            Assert.AreEqual(300, row.Width, "the menu, and so each item, takes the field's width");
            Assert.AreEqual(16, label.X - row.X, "an option starts ItemContentPadding in, with no room kept for a mark");
            Assert.AreEqual(48, row.Height, "an option is a classic item, MenuListItemContainerHeight high");

            field.Width(340);
            ui.RunAnimations();
            Assert.AreEqual(340f, UITest.BoundsOf(item).Width, "the same open row grows with the field");
            field.Width(280);
            ui.RunAnimations();
            Assert.AreEqual(280f, UITest.BoundsOf(item).Width, "it can shrink again without reopening");
        }
        finally
        {
            AppTheme.Design = previous;
        }
    }

    private static Image Crop(UITest ui, Rect bounds) =>
        ui.Capture().Crop((int)bounds.X, (int)bounds.Y, (int)bounds.Width, (int)bounds.Height);
}
