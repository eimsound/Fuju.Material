using Fuju;
using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Testing;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialDatePickerInputTests
{
    private static readonly Size Window = new(360, 620);

    private static MaterialDatePickerState State(DateOnly? selected = null, Func<DateOnly, bool>? isDateEnabled = null) =>
        new(selected, isDateEnabled: isDateEnabled, dateFormat: MaterialDatePickerTests.UnitedStates(),
            displayMode: MaterialDatePickerDisplayMode.Input, firstYear: 2000, lastYear: 2060);

    private static MaterialTextFieldNode Field(UITest ui, string testId = "date-input") => (MaterialTextFieldNode)ui.FindByTestId(testId);

    [TestMethod]
    public void InputFormIsAnOutlinedFieldLabelledDateUnderTheInputHeadline()
    {
        MaterialDatePickerState state = State();
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)), Window);
        // Source: the 1.5.0 resources: date_input_title is "Select date" and date_input_headline "Entered date".
        Assert.IsNotNull(ui.FindByText("Select date"));
        Assert.IsNotNull(ui.FindByText("Entered date"));
        MaterialTextFieldNode field = Field(ui);
        Assert.AreEqual(TextInputPurpose.Number, field.Editor.InputPurpose);
        Assert.AreEqual("Date", field.LabelText, "date_input_label");
        Assert.AreEqual("MM/DD/YYYY", field.PlaceholderText, "the pattern, in capitals, is the placeholder");
        Rect bounds = UITest.BoundsOf(field);
        // Source: DateInput.kt, InputTextFieldPadding: start 24, end 24, top 10, under the 120 header.
        Assert.AreEqual(24f, bounds.X, 0.1f);
        Assert.AreEqual(360f - 24f, bounds.Right, 0.1f);
        Assert.AreEqual(120f + 10f, bounds.Y, 0.1f);
        Assert.ThrowsExactly<UITestException>(() => ui.FindByTestId("date-apply"), "no button applies the text: it is checked as it is typed");
        Assert.ThrowsExactly<UITestException>(() => ui.FindByTestId("date-months"), "the calendar is not composed in the input mode");
        Assert.IsFalse(field.Editor.IsFocused);
        // Source: DateInputTextField asks for the focus after MotionTokens.DurationMedium2, 300 ms.
        ui.Window.Frame(TimeSpan.FromMilliseconds(16));
        ui.Window.Frame(TimeSpan.FromMilliseconds(200));
        Assert.IsFalse(field.Editor.IsFocused, "not before 300 ms");
        ui.Window.Frame(TimeSpan.FromMilliseconds(150));
        Assert.IsTrue(field.Editor.IsFocused, "the field takes the focus 300 ms after it appears");
    }

    [TestMethod]
    public void TypingTakesDigitsOnlyPutsTheDelimitersInAndSelectsACompleteDate()
    {
        MaterialDatePickerState state = State();
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)), Window);
        MaterialTextFieldNode field = Field(ui);
        ui.Type(field.Editor, "03");
        Assert.AreEqual("03/", ShownText.Of(ui, field), "the delimiter follows the month by itself");
        ui.Type(field.Editor, "x-/");
        Assert.AreEqual("03/", ShownText.Of(ui, field), "anything but a digit is refused");
        ui.Type(field.Editor, "2120");
        Assert.AreEqual("03/21/20", ShownText.Of(ui, field));
        Assert.IsNull(state.SelectedDate, "an incomplete date selects nothing");
        Assert.AreEqual(string.Empty, field.ErrorText ?? string.Empty, "and is not an error");
        ui.Type(field.Editor, "24");
        Assert.AreEqual("03/21/2024", ShownText.Of(ui, field));
        Assert.AreEqual("03212024", field.Editor.Text, "the delimiters are shown, not part of the value");
        Assert.AreEqual(new DateOnly(2024, 3, 21), state.SelectedDate, "a complete, valid date is selected as it is typed");
        Assert.IsNotNull(ui.FindByText("Mar 21, 2024"), "and is the headline");
        ui.Type(field.Editor, "9");
        Assert.AreEqual("03/21/2024", ShownText.Of(ui, field), "the pattern's length is the limit");
        ui.Press(Key.FromNamed(NamedKey.Backspace));
        Assert.AreEqual("03/21/202", ShownText.Of(ui, field));
        ui.Press(Key.FromNamed(NamedKey.ArrowLeft));
        ui.Press(Key.FromNamed(NamedKey.ArrowLeft));
        ui.Press(Key.FromNamed(NamedKey.ArrowLeft));
        ui.Press(Key.FromNamed(NamedKey.Backspace));
        Assert.AreEqual("03/22/02", ShownText.Of(ui, field), "a deletion after a delimiter takes the digit before it");
        ui.Type("x");
        Assert.AreEqual(3, field.Editor.Selection.Caret, "a refused edit leaves the caret where it was");
        ui.Type("1");
        Assert.AreEqual("03/21/202", ShownText.Of(ui, field), "and typing there puts it back in place");
        ui.Type("y");
        ui.PressShortcut(Key.FromCodePoint('Z'));
        Assert.AreEqual("03/22/02", ShownText.Of(ui, field), "a refused edit is no undo step: undo takes the digit typed before it");
        Assert.IsNull(state.SelectedDate, "an incomplete date clears the selection");
        Assert.IsNotNull(ui.FindByText("Entered date"));
    }

    [TestMethod]
    public void ACompleteDateThatIsWrongSaysWhy()
    {
        MaterialDatePickerState state = State(isDateEnabled: date => date.Day != 12);
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)), Window);
        MaterialTextFieldNode field = Field(ui);
        float plain = UITest.BoundsOf(ui.FindByTestId("date-picker-inline")).Height;
        ui.Type(field.Editor, "02312024");
        Assert.AreEqual("Date does not match expected pattern: MM/DD/YYYY", field.ErrorText);
        Assert.IsNull(state.SelectedDate);
        Assert.IsNotNull(ui.FindByText("Date does not match expected pattern: MM/DD/YYYY"), "the error is the field's supporting text");
        Assert.IsTrue(UITest.BoundsOf(ui.FindByTestId("date-picker-inline")).Height >= plain, "the form makes room for it");
        Clear(ui, 8);
        Assert.AreEqual(string.Empty, field.ErrorText ?? string.Empty, "an incomplete date has no error");
        Assert.AreEqual(string.Empty, field.Editor.Text, "one deletion a digit: the caret passes over the delimiters");
        ui.Type(field.Editor, "01011999");
        Assert.AreEqual("01/01/1999", ShownText.Of(ui, field));
        Assert.AreEqual("Date out of expected year range 2000 - 2060", field.ErrorText);
        Clear(ui, 8);
        ui.Type(field.Editor, "03122024");
        Assert.AreEqual("Date not allowed: Mar 12, 2024", field.ErrorText);
        Assert.IsNull(state.SelectedDate);
        Clear(ui, 8);
        ui.Type(field.Editor, "03132024");
        Assert.AreEqual(string.Empty, field.ErrorText ?? string.Empty);
        Assert.AreEqual(new DateOnly(2024, 3, 13), state.SelectedDate);
    }

    [TestMethod]
    public void TheToggleSwitchesTheFormAndTheFieldShowsTheSelection()
    {
        var state = new MaterialDatePickerState(new DateOnly(2024, 3, 10), dateFormat: MaterialDatePickerTests.UnitedStates(), firstYear: 2000, lastYear: 2060);
        state.DisplayedMonth = new DateOnly(2025, 7, 1);
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)), Window);
        Node toggle = ui.FindByTestId("date-mode-toggle");
        Assert.AreSame(toggle, ui.FindAccessible(SemanticRole.Button, "Switch to text input mode").Node);
        ui.Click(toggle);
        ui.RunAnimations();
        Assert.AreEqual(MaterialDatePickerDisplayMode.Input, state.DisplayMode);
        Assert.AreEqual("03/10/2024", ShownText.Of(ui, Field(ui)), "the field opens with the selected date");
        Assert.AreSame(ui.FindByTestId("date-mode-toggle"), ui.FindAccessible(SemanticRole.Button, "Switch to calendar input mode").Node);
        Clear(ui, 2, Field(ui));
        ui.Type(Field(ui).Editor, "25");
        Assert.AreEqual(new DateOnly(2025, 3, 10), state.SelectedDate);
        ui.Click(ui.FindByTestId("date-mode-toggle"));
        ui.RunAnimations();
        Assert.AreEqual(MaterialDatePickerDisplayMode.Picker, state.DisplayMode);
        // Source: DatePickerStateImpl.displayMode's setter shows the selection's month.
        Assert.AreEqual(new DateOnly(2025, 3, 1), state.DisplayedMonth);
        Assert.IsNotNull(ui.FindByText("March 2025"));
        Assert.IsNotNull(ui.FindByTestId("date-day-2025-03-10"));
    }

    private static void Clear(UITest ui, int count, MaterialTextFieldNode? field = null)
    {
        if (field is not null)
        {
            ui.Focus(field.Editor);
        }
        for (int i = 0; i < count; i++)
        {
            ui.Press(Key.FromNamed(NamedKey.Backspace));
        }
    }
}
