using Fuju.Accessibility;
using Fuju.Input;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialSearchBarTests
{
    [TestMethod]
    public void DockedResultsFadeWhileLeavingTheOwnerFieldFocused()
    {
        AppTheme.ReducesMotion = false;
        try
        {
            var search = MaterialSearchBar.Create(static () => "", static _ => { }, "Search", static _ => { },
                () => Text("Result").Padding(24));
            using UITest ui = UITest.Mount(() => Column(search).Padding(16).Theme(MaterialTheme.Light), new Size(420, 280));
            Assert.IsTrue(ui.Focus(search.Field));
            TestWindow popup = ui.Window.Popups[0];
            ui.AdvanceTime(TimeSpan.FromMilliseconds(180));
            var entering = popup.TestRenderer.Capture()[8, 20];
            ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
            var entered = popup.TestRenderer.Capture()[8, 20];
            Assert.AreNotEqual(entered, entering);
            Assert.IsTrue(entering.A > 0, "the popup is partway through its fade");

            Assert.IsTrue(ui.Press(Key.Escape));
            Assert.IsFalse(search.IsExpanded);
            Assert.IsTrue(search.Field.IsFocused);
            Assert.IsFalse(popup.IsClosed);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(145));
            var exiting = popup.TestRenderer.Capture()[8, 20];
            Assert.AreNotEqual(entered, exiting);
            Assert.IsTrue(exiting.A > 0, "the closing popup is still painting");
            ui.AdvanceTime(TimeSpan.FromMilliseconds(450));
            Assert.IsTrue(popup.IsClosed);
        }
        finally
        {
            AppTheme.ReducesMotion = null;
        }
    }

    [TestMethod]
    public void FocusTypingEscapeAndEnterDriveTheExpandedSearchPresentation()
    {
        string query = string.Empty;
        string? submitted = null;
        MaterialSearchBarNode search = null!;
        using UITest ui = UITest.Mount(() => Column(
                search = MaterialSearchBar.Create(() => query, value => query = value, "Gallery search", value => submitted = value,
                    () => Text("Search results")))
            .Padding(16)
            .Theme(MaterialTheme.Light), new Size(480, 260));

        Assert.IsNotNull(ui.FindAccessible(SemanticRole.SearchInput, "Gallery search"));
        Assert.IsTrue(ui.Focus(search.Field));
        Assert.IsTrue(search.IsExpanded, "focus expands the docked search surface");
        ui.Type("palette");
        Assert.AreEqual("palette", query, "the query is bound outward as it changes");
        Node clearButton = ui.FindAccessible(SemanticRole.Button, "Delete").Node!;
        Assert.IsTrue(ui.Press(Key.Escape));
        Assert.IsFalse(search.IsExpanded);
        ui.Click(clearButton);
        Assert.AreEqual(string.Empty, search.Field.Text);
        Assert.AreEqual(string.Empty, query, "the clear-button click notifies the query owner");
        ui.Type("palette");

        Assert.IsTrue(ui.Press(Key.Escape));
        Assert.IsFalse(search.IsExpanded, "Escape dismisses the results while retaining the query");
        Assert.IsTrue(search.Field.IsFocused, "field Escape leaves keyboard focus on the field");
        Assert.AreEqual("palette", query);

        search.Expand();
        Assert.IsTrue(search.IsExpanded);
        Assert.IsTrue(ui.Press(Key.Enter));
        Assert.AreEqual("palette", submitted, "Enter submits the current query");
        Assert.IsFalse(search.IsExpanded, "submission collapses the results surface");
    }

    [TestMethod]
    public void DockedSearchMovesActiveResultAndActivatesItWithoutLosingEditableFieldFocus()
    {
        string query = string.Empty;
        string? activated = null;
        string? submitted = null;
        Node first = null!, second = null!;
        var showSecond = new Signal<bool>(true);
        MaterialSearchBarNode search = null!;
        using UITest ui = UITest.Mount(
            () => Column(
                    MaterialButton.Filled("Before search", static () => { }),
                    search = MaterialSearchBar.Create(() => query, value => query = value, "Search", value => submitted = value,
                        () => Column(
                            first = MaterialButton.Filled("First result", () => activated = "first"),
                            Show(() => showSecond.Value,
                                () => second = MaterialButton.Filled("Second result", () => activated = "second"),
                                () => Text("No second result")))))
                .Theme(MaterialTheme.Light),
            new Size(360, 220));

        Node beforeSearch = ui.FindAccessible(SemanticRole.Button, "Before search").Node!;
        Assert.IsTrue(ui.Focus(beforeSearch));
        Assert.IsTrue(ui.Press(Key.Tab), "keyboard Tab focuses the editable search field");
        Assert.IsTrue(search.Field.IsFocused);
        ui.Type("palette");
        Assert.IsTrue(search.IsExpanded);
        Assert.IsTrue(ui.Press(Key.ArrowDown));
        Assert.IsTrue(search.Field.IsFocused, "the editable field keeps keyboard focus for text and IME input");
        Assert.IsTrue(first.IsFocused, "ArrowDown gives the first eligible result a visible focus indication");
        Assert.IsTrue(first.GetInteraction().IsFocusVisible, "selection uses the result control's keyboard focus style");
        Assert.IsTrue(ui.Press(Key.ArrowDown));
        Assert.IsTrue(second.IsFocused, "a second ArrowDown advances active selection");
        Assert.IsTrue(ui.Press(Key.ArrowUp));
        Assert.IsTrue(first.IsFocused, "ArrowUp returns to the previous result");
        ui.Type("!");
        Assert.AreEqual("palette!", query, "typing continues in the field after result navigation");
        Assert.IsTrue(search.Field.IsFocused);

        Assert.IsTrue(ui.Press(Key.Enter));
        Assert.AreEqual("first", activated, "Enter invokes the selected result's normal click action");
        Assert.IsNull(submitted, "the query submits only when no result is selected");
        Assert.IsTrue(search.IsExpanded, "result activation preserves the pointer interaction's open-results behavior");

        Assert.IsTrue(ui.Press(Key.ArrowDown));
        Assert.IsTrue(second.IsFocused);
        showSecond.Value = false;
        ui.RunUntilIdle();
        Assert.IsFalse(second.IsMounted, "reactive result replacement unmounts the old active control");
        Assert.IsTrue(ui.Press(Key.Enter));
        Assert.AreEqual("palette!", submitted, "Enter submits after the active result is removed");
        Assert.AreEqual("first", activated, "a removed result is not activated through a stale reference");
    }

    [TestMethod]
    public void KeyboardSelectionScrollsOverflowingResultsIntoView()
    {
        string? activated = null;
        var search = MaterialSearchBar.Create(static () => "", static _ => { }, "Search", static _ => { },
            () => Column(Enumerable.Range(1, 24).Select(index =>
                MaterialButton.Text($"Result {index}", () => activated = $"Result {index}")).ToArray()));
        using UITest ui = UITest.Mount(() => Column(search).Padding(16).Theme(MaterialTheme.Light), new Size(420, 280));
        Assert.IsTrue(ui.Focus(search.Field));
        var viewport = (ScrollViewNode)search.Popup.Popup!.Root!;
        Assert.AreEqual(0f, viewport.ScrollOffset.Y);
        Assert.IsTrue(ui.Press(Key.ArrowUp), "up wraps from the field to the last result");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        Assert.IsGreaterThan(0f, viewport.ScrollOffset.Y);
        Assert.IsTrue(search.Field.IsFocused);
        Assert.IsTrue(ui.Press(Key.Enter));
        Assert.AreEqual("Result 24", activated);
    }

    [TestMethod]
    public void DockedSearchAndResultsRespectRtlAndConstrainedDesktopWidth()
    {
        string query = string.Empty;
        MaterialSearchBarNode search = null!;
        bool activated = false;
        using UITest ui = UITest.Mount(
            () => Column(search = MaterialSearchBar.Create(() => query, value => query = value, "Search", static _ => { },
                    () => MaterialButton.Filled("Open result", () => activated = true)))
                .Width(300)
                .Direction(LayoutDirection.RightToLeft)
                .Padding(12)
                .Theme(MaterialTheme.Light),
            new Size(340, 220));

        Rect bounds = UITest.BoundsOf(search);
        Assert.IsLessThanOrEqualTo(340f, bounds.Right, "the field stays within its constrained desktop window");
        Assert.IsTrue(ui.Focus(search.Field));
        Assert.IsTrue(search.IsExpanded);
        Assert.AreEqual(LayoutDirection.RightToLeft, search.Field.IsRightToLeft ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight);
        Rect fieldBounds = UITest.BoundsOf(search.Field);
        Rect popupBounds = ui.Window.Popups[0].Placement.Bounds;
        Assert.IsGreaterThanOrEqualTo(fieldBounds.Width, popupBounds.Width, "the results surface matches the docked field width");
        Node result = ui.FindAccessible(SemanticRole.Button, "Open result").Node!;
        TestWindow popupWindow = ui.Window.Popups[0];
        popupWindow.Click(UITest.CenterOf(result));
        Assert.IsTrue(activated);
        Assert.IsTrue(search.IsExpanded, "activating a caller-owned result does not implicitly dismiss search");
        ui.Window.Click(new Point(330, 210));
        ui.RunUntilIdle();
        Assert.IsFalse(search.IsExpanded);

        search.Enabled(false);
        search.Expand();
        Assert.IsFalse(search.IsExpanded, "a disabled search control cannot expand programmatically");
        Assert.IsTrue(ui.FindAccessible(SemanticRole.SearchInput, "Search").IsDisabled);
    }
}
