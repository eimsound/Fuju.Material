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
        ui.Click(clearButton);
        Assert.IsFalse(search.IsExpanded, "the press on the owner dismisses the open popup");
        Assert.AreEqual("palette", query, "a press consumed for light dismissal does not also clear the query");
        ui.Click(clearButton);
        Assert.AreEqual(string.Empty, search.Field.Text);
        Assert.AreEqual(string.Empty, query, "clearing notifies the query owner");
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
