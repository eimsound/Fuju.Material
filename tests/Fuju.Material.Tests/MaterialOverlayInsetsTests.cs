using Fuju;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>Modal layers keep their content clear of the window's safe area and an on-screen keyboard.</summary>
[TestClass]
public sealed class MaterialOverlayInsetsTests
{
    private const float Width = 390, Height = 640, SafeTop = 32, SafeBottom = 34, Keyboard = 312;
    private const float Visible = Height - Keyboard;

    [TestInitialize]
    public void ReduceMotion() => AppTheme.ReducesMotion = true;

    [TestCleanup]
    public void RestoreMotion() => AppTheme.ReducesMotion = null;

    private static UITest MountWindow()
    {
        var ui = UITest.Mount(() => Stack(Text("Page")), new Size(Width, Height));
        ui.Window.SetSafeAreaInsets(new Edges(0, SafeTop, 0, SafeBottom));
        ui.RunAnimations();
        return ui;
    }

    private static void ShowKeyboard(UITest ui, Node editor)
    {
        Assert.IsTrue(ui.Focus(editor));
        ui.Window.SetKeyboardInsets(new Edges(0, 0, 0, Keyboard));
        ui.RunAnimations();
    }

    private static void AssertAboveKeyboard(Node node, string what)
    {
        Rect bounds = node.BoundsInWindow;
        Assert.IsTrue(bounds.Bottom <= Visible + 0.01f, $"{what} ends at {bounds.Bottom}, under the keyboard at {Visible}");
        Assert.IsTrue(bounds.Y >= SafeTop - 0.01f, $"{what} starts at {bounds.Y}, under the status bar");
    }

    [TestMethod]
    public void AnAlertsFieldAndActionsStayAboveTheKeyboard()
    {
        using UITest ui = MountWindow();
        MaterialTextFieldNode field = MaterialUI.OutlinedTextField();
        Node confirm = MaterialUI.TextButton("Save", () => { });
        MaterialUI.AlertDialog(ui.Host, "Rename", confirm, Text("Rename"), Column(Text("Pick a name"), field));
        ui.RunAnimations();
        ShowKeyboard(ui, field.Editor);
        AssertAboveKeyboard(confirm, "the confirm action");
        AssertAboveKeyboard(field.Editor, "the field");
        Assert.AreEqual(new Rect(0, 0, Width, Height), ui.FindByTestId("material-dialog-backdrop").BoundsInWindow,
            "the scrim still covers the window");

        ui.Window.SetKeyboardInsets(default);
        ui.RunAnimations();
        Rect dialog = ui.FindByTestId("material-dialog-surface").BoundsInWindow;
        Assert.AreEqual((SafeTop + Height - SafeBottom) / 2, dialog.Y + dialog.Height / 2, 0.5f,
            "without a keyboard the alert is centred in the safe area once, not twice");
    }

    [TestMethod]
    public void AFullScreenDialogKeepsItsActionsAboveTheKeyboardAndItsSurfaceUnderTheBars()
    {
        using UITest ui = MountWindow();
        MaterialTextFieldNode field = MaterialUI.FilledTextField();
        Node confirm = MaterialUI.TextButton("Save", () => { });
        MaterialUI.FullScreenDialog(ui.Host, "New event", Column(field), confirm);
        ui.RunAnimations();
        ShowKeyboard(ui, field.Editor);
        AssertAboveKeyboard(confirm, "the confirm action");
        Assert.AreEqual(new Rect(0, 0, Width, Height), ui.FindByTestId("material-dialog-surface").BoundsInWindow,
            "the surface still fills the window behind the bars");
    }

    [TestMethod]
    public void AModalBottomSheetsContentStaysAboveTheKeyboard()
    {
        using UITest ui = MountWindow();
        MaterialTextFieldNode field = MaterialUI.FilledTextField();
        Node send = MaterialUI.Button(MaterialButtonVariant.Filled, "Send", () => { });
        MaterialUI.ModalBottomSheet(ui.Host, Column(field, send), "Reply", skipPartiallyExpanded: true);
        ui.RunAnimations();
        Rect before = ui.FindByTestId("material-bottom-sheet").BoundsInWindow;
        Assert.IsTrue(send.BoundsInWindow.Bottom <= Height - SafeBottom + 0.01f, "the content ends above the navigation bar");
        Assert.AreEqual(Height, before.Bottom, 0.01f, "the sheet's surface reaches the window's bottom edge");

        ShowKeyboard(ui, field.Editor);
        AssertAboveKeyboard(send, "the send action");
        AssertAboveKeyboard(field.Editor, "the field");
        Rect after = ui.FindByTestId("material-bottom-sheet").BoundsInWindow;
        Assert.AreEqual(Height, after.Bottom, 0.01f, "the surface runs on behind the keyboard");
        Assert.IsTrue(after.Y >= SafeTop - 0.01f, "the sheet stops under the status bar");

        ui.Window.SetKeyboardInsets(default);
        ui.RunAnimations();
        Assert.AreEqual(before, ui.FindByTestId("material-bottom-sheet").BoundsInWindow, "closing the keyboard restores the sheet");
    }

    [TestMethod]
    public void AModalSideSheetsLongFormRevealsTheFocusedFieldAboveTheKeyboard()
    {
        using UITest ui = MountWindow();
        var rows = new List<Node>();
        for (int i = 0; i < 8; i++)
            rows.Add(Text($"Row {i}").MinHeight(48));
        MaterialTextFieldNode field = MaterialUI.OutlinedTextField();
        Node apply = MaterialUI.Button(MaterialButtonVariant.Filled, "Apply", () => { });
        rows.Add(field);
        rows.Add(apply);
        MaterialUI.ModalSideSheet(ui.Host, Column(rows.ToArray()), "Filters");
        ui.RunAnimations();
        Assert.IsTrue(ui.FindByTestId("material-sheet-scroll").BoundsInWindow.Y >= SafeTop - 0.01f,
            "the content starts under the status bar");
        ShowKeyboard(ui, field.Editor);
        AssertAboveKeyboard(field.Editor, "the focused field");
        Rect surface = ui.FindByTestId("material-side-sheet").BoundsInWindow;
        Assert.AreEqual(0, surface.Y, 0.01f);
        Assert.AreEqual(Height, surface.Bottom, 0.01f, "the surface spans the window's height");
    }

    [TestMethod]
    public void DateAndTimeDialogsKeepTheirActionsAboveTheKeyboard()
    {
        using UITest ui = MountWindow();
        var date = new MaterialDatePickerState(displayMode: MaterialDatePickerDisplayMode.Input);
        MaterialUI.DatePickerDialog(ui.Host, date, _ => { });
        ui.RunAnimations();
        ShowKeyboard(ui, ui.Find<TextEditorNode>());
        AssertAboveKeyboard(ui.FindByTestId("date-dialog-confirm"), "the date dialog's confirm action");
    }

    [TestMethod]
    public void ATimeInputDialogKeepsItsActionsAboveTheKeyboard()
    {
        using UITest ui = MountWindow();
        var time = new MaterialTimePickerState(new TimeOnly(9, 30)) { Mode = MaterialTimePickerDisplayMode.Input };
        MaterialUI.TimePickerDialog(ui.Host, time);
        ui.RunAnimations();
        ShowKeyboard(ui, ui.FindAll<TextEditorNode>()[1]);
        AssertAboveKeyboard(ui.FindByText("OK"), "the time dialog's confirm action");
    }
}
