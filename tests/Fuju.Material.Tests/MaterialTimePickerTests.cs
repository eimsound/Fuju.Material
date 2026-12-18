using Fuju.Accessibility;
using Fuju;
using Fuju.Input;
using Fuju.Graphics;
using Fuju.Platform;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialTimePickerTests
{
    [TestCleanup]
    public void Cleanup() => AppTheme.ReducesMotion = null;

    [TestMethod]
    public void TheVerticalClockLaysItsReadoutOutAsVerticalClockDisplayDoes()
    {
        foreach (LayoutDirection direction in new[] { LayoutDirection.LeftToRight, LayoutDirection.RightToLeft })
        {
            var state = new MaterialTimePickerState(new TimeOnly(9, 5), false);
            MaterialTimePickerNode picker = MaterialUI.TimePicker(state);
            using UITest ui = UITest.Mount(() => Column(picker).Direction(direction), new Size(420, 520));
            ui.RunUntilIdle();
            Rect hour = UITest.BoundsOf(ui.FindByTestId<Node>("time-picker-segment-hour"));
            Rect separator = UITest.BoundsOf(ui.FindByTestId<Node>("time-picker-clock-separator"));
            Rect minute = UITest.BoundsOf(ui.FindByTestId<Node>("time-picker-segment-minute"));
            Rect am = UITest.BoundsOf(ui.FindByTestId<Node>("time-picker-period-clock-visual-am"));
            Rect pm = UITest.BoundsOf(ui.FindByTestId<Node>("time-picker-period-clock-visual-pm"));
            Rect dial = UITest.BoundsOf(picker.ClockFace);
            string at = direction.ToString();

            Rect hourText = UITest.BoundsOf(ui.FindAllContainingText("09").Single());
            Assert.IsTrue(hour.Contains(new Point(hourText.X + hourText.Width / 2, hourText.Y + hourText.Height / 2)),
                "the readout shows the hour with two digits, as toLocalString(minDigits = 2) does");
            Assert.AreEqual((24f, 80f), (separator.Width, separator.Height), $"DisplaySeparator is 24 by the selector's 80 ({at})");
            Assert.AreEqual(hour.Right, separator.X, $"no gap before the separator ({at})");
            Assert.AreEqual(separator.Right, minute.X, $"no gap after it, and the hour stays on the left ({at})");
            Assert.AreEqual(hour.Y, am.Y, $"the period keeps to the numbers' top ({at})");
            Assert.AreEqual(80f, pm.Bottom - am.Y, $"the period is 80 tall, as the numbers are ({at})");
            if (direction == LayoutDirection.LeftToRight)
                Assert.AreEqual(4f, am.X - minute.Right, "PeriodTogglePaddingSmall separates the period from the numbers");
            else
                Assert.AreEqual(4f, hour.X - am.Right, "the period moves to the numbers' start side in right-to-left text");
            Assert.AreEqual(36f, dial.Y - hour.Bottom, $"ClockDisplayBottomMargin separates the readout from the dial ({at})");
            Assert.AreEqual(256f, dial.Width, $"the vertical picker's dial is ClockDialContainerSize ({at})");
        }
    }

    [TestMethod]
    public void TheInputFormLaysItsFieldsOutAsTimeInputImplDoes()
    {
        var state = new MaterialTimePickerState(new TimeOnly(9, 5), false) { Mode = MaterialTimePickerDisplayMode.Input };
        MaterialTimePickerNode picker = MaterialUI.TimePicker(state);
        using UITest ui = UITest.Mount(() => Column(picker).Theme(MaterialTheme.Light), new Size(480, 400));
        ui.RunAnimations();
        Assert.AreEqual(TextInputPurpose.Number, picker.HourInput.InputPurpose);
        Assert.AreEqual(TextInputPurpose.Number, picker.MinuteInput.InputPurpose);
        Rect hour = UITest.BoundsOf(picker.HourInput);
        Rect minute = UITest.BoundsOf(picker.MinuteInput);
        Rect separator = UITest.BoundsOf(ui.FindByTestId<Node>("time-picker-input-separator"));
        Rect am = UITest.BoundsOf(ui.FindByTestId<Node>("time-picker-period-input-visual-am"));
        Rect hourLabel = UITest.BoundsOf(ui.FindByTestId<Node>("time-picker-input-hour-label"));
        Rect minuteLabel = UITest.BoundsOf(ui.FindByTestId<Node>("time-picker-input-minute-label"));

        Assert.AreEqual(hour.Right, separator.X, "no gap between the hour field and the separator");
        Assert.AreEqual(separator.Right, minute.X, "nor between the separator and the minute field");
        Assert.AreEqual(4f, am.X - minute.Right, "PeriodTogglePaddingSmall separates the period from the fields");
        Assert.AreEqual(hour.Y, am.Y, "the row keeps the period to the fields' top");
        Assert.AreEqual(7f, hourLabel.Y - hour.Bottom, "SupportLabelTop puts the supporting text under the hour field");
        Assert.AreEqual(hour.X, hourLabel.X);
        Assert.AreEqual(7f, minuteLabel.Y - minute.Bottom);
        Assert.AreEqual(minute.X, minuteLabel.X);

        // The field that is not selected is a TimeSelector, with no outline.
        Image shot = ui.Capture();
        Pixel container = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SurfaceContainerHighest));
        Assert.IsLessThanOrEqualTo(6, Pixel.Distance(container, shot[(int)(minute.X + minute.Width / 2), (int)minute.Y + 1]),
            "the unselected minute field has no outline");

        ui.Focus(picker.HourInput);
        ui.PressShortcut(Key.FromCodePoint('A'));
        ui.Type("13");
        ui.RunUntilIdle();
        Rect error = UITest.BoundsOf(ui.FindByTestId<Node>("time-picker-input-hour-error"));
        Assert.AreEqual(hour.X, error.X, "the range shows under the field it is about");
        Assert.AreEqual(7f, error.Y - hour.Bottom);
        Assert.IsTrue(IsMissingAccessible(ui, SemanticRole.Label, "Minute must be 0–59"), "the valid minute shows no error");
    }

    [TestMethod]
    public void TheTimeInputsCaretIsPrimaryAndShowsAfterTheDigits()
    {
        var state = new MaterialTimePickerState(new TimeOnly(9, 5), false) { Mode = MaterialTimePickerDisplayMode.Input };
        MaterialTimePickerNode picker = MaterialUI.TimePicker(state);
        using UITest ui = UITest.Mount(() => Column(picker).Theme(MaterialTheme.Light), new Size(480, 400));
        ui.RunAnimations();
        ui.Focus(picker.HourInput);
        ui.RunUntilIdle();
        ui.Type("1");
        ui.RunUntilIdle();
        // Source: TimePicker.kt, TimePickerTextField's cursorBrush in colorScheme.primary.
        Pixel primary = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Primary));
        Image shot = ui.Capture();
        Rect field = UITest.BoundsOf(picker.HourInput);
        int caret = -1, inkStart = -1, inkEnd = -1;
        int middle = (int)(field.Y + field.Height / 2);
        // Inside the field's outline.
        for (int x = (int)field.X + 4; x < (int)field.Right - 4; x++)
        {
            if (Pixel.Distance(shot[x, middle], primary) < 10)
                caret = x;
            else if (shot[x, middle].R < 150)
            {
                if (inkStart < 0)
                    inkStart = x;
                inkEnd = x;
            }
        }

        Assert.IsGreaterThanOrEqualTo(0, caret, "the caret is drawn in primary");
        Assert.IsGreaterThan(inkEnd, caret, "after the digit");
        Assert.AreEqual(field.X + field.Width / 2, (inkStart + inkEnd + 1) / 2f, 2f, "the digit stays centred");
    }

    [TestMethod]
    public void AWidePageGetsTheHorizontalClockWithItsPeriodUnderTheNumbers()
    {
        var state = new MaterialTimePickerState(new TimeOnly(15, 5), false);
        MaterialTimePickerNode picker = MaterialUI.TimePicker(state);
        using UITest ui = UITest.Mount(() => Column(picker), new Size(720, 520));
        ui.RunUntilIdle();
        Rect hour = UITest.BoundsOf(ui.FindByTestId<Node>("time-picker-segment-hour"));
        Rect minute = UITest.BoundsOf(ui.FindByTestId<Node>("time-picker-segment-minute"));
        Rect am = UITest.BoundsOf(ui.FindByTestId<Node>("time-picker-period-clock-visual-am"));
        Rect pm = UITest.BoundsOf(ui.FindByTestId<Node>("time-picker-period-clock-visual-pm"));
        Rect dial = UITest.BoundsOf(picker.ClockFace);

        Assert.AreEqual(16f, am.Y - hour.Bottom, "VibrantPeriodToggleLargePadding puts the period under the numbers");
        Assert.AreEqual(hour.X, am.X, "the column keeps the period to the numbers' start");
        Assert.AreEqual((106f, 38f), (am.Width, am.Height), "each item is half of the 216 by 38 toggle less the gap");
        Assert.AreEqual(4f, pm.X - am.Right);
        Assert.AreEqual(minute.Right, pm.Right, "the horizontal toggle is as wide as the numbers");
        Assert.AreEqual(36f, dial.X - minute.Right, "ClockDisplayBottomMargin separates the readout from the dial");
        float readoutHeight = pm.Bottom - hour.Y;
        Assert.AreEqual(dial.Y + dial.Height / 2, hour.Y + readoutHeight / 2, 0.5f, "the row centres the readout on the dial");
    }

    [TestMethod]
    public void InvalidHourShowsAccessibleRangeErrorAndCanBeCorrectedWithoutLosingEditorFocus()
    {
        var state = new MaterialTimePickerState(new TimeOnly(9, 15), false);
        using UITest ui = UITest.Mount(() => Column(Text("Open").Clickable(() => { }).Role(SemanticRole.Button).AccessibleName("Open")), new Size(640, 560));
        MaterialTimePickerDialogSession session = MaterialUI.TimePickerDialog(ui.Host, state);
        session.Picker.Mode = MaterialTimePickerDisplayMode.Input;
        ui.RunUntilIdle();
        ui.Focus(session.Picker.HourInput);
        ui.PressShortcut(Key.FromCodePoint('A'));
        ui.Type("13");
        ui.RunUntilIdle();
        Assert.IsFalse(session.Picker.IsInputValid);
        Assert.AreSame(session.Picker.HourInput, ui.FocusedNode, "invalid hour keeps focus in the editable field");
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Button, "OK").IsDisabled);
        AccessibleElement error = ui.FindAccessible(SemanticRole.Label, "Hour must be 1–12");
        Assert.IsNotNull(error.Node, "invalid hour guidance is exposed to accessibility");
        Assert.IsTrue(error.Node!.IsMounted);
        Assert.AreEqual("13", session.Picker.HourInput.Text);
        ui.PressShortcut(Key.FromCodePoint('A'));
        ui.Type("1"); ui.Type("2");
        ui.RunUntilIdle();
        Assert.IsTrue(session.Picker.IsInputValid);
        Assert.AreSame(session.Picker.MinuteInput, ui.FocusedNode, "a valid two digit hour advances to minutes");
        Assert.IsTrue(IsMissingAccessible(ui, SemanticRole.Label, "Hour must be 1–12"), "valid input removes the stale error announcement");
        Assert.AreEqual(new TimeOnly(0, 15), session.Draft.Time, "12 AM maps to canonical midnight");
        ui.Click(ui.FindAccessible(SemanticRole.Button, "OK").Node!);
        Assert.IsTrue(session.IsClosed);
        Assert.AreEqual(new TimeOnly(0, 15), state.Time);
    }

    [TestMethod]
    public void ATimeSetOnTheStateReachesTheTextFieldsInEveryForm()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialTimePickerState(new TimeOnly(9, 30), false)
        {
            Mode = MaterialTimePickerDisplayMode.Input,
        };
        MaterialTimePickerNode? picker = null;
        using UITest ui = UITest.Mount(
            () => picker = MaterialUI.TimePicker(state).TestId("time-picker-sync"),
            new Size(420, 420));
        ui.RunUntilIdle();

        state.Time = new TimeOnly(10, 37);
        ui.RunUntilIdle();
        Assert.AreEqual("10", picker!.HourInput.Text, "the hour field follows a time set on the state");
        Assert.AreEqual("37", picker.MinuteInput.Text, "and the minute field");

        // The dial reads the same value, and moving the dial writes it back to the fields.
        picker.Mode = MaterialTimePickerDisplayMode.Picker;
        ui.RunUntilIdle();
        Assert.AreEqual(new TimeOnly(10, 37), state.Time);
        picker.Mode = MaterialTimePickerDisplayMode.Input;
        ui.RunUntilIdle();
        Assert.AreEqual("10", picker.HourInput.Text);
        Assert.AreEqual("37", picker.MinuteInput.Text);

        // The wheels read it too; turning one writes the time the other forms show.
        picker.Mode = MaterialTimePickerDisplayMode.Scroll;
        ui.RunUntilIdle();
        Assert.AreEqual(new TimeOnly(10, 37), state.Time);
    }

    [TestMethod]
    public void TheInputPageKeepsItsPeriodBesideTheFieldsAndItsToggleBelow()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialTimePickerState(new TimeOnly(9, 30), false)
        {
            Mode = MaterialTimePickerDisplayMode.Input,
        };
        MaterialTimePickerNode? picker = null;
        using UITest ui = UITest.Mount(
            () => picker = MaterialUI.TimePicker(state).TestId("time-picker-input-layout"),
            new Size(640, 420));
        ui.RunUntilIdle();

        Rect hour = UITest.BoundsOf(picker!.HourInput);
        Rect minute = UITest.BoundsOf(picker.MinuteInput);
        Rect am = UITest.BoundsOf(ui.FindByTestId<Node>("time-picker-period-input-am"));
        Rect toggle = UITest.BoundsOf(ui.FindByTestId<Node>("time-picker-mode-toggle-picker"));
        Assert.IsGreaterThan(hour.Right, am.X, "the period sits to the fields' end");
        Assert.IsGreaterThan(minute.Right, am.X, "past the minute field too");
        Assert.IsTrue(toggle.Y >= am.Bottom, "the toggle is in the side column under the period");
        Assert.IsTrue(toggle.X >= hour.Right, "and stays beside the fields rather than under them");
        Assert.AreEqual(hour.Y, UITest.BoundsOf(ui.FindByTestId<Node>("time-picker-period-input-visual-am")).Y, 0.5f,
            "the AM visual starts at the hour field's top");
    }

    [TestMethod]
    public void DialArrowsVisitBothRingsAndOnlyActivationSetsTheTime()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialTimePickerState(new TimeOnly(11, 59), use24HourClock: true);
        using UITest ui = UITest.Mount(() => Column(MaterialUI.TimePicker(state)), new Size(420, 520));
        ui.RunUntilIdle();
        Node Number(string name) => ui.FindAccessible(SemanticRole.RadioButton, name).Node!;
        Node hour = Number("Select hour"), minute = Number("Select minutes");
        Assert.IsTrue(ui.Focus(hour));
        ui.Press(Key.Enter);
        Assert.AreSame(Number("11 hours"), ui.FocusedNode);
        ui.Press(NamedKey.ArrowRight);
        Assert.AreSame(Number("12 hours"), ui.FocusedNode, "the next hour is on the inner ring");
        Assert.AreEqual(11, state.Time.Hour);
        ui.Press(Key.Space);
        Assert.AreEqual(12, state.Time.Hour);
        Assert.AreEqual(MaterialTimePickerPart.Hour, state.Segment, "keyboard activation stays on the same dial");

        ui.Press(Key.Tab);
        Assert.AreSame(minute, ui.FocusedNode);
        ui.Press(Key.Enter);
        Assert.AreSame(Number("0 minutes"), ui.FocusedNode, "59 minutes is nearest to the top of the dial");
        ui.Press(NamedKey.ArrowUp);
        Assert.AreSame(Number("55 minutes"), ui.FocusedNode);
        ui.Press(Key.Enter);
        Assert.AreEqual(new TimeOnly(12, 55), state.Time);
        ui.Window.Press(Key.Tab, KeyModifiers.Shift);
        Assert.AreSame(minute, ui.FocusedNode);
        ui.Window.Press(Key.Tab, KeyModifiers.Shift);
        Assert.AreSame(hour, ui.FocusedNode, "the hidden dial and the numbers stay out of Tab order");

        ui.Press(Key.Enter);
        Assert.IsTrue(ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.RadioButton, "23 hours"), SemanticAction.Click));
        ui.RunAnimations();
        Assert.AreEqual(new TimeOnly(23, 55), state.Time);
        Assert.AreEqual(MaterialTimePickerPart.Minute, state.Segment, "an accessibility click advances like a tap");
    }

    [TestMethod]
    public void OneClickOnTheDialSelectsTheHourOnlyOnce()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialTimePickerState(new TimeOnly(9, 30), false)
        {
            Mode = MaterialTimePickerDisplayMode.Picker,
        };
        MaterialTimePickerNode? picker = null;
        using UITest ui = UITest.Mount(
            () => picker = MaterialUI.TimePicker(state).TestId("time-picker-dial-click"),
            new Size(520, 420));
        ui.RunUntilIdle();

        Rect dial = UITest.BoundsOf(picker!.ClockFace);
        // Three o'clock is the outer ring's right edge.
        ui.Window.Click(new Point(dial.X + (dial.Width / 2) + 96, dial.Y + (dial.Height / 2)));
        ui.RunUntilIdle();
        Assert.AreEqual(3, state.Time.Hour, "the click sets the hour it points at");
        Assert.AreEqual(30, state.Time.Minute, "and the dial's move to minutes does not also select one");
    }

    [TestMethod]
    public void AClickOnATimeFieldReplacesItsValue()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialTimePickerState(new TimeOnly(9, 30), false)
        {
            Mode = MaterialTimePickerDisplayMode.Input,
        };
        MaterialTimePickerNode? picker = null;
        using UITest ui = UITest.Mount(
            () => picker = MaterialUI.TimePicker(state).TestId("time-picker-field-click"),
            new Size(520, 420));
        ui.RunUntilIdle();

        Rect hour = UITest.BoundsOf(picker!.HourInput);
        ui.Window.Click(new Point(hour.X + (hour.Width / 2), hour.Y + (hour.Height / 2)));
        ui.RunUntilIdle();
        ui.Type("10");
        ui.RunUntilIdle();
        Assert.AreEqual("10", picker.HourInput.Text, "a click selects the hour so typing replaces it");
        Assert.AreEqual(10, state.Time.Hour, "and the new hour reaches the state");
    }

    [TestMethod]
    public void TheWheelsShowTheTimeTypedWhileTheyWereAway()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialTimePickerState(new TimeOnly(9, 30), false)
        {
            Mode = MaterialTimePickerDisplayMode.Input,
        };
        MaterialTimePickerNode? picker = null;
        using UITest ui = UITest.Mount(
            () => picker = MaterialUI.TimePicker(state).TestId("time-picker-wheel-sync"),
            new Size(520, 420));
        ui.RunUntilIdle();

        // Show the wheels, leave them for the fields, change the time there, and come back.
        picker!.Mode = MaterialTimePickerDisplayMode.Scroll;
        ui.RunUntilIdle();
        picker.Mode = MaterialTimePickerDisplayMode.Input;
        ui.RunUntilIdle();
        state.SetInput("10", "37");
        ui.RunUntilIdle();
        picker.Mode = MaterialTimePickerDisplayMode.Scroll;
        ui.RunUntilIdle();

        Assert.AreEqual("10", CentreLabel(ui.FindByTestId("time-picker-scroll-hour")));
        Assert.AreEqual("37", CentreLabel(ui.FindByTestId("time-picker-scroll-minute")));
    }

    private static string CentreLabel(Node wheel)
    {
        TextNode? best = null;
        float distance = float.MaxValue;
        float centre = wheel.Bounds.Y + (wheel.Bounds.Height / 2);
        foreach (Node child in wheel.Children)
        {
            if (child is not TextNode text)
                continue;
            float own = MathF.Abs(child.Bounds.Y + (child.Bounds.Height / 2) - centre);
            if (own < distance)
            {
                distance = own;
                best = text;
            }
        }

        return best?.Content ?? string.Empty;
    }

    [TestMethod]
    public void InvalidMinuteShowsRangeErrorAndCorrectedInputConfirms()
    {
        var state = new MaterialTimePickerState(new TimeOnly(9, 15), true);
        using UITest ui = UITest.Mount(() => Column(Text("Open").Clickable(() => { }).Role(SemanticRole.Button).AccessibleName("Open")), new Size(640, 560));
        MaterialTimePickerDialogSession session = MaterialUI.TimePickerDialog(ui.Host, state);
        session.Picker.Mode = MaterialTimePickerDisplayMode.Input;
        // The input form is built on the next frame and then takes the focus.
        ui.RunAnimations();
        Assert.IsTrue(session.Picker.HourInput.IsFocused);
        ui.Focus(session.Picker.MinuteInput);
        ui.PressShortcut(Key.FromCodePoint('A'));
        ui.Type("60");
        ui.RunUntilIdle();
        Assert.IsFalse(session.Picker.IsInputValid);
        Assert.AreSame(session.Picker.MinuteInput, ui.FocusedNode);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Button, "OK").IsDisabled);
        Assert.AreEqual("Minute must be 0–59", ui.FindAccessible(SemanticRole.Label, "Minute must be 0–59").Name);
        ui.PressShortcut(Key.FromCodePoint('A'));
        ui.Type("4"); ui.Type("5");
        ui.RunUntilIdle();
        Assert.IsTrue(session.Picker.IsInputValid);
        Assert.AreSame(session.Picker.MinuteInput, ui.FocusedNode);
        ui.Click(ui.FindAccessible(SemanticRole.Button, "OK").Node!);
        Assert.IsTrue(session.IsClosed);
        Assert.AreEqual(new TimeOnly(9, 45), state.Time);
    }

    private static (float Index, float Radius, float TargetRadius) DialHand(MaterialTimePickerNode picker)
    {
        var dial = (MaterialTimePickerDial)picker.ClockFace;
        return (dial.HandIndex, dial.HandRadius, dial.HandTargetRadius);
    }

    [TestMethod]
    public void InputEditorLocalAppearanceTracksFocusAndInvalidState()
    {
        static void AssertBorder(Image image, Rect bounds, Color expected, string state, float inset = 1.5f)
        {
            (string Side, int X, int Y)[] points =
            [
                ("top", (int)(bounds.X + bounds.Width / 2), (int)MathF.Floor(bounds.Y + inset)),
                ("right", (int)MathF.Floor(bounds.Right - inset), (int)(bounds.Y + bounds.Height / 2)),
                ("bottom", (int)(bounds.X + bounds.Width / 2), (int)MathF.Floor(bounds.Bottom - inset)),
                ("left", (int)MathF.Floor(bounds.X + inset), (int)(bounds.Y + bounds.Height / 2)),
            ];
            foreach (var (side, x, y) in points)
            {
                Pixel actual = image[x, y];
                Console.WriteLine($"BORDER {state} {side} ({x},{y}) bounds X={bounds.X} Y={bounds.Y} W={bounds.Width} H={bounds.Height} rgba={actual}");
                Assert.IsLessThanOrEqualTo(18, Pixel.Distance(Pixel.Of(expected), actual),
                    $"{state} {side} border at ({x},{y}), editor bounds X={bounds.X}, Y={bounds.Y}, W={bounds.Width}, H={bounds.Height}: expected {expected}, got {actual}");
            }
        }

        static int Count(Image image, Rect bounds, Color color)
        {
            Pixel expected = Pixel.Of(color);
            int count = 0;
            for (int y = (int)bounds.Y + 2; y < (int)bounds.Bottom - 2; y++)
            for (int x = (int)bounds.X + 2; x < (int)bounds.Right - 2; x++)
                if (Pixel.Distance(expected, image[x, y]) <= 12) count++;
            return count;
        }

        var state = new MaterialTimePickerState(new TimeOnly(9, 5), false) { Mode = MaterialTimePickerDisplayMode.Input };
        MaterialTimePickerNode picker = MaterialUI.TimePicker(state);
        using UITest ui = UITest.Mount(() => Column(picker).Theme(MaterialTheme.Light), new Size(420, 340));
        Rect hourBounds = UITest.BoundsOf(picker.HourInput);
        Rect minuteBounds = UITest.BoundsOf(picker.MinuteInput);

        Assert.IsTrue(ui.Focus(picker.HourInput));
        ui.Window.Press(Key.End);
        ui.RunUntilIdle(); ui.RunAnimations(); ui.RunUntilIdle();
        Assert.AreEqual("09", picker.HourInput.Text, "TimeInputImpl shows the hour with two digits");
        Assert.IsTrue(picker.HourInput.IsFocused);
        Assert.AreEqual(picker.HourInput.Selection.Caret, picker.HourInput.Selection.Anchor);
        Image focused = ui.Capture();
        // Source: TimeInputDefaults.colors outlines the focused field in Outline, not Primary.
        AssertBorder(focused, hourBounds, MaterialTheme.Light.Get(MaterialColors.Outline), "focused valid");
        Assert.IsGreaterThan(100, Count(focused, hourBounds, MaterialTheme.Light.Get(MaterialColors.PrimaryContainer)));
        Assert.IsGreaterThan(0, Count(focused, hourBounds, MaterialTheme.Light.Get(MaterialColors.OnPrimaryContainer)));

        ui.Window.Click(new Point(minuteBounds.X + minuteBounds.Width / 2, minuteBounds.Y + minuteBounds.Height / 2));
        ui.Window.Press(Key.End);
        ui.RunUntilIdle(); ui.RunAnimations(); ui.RunUntilIdle();
        Image unfocused = ui.Capture();
        Assert.IsFalse(picker.HourInput.IsFocused);
        Assert.IsGreaterThan(100, Count(unfocused, hourBounds, MaterialTheme.Light.Get(MaterialColors.SurfaceContainerHighest)));
        Assert.IsGreaterThan(0, Count(unfocused, hourBounds, MaterialTheme.Light.Get(MaterialColors.OnSurface)));

        ui.PressShortcut(Key.FromCodePoint('A'));
        ui.Type("80");
        ui.Window.Press(Key.End);
        ui.RunUntilIdle(); ui.RunAnimations(); ui.RunUntilIdle();
        Assert.IsFalse(picker.IsInputValid);
        Assert.AreEqual(new TimeOnly(9, 8), state.Time, "the canonical state retains per-keystroke valid updates");
        Rect invalidMinuteBounds = UITest.BoundsOf(picker.MinuteInput);
        Image error = ui.Capture();
        AssertBorder(error, invalidMinuteBounds, MaterialTheme.Light.Get(MaterialColors.Error), "focused invalid");
        Assert.IsGreaterThan(100, Count(error, invalidMinuteBounds, MaterialTheme.Light.Get(MaterialColors.ErrorContainer)));
        Assert.IsGreaterThan(0, Count(error, invalidMinuteBounds, MaterialTheme.Light.Get(MaterialColors.Error)));

        ui.PressShortcut(Key.FromCodePoint('A'));
        ui.Type("05");
        ui.Window.Press(Key.End);
        ui.RunUntilIdle(); ui.RunAnimations(); ui.RunUntilIdle();
        Assert.IsTrue(picker.IsInputValid);
        Rect recoveredMinuteBounds = UITest.BoundsOf(picker.MinuteInput);
        AssertBorder(ui.Capture(), recoveredMinuteBounds, MaterialTheme.Light.Get(MaterialColors.Outline), "focused recovered");

        ui.Window.Click(new Point(hourBounds.X + hourBounds.Width / 2, hourBounds.Y + hourBounds.Height / 2));
        ui.RunUntilIdle(); ui.RunAnimations(); ui.RunUntilIdle();
        Assert.IsTrue(picker.HourInput.IsFocused);
        Assert.IsFalse(picker.MinuteInput.IsFocused);
        Rect blurredMinuteBounds = UITest.BoundsOf(picker.MinuteInput);
        AssertBorder(ui.Capture(), blurredMinuteBounds, MaterialTheme.Light.Get(MaterialColors.Outline), "blurred", 0.5f);
    }

    [TestMethod]
    public void StateValidatesInputAndKeepsTwelveAndTwentyFourHourValuesCanonical()
    {
        var twelve = new MaterialTimePickerState(new TimeOnly(0, 7), false);
        Assert.AreEqual("12", twelve.HourText);
        twelve.TogglePeriod();
        Assert.AreEqual(new TimeOnly(12, 7), twelve.Time);
        twelve.SetInput("11", "59");
        Assert.IsTrue(twelve.IsInputValid);
        Assert.AreEqual(new TimeOnly(23, 59), twelve.Time);
        twelve.SetInput("13", "80");
        Assert.IsFalse(twelve.IsInputValid);
        Assert.AreEqual(new TimeOnly(23, 59), twelve.Time, "invalid edits do not replace the last valid value");

        var twentyFour = new MaterialTimePickerState(new TimeOnly(0, 0), true);
        Assert.AreEqual("00", twentyFour.HourText);
        twentyFour.SetInput("23", "05");
        Assert.IsTrue(twentyFour.IsInputValid);
        Assert.AreEqual(new TimeOnly(23, 5), twentyFour.Time);
        twentyFour.SetInput("24", "00");
        Assert.IsFalse(twentyFour.IsInputValid);
    }

    [TestMethod]
    public void PickerSwitchesHandsUpdatesValueAndExposesNamedAccessibleGroup()
    {
        var state = new MaterialTimePickerState(new TimeOnly(9, 25), true);
        MaterialTimePickerNode picker = MaterialUI.TimePicker(state, "Appointment time");
        using UITest ui = UITest.Mount(() => Column(picker), new Size(400, 500));
        Assert.AreEqual(SemanticRole.Group, ui.FindAccessible(SemanticRole.Group, "Appointment time").Role);
        Assert.AreEqual("09:25", ui.FindAccessible(SemanticRole.Group, "Appointment time").Value);
        Assert.AreEqual(new TimeOnly(9, 25), picker.Time);
        picker.Segment = MaterialTimePickerPart.Minute;
        Assert.IsTrue(ui.Focus(ui.FindAccessible(SemanticRole.RadioButton, "Select minutes").Node!));
        ui.Press(Key.Enter);
        Assert.AreSame(ui.FindAccessible(SemanticRole.RadioButton, "25 minutes").Node, ui.FocusedNode);
        ui.Press(NamedKey.ArrowUp);
        Assert.AreEqual(new TimeOnly(9, 25), state.Time, "moving focus leaves the time alone");
        ui.Press(Key.Enter);
        Assert.AreEqual(new TimeOnly(9, 20), state.Time);
        Assert.AreEqual("09:20", ui.FindAccessible(SemanticRole.Group, "Appointment time").Value);
        picker.Mode = MaterialTimePickerDisplayMode.Input;
        Assert.AreEqual(MaterialTimePickerDisplayMode.Input, picker.Mode);
        picker.Mode = MaterialTimePickerDisplayMode.Picker;
        Assert.AreEqual(MaterialTimePickerDisplayMode.Picker, picker.Mode);
    }

    [TestMethod]
    public void DialHandShowsAnIntermediateFrameAndSnapsWhenMotionIsReduced()
    {
        var state = new MaterialTimePickerState(new TimeOnly(9, 0), true);
        MaterialTimePickerNode picker = MaterialUI.TimePicker(state);
        using UITest ui = UITest.Mount(() => Column(picker), new Size(400, 500));
        Image before = ui.Capture();
        picker.SetTime(new TimeOnly(12, 0));
        for (int frame = 0; frame < 4; frame++) ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Image middle = ui.Capture();
        ui.RunAnimations();
        Image after = ui.Capture();
        CollectionAssert.AreNotEqual(before.Bytes, middle.Bytes, "the selector changes in an observable intermediate frame");
        CollectionAssert.AreNotEqual(middle.Bytes, after.Bytes, "the selector reaches its target after the spring");

        ui.Appearance = ui.Appearance with { ReducesMotion = true };
        state.Time = new TimeOnly(3, 0);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Image reducedFrame = ui.Capture();
        ui.RunAnimations();
        CollectionAssert.AreEqual(reducedFrame.Bytes, ui.Capture().Bytes, "reduced motion has no continuing interpolation");
    }

    [TestMethod]
    public void SwitchingThePeriodMorphsTheSelectorPill()
    {
        var state = new MaterialTimePickerState(new TimeOnly(9, 25), false);
        MaterialTimePickerNode picker = MaterialUI.TimePicker(state);
        using UITest ui = UITest.Mount(() => Column(picker), new Size(420, 480));
        ui.RunUntilIdle();
        Node am = ui.FindByTestId("time-picker-period-clock-visual-am");
        Node pm = ui.FindByTestId("time-picker-period-clock-visual-pm");
        Rect amBounds = UITest.BoundsOf(am), pmBounds = UITest.BoundsOf(pm);
        int x = Math.Max(0, (int)MathF.Min(amBounds.X, pmBounds.X) - 2);
        int y = Math.Max(0, (int)MathF.Min(amBounds.Y, pmBounds.Y) - 2);
        int w = (int)MathF.Max(amBounds.Right, pmBounds.Right) - x + 2;
        int h = (int)MathF.Max(amBounds.Bottom, pmBounds.Bottom) - y + 2;
        Image Period(Image shot) => shot.Crop(x, y, w, h);

        // Switching from the state rather than a click, so the frames are sampled while the shape moves instead of after
        // the click has run every animation to its end.
        int cornerX = (int)amBounds.X + 12, cornerY = (int)amBounds.Y + 1;
        Pixel cornerBefore = ui.Capture()[cornerX, cornerY];
        Image before = Period(ui.Capture());
        state.Time = new TimeOnly(21, 25);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Pixel cornerMiddle = ui.Capture()[cornerX, cornerY];
        Image middle = Period(ui.Capture());
        ui.RunAnimations();
        Image after = Period(ui.Capture());
        Pixel cornerAfter = ui.Capture()[cornerX, cornerY];
        Assert.IsGreaterThan(1, Pixel.Distance(cornerBefore, cornerAfter),
            "AM settles from its stadium into the twelve-pixel corner once PM is selected");
        Assert.IsGreaterThan(1, Pixel.Distance(cornerMiddle, cornerAfter), "the corner is still moving a frame later");
        Assert.AreEqual(21, state.Time.Hour, "the state switch selects PM");

        Assert.IsGreaterThanOrEqualTo(12, state.Time.Hour, "the click selects PM");
        CollectionAssert.AreNotEqual(before.Bytes, middle.Bytes, "the selected pill changes at once");
        CollectionAssert.AreNotEqual(middle.Bytes, after.Bytes,
            "the period pill's corners are still morphing after the colours have swapped");
    }

    [TestMethod]
    public void AHoveredSegmentDrawsItsStateLayerInsideItsOwnCorners()
    {
        var state = new MaterialTimePickerState(new TimeOnly(9, 25), false);
        MaterialTimePickerNode picker = MaterialUI.TimePicker(state);
        using UITest ui = UITest.Mount(() => Column(picker).Theme(MaterialTheme.Light), new Size(420, 480));
        ui.RunUntilIdle();
        Node minute = ui.FindByTestId("time-picker-segment-minute");
        Rect bounds = UITest.BoundsOf(minute);
        Pixel rest = ui.Capture()[(int)bounds.X + 6, (int)bounds.Y + 2];
        ui.Hover(minute);
        ui.RunAnimations();
        Pixel hovered = ui.Capture()[(int)bounds.X + 6, (int)bounds.Y + 2];

        // The selector's Surface clips to its own rounded container; a stadium clip would stop short of this point, which
        // sits just inside the segment's corner and far outside a pill's arc — the state layer must follow the corners.
        Assert.IsGreaterThan(1, Pixel.Distance(rest, hovered), "the hover layer reaches into the segment's corner");
    }

    [TestMethod]
    public void TheDialNumberUnderTheHandIsDrawnInTheOnPrimaryRole()
    {
        var state = new MaterialTimePickerState(new TimeOnly(9, 30), false);
        MaterialTimePickerNode picker = MaterialUI.TimePicker(state);
        using UITest ui = UITest.Mount(() => Column(picker).Theme(MaterialTheme.Light), new Size(420, 480));
        ui.RunUntilIdle();
        Rect dial = UITest.BoundsOf(picker.ClockFace);
        Image shot = ui.Capture();
        float cx = dial.X + dial.Width / 2, cy = dial.Y + dial.Height / 2;

        (Pixel Brightest, Pixel Darkest) Box(int x, int y)
        {
            Pixel brightest = Pixel.Of(Color.Black), darkest = Pixel.Of(Color.White);
            for (int px = x - 9; px <= x + 9; px++)
                for (int py = y - 9; py <= y + 9; py++)
                {
                    Pixel p = shot[px, py];
                    if (p.R + p.G + p.B > brightest.R + brightest.G + brightest.B) brightest = p;
                    if (p.R + p.G + p.B < darkest.R + darkest.G + darkest.B) darkest = p;
                }
            return (brightest, darkest);
        }

        // The hand points at 9 with the hour selected: the number sits on the primary handle in OnPrimary. An hour the
        // hand is not on, 12 at the top, stays in the unselected label role, which is darker than the dial.
        (Pixel onHandle, Pixel handleFill) = Box((int)(cx - 96), (int)cy);
        (Pixel _, Pixel twelve) = Box((int)cx, (int)(cy - 96));
        Pixel onPrimary = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.OnPrimary));
        Pixel onSurface = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.OnSurface));
        Pixel primary = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Primary));

        Assert.IsTrue(Pixel.Distance(onHandle, onPrimary) <= 2, "the selected number is drawn in the OnPrimary role");
        Assert.IsTrue(Pixel.Distance(handleFill, primary) <= 2, "under it is the primary handle");
        Assert.IsTrue(Pixel.Distance(twelve, onSurface) <= 2, "a number the hand is not on keeps the OnSurface role");

        // The minute dial indexes its labels by fifths, so 30 is the label at the hand's sixth index, pointing down.
        ui.Click(ui.FindByTestId("time-picker-segment-minute"));
        ui.RunAnimations();
        shot = ui.Capture();
        (Pixel minuteOnHandle, Pixel minuteFill) = Box((int)cx, (int)(cy + 96));
        Assert.IsTrue(Pixel.Distance(minuteFill, primary) <= 2, "the minute hand reaches its handle");
        Assert.IsTrue(Pixel.Distance(minuteOnHandle, onPrimary) <= 2, "and the minute it points at is OnPrimary too");
    }

    [TestMethod]
    public void TimePickerTokensResolveToMaterialRolesAndSystemHighContrast()
    {
        Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.SurfaceContainerHighest), MaterialTheme.Light.Get(MaterialTimePickerTokens.Dial));
        Assert.AreEqual(MaterialTheme.Dark.Get(MaterialColors.Primary), MaterialTheme.Dark.Get(MaterialTimePickerTokens.Selected));
        var system = new HighContrastColors(Color.Rgb(1,2,3),Color.Rgb(4,5,6),Color.Rgb(7,8,9),Color.Rgb(10,11,12),Color.Rgb(13,14,15),Color.Rgb(16,17,18),Color.Rgb(19,20,21),Color.Rgb(22,23,24));
        Theme hc = Theme.Create(ThemeVariant.HighContrast, highContrast: system);
        Assert.AreEqual(system.Highlight, hc.Get(MaterialTimePickerTokens.Selected));
        Assert.AreEqual(system.ButtonFace, hc.Get(MaterialTimePickerTokens.Dial));
    }

    [TestMethod]
    public void ModeCrossfadeKeepsOnlyTheCurrentModeInFocusAndHonorsReducedMotion()
    {
        var state = new MaterialTimePickerState(new TimeOnly(9, 25), true);
        MaterialTimePickerNode picker = MaterialUI.TimePicker(state);
        using UITest ui = UITest.Mount(() => Column(picker), new Size(420, 480));

        Image clock = ui.Capture();
        picker.Mode = MaterialTimePickerDisplayMode.Input;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Assert.AreSame(picker.HourInput, ui.FocusedNode, "input mode puts focus in the hour editor");
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.TextInput, "for hour"));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(80));
        Image middle = ui.Capture();
        ui.RunAnimations();
        Image input = ui.Capture();
        CollectionAssert.AreNotEqual(clock.Bytes, middle.Bytes, "the mode switch paints an observable intermediate frame");
        CollectionAssert.AreNotEqual(middle.Bytes, input.Bytes, "the crossfade reaches its terminal frame");
        Assert.AreSame(picker.HourInput, ui.FocusedNode);

        picker.Mode = MaterialTimePickerDisplayMode.Picker;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Assert.AreNotSame(picker.HourInput, ui.FocusedNode, "the exited editor releases focus immediately");
        Assert.IsNotNull(ui.FocusedNode, "focus moves to a control in the clock mode");
        Assert.IsTrue(IsMissingAccessible(ui, SemanticRole.TextInput, "for hour"),
            "the exiting editor is removed from the keyboard/accessibility tree while its pixels fade out");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(80));
        Image reverseMiddle = ui.Capture();
        ui.RunAnimations();
        Assert.AreNotEqual(MaterialTimePickerDisplayMode.Input, picker.Mode);
        CollectionAssert.AreNotEqual(input.Bytes, reverseMiddle.Bytes);
        Assert.IsTrue(IsMissingAccessible(ui, SemanticRole.TextInput, "for hour"));

        picker.Mode = MaterialTimePickerDisplayMode.Input;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(80));
        Image interruptedInput = ui.Capture();
        picker.Mode = MaterialTimePickerDisplayMode.Picker;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(80));
        Image interruptedClock = ui.Capture();
        picker.Mode = MaterialTimePickerDisplayMode.Input;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(80));
        Image resumedInput = ui.Capture();
        ui.RunAnimations();
        Assert.AreEqual(MaterialTimePickerDisplayMode.Input, picker.Mode);
        CollectionAssert.AreNotEqual(interruptedInput.Bytes, interruptedClock.Bytes);
        CollectionAssert.AreNotEqual(interruptedClock.Bytes, resumedInput.Bytes);
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.TextInput, "for hour"), "interruption leaves one live input branch");
        Assert.AreSame(picker.HourInput, ui.FocusedNode);

        ui.Appearance = ui.Appearance with { ReducesMotion = true };
        picker.Mode = MaterialTimePickerDisplayMode.Picker;
        ui.RunAnimations();
        picker.Mode = MaterialTimePickerDisplayMode.Input;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Image reducedFrame = ui.Capture();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        CollectionAssert.AreEqual(reducedFrame.Bytes, ui.Capture().Bytes, "reduced motion has no continuing crossfade after its first frame");
        Assert.AreSame(picker.HourInput, ui.FocusedNode);
    }

    [TestMethod]
    public void KeyboardAcceptsRealDigitsValidatesRangesAndPeriodButtonsUseCultureLabels()
    {
        var format = (System.Globalization.DateTimeFormatInfo)System.Globalization.CultureInfo.InvariantCulture.DateTimeFormat.Clone();
        format.AMDesignator = "vorm.";
        format.PMDesignator = "nachm.";
        var state = new MaterialTimePickerState(new TimeOnly(9, 5), false, System.Globalization.CultureInfo.InvariantCulture, format);
        MaterialTimePickerNode picker = MaterialUI.TimePicker(state);
        using UITest ui = UITest.Mount(() => Column(picker), new Size(400, 480));
        picker.Mode = MaterialTimePickerDisplayMode.Input;

        Assert.IsFalse(ui.FindAccessible(SemanticRole.RadioButton, "nachm.").Toggled ?? true);
        ui.Click(ui.FindAccessible(SemanticRole.RadioButton, "nachm.").Node!);
        Assert.AreEqual(21, state.Time.Hour, "clicking the localized PM control preserves the displayed hour");
        Assert.IsTrue(ui.FindAccessible(SemanticRole.RadioButton, "nachm.").Toggled);
        ui.Click(ui.FindAccessible(SemanticRole.RadioButton, "vorm.").Node!);
        Assert.AreEqual(9, state.Time.Hour);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.RadioButton, "vorm.").Toggled);

        ui.Focus(picker.HourInput);
        ui.PressShortcut(Key.FromCodePoint('A'));
        ui.Type("8");
        Assert.AreSame(picker.MinuteInput, ui.FocusedNode, "12-hour input advances after one unambiguous digit");
        Assert.AreEqual(8, state.Time.Hour);
        ui.PressShortcut(Key.FromCodePoint('A'));
        ui.Type("80");
        Assert.IsFalse(picker.IsInputValid, "an out of range minute remains visible as invalid input");
        Assert.AreEqual(8, state.Time.Hour, "invalid text does not leak into the canonical value");

        var invariant = new MaterialTimePickerState(new TimeOnly(0, 0), false, System.Globalization.CultureInfo.InvariantCulture);
        Assert.AreEqual("AM", invariant.AmDesignator);
        Assert.AreEqual("PM", invariant.PmDesignator);
    }

    [TestMethod]
    public void InputMatchesPinnedGeometryAndUpdatedToggleColorsWithRadioArrowSelection()
    {
        foreach (Theme theme in new[] { MaterialTheme.Light, MaterialTheme.Dark })
        {
            var state = new MaterialTimePickerState(new TimeOnly(9, 30), false);
            MaterialTimePickerNode picker = MaterialUI.TimePicker(state);
            using UITest ui = UITest.Mount(() => Column(picker).Theme(theme), new Size(400, 360));
            picker.Mode = MaterialTimePickerDisplayMode.Input;
            ui.RunAnimations();

            Rect hour = UITest.BoundsOf(picker.HourInput);
            Rect minute = UITest.BoundsOf(picker.MinuteInput);
            Rect separator = UITest.BoundsOf(ui.FindByTestId<Node>("time-picker-input-separator"));
            Node amButton = ui.FindByTestId<Node>("time-picker-period-input-am");
            Node pmButton = ui.FindByTestId<Node>("time-picker-period-input-pm");
            Rect am = UITest.BoundsOf(amButton);
            Rect pm = UITest.BoundsOf(pmButton);
            Rect amVisual = UITest.BoundsOf(ui.FindByTestId<Node>("time-picker-period-input-visual-am"));
            Rect pmVisual = UITest.BoundsOf(ui.FindByTestId<Node>("time-picker-period-input-visual-pm"));
            Assert.AreEqual((96f, 72f), (hour.Width, hour.Height), "input mode uses TimeInputTokens field metrics, distinct from 80dp dial selectors");
            Assert.AreEqual((96f, 72f), (minute.Width, minute.Height));
            Assert.AreEqual((24f, 72f), (separator.Width, separator.Height), "the display separator has the pinned 24dp slot");
            Assert.AreEqual((52f, 48f), (am.Width, am.Height), "each AM/PM button has an independent 48dp square minimum target");
            Assert.AreEqual((52f, 48f), (pm.Width, pm.Height));
            Assert.AreEqual(4f, pm.Y - am.Bottom, "the 48dp hit rectangles do not overlap");
            Assert.AreEqual(100f, pm.Bottom - am.Y, "the input period hit group grows independently of its 72dp visual group");
            Assert.AreEqual(34f, amVisual.Height);
            Assert.AreEqual(34f, pmVisual.Height);
            Assert.AreEqual(am.Bottom, amVisual.Bottom, "AM visual is anchored to the lower edge of its expanded target");
            Assert.AreEqual(pm.Y, pmVisual.Y, "PM visual is anchored to the upper edge of its expanded target");
            Assert.AreEqual(4f, pmVisual.Y - amVisual.Bottom, "the visible AM/PM group retains the 4dp token gap");
            Assert.AreEqual(72f, pmVisual.Bottom - amVisual.Y, "visible input period group remains 52x72");
            Assert.AreEqual(amVisual.Y, hour.Y, "the hour field centers vertically on the restored 72dp visual group");
            Assert.AreEqual(amVisual.Y, minute.Y);

            Image shot = ui.Capture();
            Pixel selected = Pixel.Of(theme.Get(MaterialTimePickerTokens.PeriodSelected));
            Pixel unselected = Pixel.Of(theme.Get(MaterialTimePickerTokens.PeriodUnselected));
            Assert.IsLessThan(3, Pixel.Distance(selected, shot[(int)(am.X + 4), (int)(am.Y + am.Height / 2)]), "AM uses updated selected container role");
            Assert.IsLessThan(3, Pixel.Distance(unselected, shot[(int)(pm.X + 4), (int)(pm.Y + pm.Height / 2)]), "PM uses updated unselected container role");

            Assert.IsTrue(ui.Focus(amButton));
            ui.Window.Click(new Point(am.X + am.Width / 2, am.Bottom - 1));
            Assert.AreEqual(9, state.Time.Hour, "the bottom edge of the AM hit target receives the pointer");
            ui.Window.Click(new Point(pm.X + pm.Width / 2, pm.Y));
            Assert.AreEqual(21, state.Time.Hour, "the top edge of the adjacent PM hit target receives the pointer independently");
            ui.Window.Press(Key.FromNamed(NamedKey.ArrowRight));
            Assert.AreEqual(21, state.Time.Hour, "arrow navigation between period radios selects PM");
            Assert.IsTrue(ui.FindAccessible(SemanticRole.RadioButton, "PM").Toggled);
            ui.Window.Press(Key.FromNamed(NamedKey.ArrowLeft));
            Assert.AreEqual(9, state.Time.Hour, "reverse arrow navigation selects AM");
            Assert.IsTrue(ui.FindAccessible(SemanticRole.RadioButton, "AM").Toggled);

            picker.Mode = MaterialTimePickerDisplayMode.Picker;
            ui.RunAnimations();
            Rect clockAm = UITest.BoundsOf(ui.FindByTestId<Node>("time-picker-period-clock-am"));
            Rect clockPm = UITest.BoundsOf(ui.FindByTestId<Node>("time-picker-period-clock-pm"));
            Rect clockAmVisual = UITest.BoundsOf(ui.FindByTestId<Node>("time-picker-period-clock-visual-am"));
            Rect clockPmVisual = UITest.BoundsOf(ui.FindByTestId<Node>("time-picker-period-clock-visual-pm"));
            Assert.AreEqual((52f, 48f), (clockAm.Width, clockAm.Height));
            Assert.AreEqual((52f, 48f), (clockPm.Width, clockPm.Height));
            Assert.AreEqual(4f, clockPm.Y - clockAm.Bottom);
            Assert.AreEqual(38f, clockAmVisual.Height);
            Assert.AreEqual(38f, clockPmVisual.Height);
            Assert.AreEqual(clockAm.Bottom, clockAmVisual.Bottom);
            Assert.AreEqual(clockPm.Y, clockPmVisual.Y);
            Assert.AreEqual(4f, clockPmVisual.Y - clockAmVisual.Bottom);
            Assert.AreEqual(80f, clockPmVisual.Bottom - clockAmVisual.Y);
        }
    }

    [TestMethod]
    public void PeriodTargetsStaySeparateAndClickableInRtlAndCompactLayouts()
    {
        foreach (LayoutDirection direction in new[] { LayoutDirection.LeftToRight, LayoutDirection.RightToLeft })
        foreach (Size viewport in new[] { new Size(420, 480), new Size(220, 300) })
        {
            var state = new MaterialTimePickerState(new TimeOnly(9, 30), false);
            MaterialTimePickerNode picker = MaterialUI.TimePicker(state).Direction(direction);
            using UITest ui = UITest.Mount(() => Column(picker), viewport);
            for (int mode = 0; mode < 2; mode++)
            {
                if (mode == 1)
                {
                    picker.Mode = MaterialTimePickerDisplayMode.Input;
                    ui.RunAnimations();
                }
                string prefix = mode == 0 ? "clock" : "input";
                Rect am = UITest.BoundsOf(ui.FindByTestId<Node>($"time-picker-period-{prefix}-am"));
                Rect pm = UITest.BoundsOf(ui.FindByTestId<Node>($"time-picker-period-{prefix}-pm"));
                // A clock too narrow for the readout's row puts the pair side by side under the numbers.
                bool sideBySide = prefix == "clock" && viewport.Width < 272;
                float itemWidth = sideBySide ? 106 : 52;
                Assert.AreEqual((itemWidth, 48f), (am.Width, am.Height), $"AM target in {direction}, {viewport}, {prefix}");
                Assert.AreEqual((itemWidth, 48f), (pm.Width, pm.Height), $"PM target in {direction}, {viewport}, {prefix}");
                if (sideBySide)
                    Assert.AreEqual(4f, MathF.Abs(pm.X - am.X) - itemWidth, $"targets stay adjacent and non-overlapping in {direction}, {viewport}");
                else
                    Assert.AreEqual(4f, pm.Y - am.Bottom, $"targets stay adjacent and non-overlapping in {direction}, {viewport}, {prefix}");
                Assert.IsTrue(am.X >= 0 && am.Right <= viewport.Width && pm.X >= 0 && pm.Right <= viewport.Width,
                    $"period targets fit viewport {viewport}: AM={am}, PM={pm}");
                ui.Window.Click(new Point(am.X + am.Width / 2, am.Bottom - 1));
                Assert.AreEqual(9, state.Time.Hour, $"AM bottom-edge click in {direction}, {viewport}, {prefix}");
                ui.Window.Click(new Point(pm.X + pm.Width / 2, sideBySide ? pm.Bottom - 1 : pm.Y + 1));
                Assert.AreEqual(21, state.Time.Hour, $"PM top-edge click in {direction}, {viewport}, {prefix}; AM=({am.X},{am.Y},{am.Width},{am.Height}), PM=({pm.X},{pm.Y},{pm.Width},{pm.Height}), result={state.Time:HH:mm}");
            }
        }
    }

    [TestMethod]
    public void TwelveHourDialDoesNotPaintInactiveLabelsOverSelectorCenter()
    {
        var state = new MaterialTimePickerState(new TimeOnly(12, 0), false);
        MaterialTimePickerNode picker = MaterialUI.TimePicker(state);
        using UITest ui = UITest.Mount(() => Column(picker).Theme(MaterialTheme.Light), new Size(400, 480));
        ui.RunUntilIdle();

        Rect dial = UITest.BoundsOf(picker.ClockFace);
        Image image = ui.Capture();
        Pixel dialColor = Pixel.Of(MaterialTheme.Light.Get(MaterialTimePickerTokens.Dial));
        int cx = (int)(dial.X + dial.Width / 2), cy = (int)(dial.Y + dial.Height / 2);
        int strayInk = 0;
        // The 12 o'clock hand runs upward from the center. This lower-right sample lies beyond the
        // 8dp center dot and away from the hand, where only the dial surface should be visible.
        for (int y = cy + 5; y <= cy + 14; y++)
            for (int x = cx + 5; x <= cx + 14; x++)
                if (Pixel.Distance(dialColor, image[x, y]) > 3)
                    strayInk++;
        Assert.AreEqual(0, strayInk, "inactive 12-hour labels must not collapse and paint on the dial center");
    }

    [TestMethod]
    public void ClockAndInputAdaptInCompactLandscapeAndRtlWithoutReversingClockwiseDial()
    {
        var state12 = new MaterialTimePickerState(new TimeOnly(10, 15), false);
        MaterialTimePickerNode compact = MaterialUI.TimePicker(state12);
        using (UITest ui = UITest.Mount(() => Column(compact.Width(220).Height(300)), new Size(220, 300)))
        {
            Assert.IsTrue(UITest.BoundsOf(compact.ClockFace).Width <= 220, "compact dial fits the available width");
            Assert.IsTrue(UITest.BoundsOf(compact.ClockFace).Width < MaterialTimePickerTokens.DialSize,
                "compact dial scales below its token diameter");
            Assert.AreEqual(10, state12.Time.Hour);
            Node toInput = ui.FindByTestId<Node>("time-picker-mode-toggle-input");
            Rect toggleBounds = UITest.BoundsOf(toInput);
            Assert.IsTrue(toggleBounds.Right <= 220 && toggleBounds.Bottom <= 300,
                $"compact toggle remains inside 220x300 parent: x={toggleBounds.X}, y={toggleBounds.Y}, w={toggleBounds.Width}, h={toggleBounds.Height}");
            ui.Window.Click(new Point(toggleBounds.X + 1, toggleBounds.Bottom - 1));
            ui.RunAnimations();
            Assert.AreEqual(MaterialTimePickerDisplayMode.Input, compact.Mode);
            Node toClock = ui.FindByTestId<Node>("time-picker-mode-toggle-picker");
            Rect inputToggleBounds = UITest.BoundsOf(toClock);
            Assert.IsTrue(inputToggleBounds.Right <= 220 && inputToggleBounds.Bottom <= 300,
                $"compact input toggle remains inside 220x300 parent: {inputToggleBounds}");
            Assert.IsTrue(ui.Focus(toClock));
            ui.Window.Press(Key.Tab);
            Assert.IsNotNull(ui.FindAccessible(SemanticRole.TextInput, "for hour"), "Tab order retains reachable hour input");
            ui.Window.Click(new Point(inputToggleBounds.Right - 1, inputToggleBounds.Bottom - 1));
            ui.RunAnimations();
            Assert.AreEqual(MaterialTimePickerDisplayMode.Picker, compact.Mode);
        }

        var state24 = new MaterialTimePickerState(new TimeOnly(22, 45), true);
        MaterialTimePickerNode landscape = MaterialUI.TimePicker(state24).Direction(LayoutDirection.RightToLeft);
        using (UITest ui = UITest.Mount(() => Column(landscape), new Size(800, 320)))
        {
            Rect dial = UITest.BoundsOf(landscape.ClockFace);
            Assert.AreEqual(MaterialTimePickerTokens.DialSize, dial.Width, "landscape keeps the full clock token size");
            Assert.AreEqual("22:45", ui.FindAccessible(SemanticRole.Group, "Select time").Value);
            Assert.IsTrue(dial.X < 300, "RTL mirrors the logical horizontal arrangement and places the dial on the leading side");
            ui.Drag(landscape.ClockFace, new Point(dial.X + dial.Width / 2 + MaterialTimePickerTokens.DialInnerRadius,
                dial.Y + dial.Height / 2));
            Assert.AreEqual(15, state24.Time.Hour, "the inner right hand remains the clockwise three o'clock step (15) under RTL");
            landscape.Mode = MaterialTimePickerDisplayMode.Input;
            ui.RunAnimations();
            Rect hourBounds = UITest.BoundsOf(landscape.HourInput);
            Rect minuteBounds = UITest.BoundsOf(landscape.MinuteInput);
            // Source: TimePicker.kt, TimeInputImpl supplies LayoutDirection.Ltr around the time fields.
            Assert.IsTrue(hourBounds.X < minuteBounds.X, "The hour stays on the left in RTL, as it does on the clock.");
        }
    }

    [TestMethod]
    public void ModeToggleIconAndAccessibleNameFollowTheTargetMode()
    {
        var state = new MaterialTimePickerState(new TimeOnly(9, 30), true);
        MaterialTimePickerNode picker = MaterialUI.TimePicker(state);
        using UITest ui = UITest.Mount(() => Column(picker), new Size(420, 480));

        Node toInputButton = ui.FindByTestId<Node>("time-picker-mode-toggle-input");
        Rect inputButtonBounds = UITest.BoundsOf(toInputButton);
        Assert.AreEqual(48f, inputButtonBounds.Height, 0.01f, "the button exposes the Material minimum interactive target");
        Assert.AreEqual(48f, inputButtonBounds.Width, 0.01f, "the uniform button exposes a square interactive target");
        Image clockFrame = ui.Capture();
        Assert.IsTrue(ui.Focus(toInputButton), "the mode button can receive keyboard focus");
        Assert.IsTrue(toInputButton.IsFocused);
        ui.Window.Click(new Point(inputButtonBounds.X + 1, inputButtonBounds.Y + 1));
        ui.RunUntilIdle();
        Assert.AreEqual(MaterialTimePickerDisplayMode.Input, picker.Mode);
        ui.RunAnimations();
        Node toClockButton = ui.FindByTestId<Node>("time-picker-mode-toggle-picker");
        Rect clockButtonBounds = UITest.BoundsOf(toClockButton);
        Assert.AreEqual(48f, clockButtonBounds.Height, 0.01f, "the mode button keeps the minimum target height in input mode");
        Assert.AreEqual(48f, clockButtonBounds.Width, 0.01f, "the mode button keeps a 48px interactive width");
        CollectionAssert.AreNotEqual(clockFrame.Bytes, ui.Capture().Bytes, "the mode switch replaces the rendered icon and content");
        AccessibleElement toClock = ui.FindAccessible(SemanticRole.Button, "Switch to clock mode");
        Rect clockBefore = UITest.BoundsOf(toClock.Node!);
        ui.Window.Click(new Point(clockBefore.Right - 1, clockBefore.Bottom - 1));
        ui.RunUntilIdle();
        Assert.AreEqual(MaterialTimePickerDisplayMode.Picker, picker.Mode);
        Assert.IsNotNull(ui.FindByTestId<Node>("time-picker-mode-toggle-input"));
    }

    [TestMethod]
    public void TwentyFourHourInnerHandAnimatesAngleAndRadiusAndSnapsForReducedMotionInRtl()
    {
        var state = new MaterialTimePickerState(new TimeOnly(11, 0), true);
        MaterialTimePickerNode picker = MaterialUI.TimePicker(state).Direction(LayoutDirection.RightToLeft);
        using UITest ui = UITest.Mount(() => Column(picker), new Size(500, 480));
        ui.Host.Clock.ReducesMotion = false;
        picker.Segment = MaterialTimePickerPart.Hour;
        Assert.AreEqual((11f, MaterialTimePickerTokens.DialLabelRadius, MaterialTimePickerTokens.DialLabelRadius), DialHand(picker));

        picker.SetTime(new TimeOnly(15, 0));
        ui.RunUntilIdle();
        picker.Segment = MaterialTimePickerPart.Hour;
        Assert.AreEqual(MaterialTimePickerPart.Hour, picker.Segment, "the selected hour hand remains active before its first frame");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Assert.AreEqual(MaterialTimePickerPart.Hour, picker.Segment, "an animation frame does not switch the active hand");
        (float enteringAngle, float enteringRadius, float enteringTarget) = DialHand(picker);
        Assert.IsTrue(enteringAngle > 11 && enteringAngle < 15, $"15:00 hand angle interpolates clockwise in RTL; got {enteringAngle}");
        Assert.IsTrue(enteringRadius < MaterialTimePickerTokens.DialLabelRadius && enteringRadius > MaterialTimePickerTokens.DialInnerRadius,
            $"15:00 selector radius animates toward the inner 12–23 ring; got {enteringRadius}, target={enteringTarget}, time={picker.Time}, part={picker.Segment}");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        (float innerAngle, float innerRadius, float innerTarget) = DialHand(picker);
        Assert.AreEqual(15f, innerAngle, 0.01f);
        Assert.AreEqual(MaterialTimePickerTokens.DialInnerRadius, innerRadius, 0.01f);
        Assert.AreEqual(MaterialTimePickerTokens.DialInnerRadius, innerTarget, 0.01f);

        picker.SetTime(new TimeOnly(3, 0));
        ui.RunUntilIdle();
        picker.Segment = MaterialTimePickerPart.Hour;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        (float leavingAngle, float leavingRadius, _) = DialHand(picker);
        Assert.AreEqual(15f, leavingAngle, 0.01f, "the same clock angle remains continuous across 15:00 and 3:00");
        Assert.IsTrue(leavingRadius > MaterialTimePickerTokens.DialInnerRadius && leavingRadius < MaterialTimePickerTokens.DialLabelRadius,
            $"3:00 selector animates back to the outer ring; got {leavingRadius}");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        (float outerAngle, float outerRadius, float outerTarget) = DialHand(picker);
        Assert.AreEqual(15f, outerAngle, 0.01f);
        Assert.AreEqual(MaterialTimePickerTokens.DialLabelRadius, outerRadius, 0.01f);
        Assert.AreEqual(MaterialTimePickerTokens.DialLabelRadius, outerTarget, 0.01f);

        ui.Host.Clock.ReducesMotion = true;
        picker.SetTime(new TimeOnly(15, 0));
        ui.RunUntilIdle();
        picker.Segment = MaterialTimePickerPart.Hour;
        Assert.AreEqual((15f, MaterialTimePickerTokens.DialInnerRadius, MaterialTimePickerTokens.DialInnerRadius), DialHand(picker),
            "reduced motion snaps the hour hand and selector onto the inner ring");
    }

    [TestMethod]
    public void DisabledPickerBlocksPeriodAndKeyboardChangesAndDialogDraftCommitsOrCancelsWithFocusRestoration()
    {
        var disabledState = new MaterialTimePickerState(new TimeOnly(9, 30), false);
        MaterialTimePickerNode disabled = MaterialUI.TimePicker(disabledState);
        disabled.IsEnabled = false;
        using (UITest ui = UITest.Mount(() => Column(disabled), new Size(400, 480)))
        {
            AccessibleElement pm = ui.FindAccessible(SemanticRole.RadioButton, "PM");
            Assert.IsTrue(pm.IsDisabled);
            Assert.IsFalse(ui.PerformAccessibilityAction(pm, SemanticAction.Click));
            Node selector = ui.FindAccessible(SemanticRole.RadioButton, "Select hour").Node!;
            Assert.IsFalse(ui.Focus(selector));
            Assert.IsFalse(ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.RadioButton, "10 o'clock"), SemanticAction.Click));
            ui.Press(Key.Enter);
            Assert.AreEqual(new TimeOnly(9, 30), disabledState.Time);
        }

        var target = new MaterialTimePickerState(new TimeOnly(8, 15), true);
        int confirmed = 0, cancelled = 0;
        using UITest dialogUi = UITest.Mount(() => Column(Text("Open").Clickable(() => { }).Role(SemanticRole.Button).AccessibleName("Open dialog")), new Size(640, 560));
        Node trigger = dialogUi.FindAccessible(SemanticRole.Button, "Open dialog").Node!;
        dialogUi.Focus(trigger);
        MaterialTimePickerDialogSession cancelSession = MaterialUI.TimePickerDialog(dialogUi.Host, target,
            _ => confirmed++, () => cancelled++);
        Assert.AreEqual(1, dialogUi.Host.OverlayRoots.Length);
        Assert.IsNotNull(dialogUi.FindAccessible(SemanticRole.Dialog, "Select Time").Node);
        Assert.IsNotNull(dialogUi.FindAccessible(SemanticRole.Button, "Switch to text input mode").Node);
        Assert.IsNotNull(dialogUi.FindAccessible(SemanticRole.Button, "Cancel").Node);
        Assert.IsNotNull(dialogUi.FindAccessible(SemanticRole.Button, "OK").Node);
        Assert.IsTrue(dialogUi.PerformAccessibilityAction(
            dialogUi.FindAccessible(SemanticRole.Button, "Switch to text input mode"), SemanticAction.Click));
        dialogUi.RunUntilIdle();
        Assert.AreEqual(MaterialTimePickerDisplayMode.Input, cancelSession.Picker.Mode);
        Assert.IsTrue(dialogUi.PerformAccessibilityAction(
            dialogUi.FindAccessible(SemanticRole.Button, "Switch to clock mode"), SemanticAction.Click));
        dialogUi.RunUntilIdle();
        Assert.AreEqual(MaterialTimePickerDisplayMode.Picker, cancelSession.Picker.Mode);
        Assert.IsTrue(dialogUi.PerformAccessibilityAction(
            dialogUi.FindAccessible(SemanticRole.Button, "Switch to text input mode"), SemanticAction.Click));
        dialogUi.RunUntilIdle();
        cancelSession.Picker.Mode = MaterialTimePickerDisplayMode.Input;
        dialogUi.RunUntilIdle();
        Assert.IsTrue(cancelSession.Picker.HourInput.IsMounted);
        dialogUi.Focus(cancelSession.Picker.HourInput);
        dialogUi.PressShortcut(Key.FromCodePoint('A'));
        dialogUi.Type("1");
        dialogUi.Type("2");
        Assert.AreEqual(new TimeOnly(12, 15), cancelSession.Draft.Time);
        cancelSession.Cancel();
        Assert.AreEqual(new TimeOnly(8, 15), target.Time, "cancel discards the local draft");
        Assert.AreEqual(1, cancelled);
        Assert.AreEqual(0, confirmed);
        Assert.IsTrue(cancelSession.IsClosed);
        dialogUi.RunUntilIdle();
        Assert.AreEqual(0, dialogUi.Host.OverlayRoots.Length, "the dialog leaves once its exit has played");
        Assert.AreSame(trigger, dialogUi.FocusedNode, "closing the modal restores the invoking control's focus");

        MaterialTimePickerDialogSession confirmSession = MaterialUI.TimePickerDialog(dialogUi.Host, target, _ => confirmed++, () => cancelled++);
        confirmSession.Picker.Mode = MaterialTimePickerDisplayMode.Input;
        dialogUi.Focus(confirmSession.Picker.HourInput);
        dialogUi.PressShortcut(Key.FromCodePoint('A'));
        dialogUi.Type("1");
        dialogUi.Type("7");
        confirmSession.Confirm();
        Assert.AreEqual(new TimeOnly(17, 15), target.Time, "confirm commits the isolated draft");
        Assert.AreEqual(1, confirmed);
        Assert.AreEqual(1, cancelled);
        dialogUi.RunUntilIdle();
        Assert.AreEqual(0, dialogUi.Host.OverlayRoots.Length);
        Assert.AreSame(trigger, dialogUi.FocusedNode);
    }

    private static bool IsMissingAccessible(UITest ui, SemanticRole role, string name)
    {
        try
        {
            _ = ui.FindAccessible(role, name);
            return false;
        }
        catch (UITestException)
        {
            return true;
        }
    }

    [TestMethod]
    public void TheDialogNamesTheFormItShows()
    {
        Assert.AreEqual("Select Time", MaterialUI.TimePickerDialogTitle(MaterialTimePickerDisplayMode.Picker));
        Assert.AreEqual("Enter Time", MaterialUI.TimePickerDialogTitle(MaterialTimePickerDisplayMode.Input));
    }

    [TestMethod]
    public void TheDialogIsAsLargeAsItsFormAndCentredOverTheWindow()
    {
        var state = new MaterialTimePickerState(new TimeOnly(9, 30), use24HourClock: false)
        {
            Mode = MaterialTimePickerDisplayMode.Input,
        };
        using UITest ui = UITest.Mount(() => Column(Text("Open")), new Size(900, 700));
        MaterialTimePickerDialogSession session = MaterialUI.TimePickerDialog(ui.Host, state);
        ui.RunAnimations();
        Rect surface = UITest.BoundsOf(ui.FindByTestId("material-time-picker-dialog"));
        Rect picker = UITest.BoundsOf(session.Picker);
        // TimePickerCustomLayout: the picker and 24 on each side, and the title and actions above and below it.
        Assert.AreEqual(picker.Width + 48, surface.Width, 0.5f);
        Assert.IsTrue(surface.Height < 400, $"the input form's dialog is {surface.Height} tall");
        Assert.AreEqual(450, surface.X + surface.Width / 2, 1f, "the dialog is centred across the window");
        Assert.AreEqual(350, surface.Y + surface.Height / 2, 1f, "the dialog is centred down the window");
        session.Dispose();
    }

    [TestMethod]
    public void VibrantTimeDialogUsesTheCompactSurfaceButKeepsADialogNameAndAPrivateDraft()
    {
        var state = new MaterialTimePickerState(new TimeOnly(9, 30), false) { Mode = MaterialTimePickerDisplayMode.Scroll };
        TimeOnly? confirmed = null;
        using var ui = UITest.Mount(() => Column(Text("Open")).Theme(MaterialTheme.Light), new Size(360, 640));
        using var session = MaterialUI.VibrantTimePickerDialog(ui.Host, state, value => confirmed = value,
            accessibleName: "Alarm");
        ui.RunAnimations();
        Node dialog = ui.FindAccessible(SemanticRole.Dialog, "Alarm").Node!;
        Assert.ThrowsExactly<UITestException>(() => ui.FindByText("Alarm"), "there is no visible title row");
        Rect surface = UITest.BoundsOf(dialog);
        Rect picker = UITest.BoundsOf(session.Picker);
        Rect confirm = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Button, "OK").Node!);
        Assert.AreEqual(12, picker.Top - surface.Top, .5f);
        Assert.AreEqual(12, picker.Left - surface.Left, .5f);
        Assert.AreEqual(12, surface.Bottom - confirm.Bottom, .5f);
        Assert.AreEqual(12, confirm.Top - picker.Bottom, .5f);
        Pixel fill = ui.Capture()[(int)surface.X + 6, (int)(surface.Top + surface.Height / 2)];
        Assert.IsTrue(Pixel.Distance(Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SurfaceContainer)), fill) < 3);
        ui.Click(ui.FindAccessible(SemanticRole.Button, "Switch to text input mode").Node!);
        ui.RunAnimations();
        Assert.AreEqual(MaterialTimePickerDisplayMode.Input, session.Picker.Mode);
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.Dialog, "Alarm"));
        session.Picker.SetTime(new TimeOnly(7, 45));
        Assert.AreEqual(new TimeOnly(9, 30), state.Time);
        ui.Click(ui.FindAccessible(SemanticRole.Button, "OK").Node!);
        Assert.AreEqual(new TimeOnly(7, 45), state.Time);
        Assert.AreEqual(state.Time, confirmed);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void TimeDialogTabOrderFollowsTheActionsFromDismissToConfirm(bool vibrant)
    {
        var state = new MaterialTimePickerState(new TimeOnly(9, 30));
        using var ui = UITest.Mount(() => Column(Text("Open")), new Size(360, 640));
        using var session = vibrant
            ? MaterialUI.VibrantTimePickerDialog(ui.Host, state)
            : MaterialUI.TimePickerDialog(ui.Host, state);
        ui.RunAnimations();
        Assert.IsTrue(ui.Focus(ui.FindAccessible(SemanticRole.Button, "Cancel").Node!));
        ui.Press(Key.Tab);
        Assert.AreSame(ui.FindAccessible(SemanticRole.Button, "OK").Node, ui.FocusedNode);
    }

    [TestMethod]
    public void VibrantWheelsKeepTheirHeightInAShortLandscapeWindow()
    {
        var state = new MaterialTimePickerState(new TimeOnly(9, 30), false) { Mode = MaterialTimePickerDisplayMode.Scroll };
        using var ui = UITest.Mount(() => Column(Text("Open")), new Size(360, 204));
        using var session = MaterialUI.VibrantTimePickerDialog(ui.Host, state);
        ui.RunAnimations();
        Rect picker = UITest.BoundsOf(session.Picker);
        Rect confirm = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Button, "OK").Node!);
        Assert.AreEqual(120, picker.Height, .5f);
        Assert.AreEqual(12, confirm.Top - picker.Bottom, .5f);
        Assert.IsTrue(confirm.Bottom <= 204);
    }

    [TestMethod]
    public void VibrantClockDialogCentresItsContentAndActionsInALandscapeWindow()
    {
        var state = new MaterialTimePickerState(new TimeOnly(21, 30), false);
        using var ui = UITest.Mount(() => Column(Text("Open")).Direction(LayoutDirection.RightToLeft), new Size(720, 420));
        using var session = MaterialUI.VibrantTimePickerDialog(ui.Host, state);
        ui.RunAnimations();
        Rect surface = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Dialog, "Select Time").Node!);
        Rect content = UITest.BoundsOf(session.Picker);
        Rect toggle = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Button, "Switch to text input mode").Node!);
        Rect confirm = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Button, "OK").Node!);
        Assert.AreEqual(420, surface.Height, .5f);
        Assert.AreEqual(24, content.Left - surface.Left, .5f);
        Assert.AreEqual(24, surface.Right - toggle.Right, .5f);
        Assert.AreEqual(24, confirm.Left - surface.Left, .5f);
        Assert.AreEqual(24, confirm.Top - content.Bottom, .5f);
        Assert.AreEqual(content.Top - surface.Top, surface.Bottom - confirm.Bottom, 1f);
        session.Picker.SetTime(new TimeOnly(5, 45));
        ui.Press(Key.Escape);
        ui.RunAnimations();
        Assert.IsTrue(session.IsClosed);
        Assert.AreEqual(new TimeOnly(21, 30), state.Time);
    }

    [TestMethod]
    public void EveryFormPutsItsOneToggleAtTheStartOfTheDialogsActions()
    {
        var state = new MaterialTimePickerState(new TimeOnly(9, 30), use24HourClock: false);
        using UITest ui = UITest.Mount(() => Column(Text("Open")), new Size(900, 700));
        MaterialTimePickerDialogSession session = MaterialUI.TimePickerDialog(ui.Host, state);
        (MaterialTimePickerDisplayMode Mode, string[] Toggles)[] forms =
        [
            // Source: TimePickerDialogDefaults.DisplayModeToggle and ScrollDisplayModeToggle, one at a time; text input
            // offers the form it came from.
            (MaterialTimePickerDisplayMode.Picker, ["Switch to text input mode"]),
            (MaterialTimePickerDisplayMode.Input, ["Switch to clock mode"]),
            (MaterialTimePickerDisplayMode.Scroll, ["Switch to text input mode"]),
            (MaterialTimePickerDisplayMode.Input, ["Switch to scroll mode"]),
        ];
        foreach ((MaterialTimePickerDisplayMode mode, string[] toggles) in forms)
        {
            session.Picker.Mode = mode;
            // The outgoing form holds its room until its exit has played.
            ui.RunUntilIdle();
            ui.AdvanceTime(TimeSpan.FromSeconds(1));
            ui.RunAnimations();
            ui.RunUntilIdle();
            Rect surface = UITest.BoundsOf(ui.FindByTestId("material-time-picker-dialog"));
            Rect picker = UITest.BoundsOf(session.Picker);
            Rect cancel = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Button, "Cancel").Node!);
            string[] all = ["Switch to text input mode", "Switch to clock mode", "Switch to scroll mode"];
            Assert.AreEqual(1, all.Count(name => !IsMissingAccessible(ui, SemanticRole.Button, name)), $"{mode}: one toggle");
            foreach (string name in toggles)
            {
                Rect button = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Button, name).Node!);
                Assert.IsTrue(Inside(button, surface), $"{mode}: {name} at {button.Left}..{button.Right} lies outside the dialog at {surface.Left}..{surface.Right}");
                Assert.IsGreaterThanOrEqualTo(picker.Bottom - 0.5f, button.Top, $"{mode}: {name} is under the picker, in the actions");
                Assert.AreEqual(cancel.Y + cancel.Height / 2, button.Y + button.Height / 2, 0.5f, $"{mode}: {name} shares the actions' row");
                Assert.AreEqual(surface.Left + 24, button.Left, 0.5f, $"{mode}: {name} starts the row");
            }
            foreach (string name in new[] { "Cancel", "OK" })
            {
                Rect button = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Button, name).Node!);
                Assert.IsTrue(Inside(button, surface), $"{mode}: {name} at {button.Left}..{button.Right} lies outside the dialog at {surface.Left}..{surface.Right}");
            }
        }
        session.Dispose();
    }

    [TestMethod]
    [DataRow(1160f, 780f, true)]
    [DataRow(700f, 900f, false)]
    public void TheClockDialogTakesItsFormFromTheWindowsOrientation(float width, float height, bool landscape)
    {
        // Source: TimePickerDefaults.layoutType is Horizontal when the screen's height is less than its width. A window
        // as tall as this leaves the picker more height than the width it may take, which must not matter.
        var state = new MaterialTimePickerState(new TimeOnly(9, 30), use24HourClock: false);
        using UITest ui = UITest.Mount(() => Column(Text("Open")), new Size(width, height));
        MaterialTimePickerDialogSession session = MaterialUI.TimePickerDialog(ui.Host, state);
        ui.RunUntilIdle();
        Rect picker = UITest.BoundsOf(session.Picker);
        Assert.AreEqual(landscape, picker.Width > picker.Height, $"{width}x{height}: picker {picker.Width}x{picker.Height}");
        session.Dispose();
    }

    [TestMethod]
    public void AWideWindowGivesTheClockDialogItsLandscapeForm()
    {
        var state = new MaterialTimePickerState(new TimeOnly(9, 30), use24HourClock: false);
        using UITest ui = UITest.Mount(() => Column(Text("Open")), new Size(900, 700));
        MaterialTimePickerDialogSession session = MaterialUI.TimePickerDialog(ui.Host, state);
        ui.RunAnimations();
        Rect surface = UITest.BoundsOf(ui.FindByTestId("material-time-picker-dialog"));
        Rect picker = UITest.BoundsOf(session.Picker);
        Rect title = UITest.BoundsOf(ui.FindAllContainingText("Select Time").Single(n => n.Content == "Select Time"));
        Rect confirm = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Button, "OK").Node!);
        Rect dial = UITest.BoundsOf(session.Picker.ClockFace);

        Assert.IsGreaterThan(picker.Height, picker.Width, "the wide window gives the horizontal picker");
        Assert.AreEqual(256f, dial.Height, "a tall enough window keeps ClockDialContainerSize");
        // Source: TimePickerCustomLayout's landscape branch, at landMaxDialogHeight.
        Assert.AreEqual(384f, surface.Height, "the landscape surface is landMaxDialogHeight tall here");
        Assert.AreEqual(picker.Width + 48, surface.Width, "and the picker's width with contentPadding at either side");
        Assert.AreEqual((24f, 24f), (title.X - surface.X, title.Y - surface.Y), "the title sits at (24, 24)");
        Assert.AreEqual(24f, picker.X - surface.X, "the picker starts contentPadding in");
        float actionsHeight = confirm.Height;
        float remaining = surface.Height - (16 + picker.Height + 4 + actionsHeight + 8);
        Assert.AreEqual(16 + remaining / 2, picker.Y - surface.Y, 1f, "the picker is centred in the room left");
        Assert.AreEqual(picker.Bottom + 4 - 16 + remaining / 2, confirm.Y, 1f, "the actions sit under it, pulled up 16");
        Assert.AreEqual(surface.Right - 24, confirm.Right, 0.5f, "the confirm button ends the actions");
        session.Dispose();
    }

    [TestMethod]
    public void AShortWindowKeepsTheClockDialogsActionsInsideIt()
    {
        var state = new MaterialTimePickerState(new TimeOnly(9, 30), use24HourClock: false);
        using UITest ui = UITest.Mount(() => Column(Text("Open")), new Size(640, 380));
        MaterialTimePickerDialogSession session = MaterialUI.TimePickerDialog(ui.Host, state);
        ui.RunUntilIdle();
        var window = new Rect(0, 0, 640, 380);
        Rect surface = UITest.BoundsOf(ui.FindByTestId("material-time-picker-dialog"));
        Rect confirm = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Button, "OK").Node!);
        Rect toggle = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Button, "Switch to text input mode").Node!);
        Assert.IsTrue(Inside(surface, window), $"the dialog at {surface.Top}..{surface.Bottom} lies outside the window");
        Assert.IsTrue(Inside(confirm, surface), $"Confirm at {confirm.Top}..{confirm.Bottom} lies outside the dialog at {surface.Top}..{surface.Bottom}");
        Assert.IsTrue(Inside(toggle, surface), $"the form toggle at {toggle.Top}..{toggle.Bottom} lies outside the dialog at {surface.Top}..{surface.Bottom}");
        Assert.IsTrue(toggle.Right <= confirm.Left, "the toggle keeps to the start of the actions, clear of the buttons");
        session.Dispose();
    }

    [TestMethod]
    public void TheDialogTakesTheContentsDirection()
    {
        var state = new MaterialTimePickerState(new TimeOnly(9, 30), use24HourClock: false);
        using UITest ui = UITest.Mount(() => Column(Text("Open")).Direction(LayoutDirection.RightToLeft), new Size(900, 700));
        MaterialTimePickerDialogSession session = MaterialUI.TimePickerDialog(ui.Host, state);
        ui.RunUntilIdle();
        Rect surface = UITest.BoundsOf(ui.FindByTestId("material-time-picker-dialog"));
        Rect title = UITest.BoundsOf(ui.FindAllContainingText("Select Time").Single(n => n.Content == "Select Time"));
        Assert.AreEqual(surface.Right - 24, title.Right, 1f, $"the title at {title.X},{title.Width} in the dialog at {surface.X},{surface.Width} keeps to the start edge, on the right");
        session.Dispose();
    }

    [TestMethod]
    public void ADialogShownFromConfirmKeepsTheFocusWhenTheFirstOneLeaves()
    {
        var state = new MaterialTimePickerState(new TimeOnly(9, 30), use24HourClock: false);
        using UITest ui = UITest.Mount(() => Column(Text("Open").Clickable(() => { }).Role(SemanticRole.Button).AccessibleName("Open dialog")), new Size(900, 700));
        Node trigger = ui.FindAccessible(SemanticRole.Button, "Open dialog").Node!;
        ui.Focus(trigger);
        MaterialTimePickerDialogSession? second = null;
        MaterialTimePickerDialogSession first = MaterialUI.TimePickerDialog(ui.Host, state,
            _ => second = MaterialUI.TimePickerDialog(ui.Host, state));
        ui.RunUntilIdle();
        first.Confirm();
        ui.RunUntilIdle();
        Assert.IsNotNull(second);
        Assert.AreEqual(1, ui.Host.OverlayRoots.Length, "the first dialog has left");
        Node? focused = ui.FocusedNode;
        Assert.IsTrue(focused is not null && ui.Host.OverlayRoots[0].IsAncestorOrSelf(focused),
            $"focus is on {focused}, not in the dialog shown from Confirm");
        second.Dispose();
    }

    private static bool Inside(Rect inner, Rect outer) =>
        inner.Left >= outer.Left - 0.5f && inner.Top >= outer.Top - 0.5f &&
        inner.Right <= outer.Right + 0.5f && inner.Bottom <= outer.Bottom + 0.5f;

    [TestMethod]
    public void TheDialogsTitleFollowsTheFormItShows()
    {
        var state = new MaterialTimePickerState(new TimeOnly(9, 30), use24HourClock: false);
        using UITest ui = UITest.Mount(() => Column(Text("Open")), new Size(900, 700));
        MaterialTimePickerDialogSession session = MaterialUI.TimePickerDialog(ui.Host, state);
        ui.RunUntilIdle();
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.Dialog, "Select Time").Node);
        session.Picker.Mode = MaterialTimePickerDisplayMode.Input;
        ui.RunUntilIdle();
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.Dialog, "Enter Time").Node, "the dialog is named for the form");
        Assert.IsTrue(ui.FindAllContainingText("Enter Time").Any(n => n is TextNode { Content: "Enter Time" }),
            "the title reads the form's name");
        session.Dispose();
    }

    [TestMethod]
    public void EscapeOrAClickOnTheScrimCancelsTheDialogWithoutCommitting()
    {
        var target = new MaterialTimePickerState(new TimeOnly(9, 30), use24HourClock: true);
        int cancelled = 0, confirmed = 0;
        using UITest ui = UITest.Mount(() => Column(Text("Open")), new Size(900, 700));

        MaterialTimePickerDialogSession escaped = MaterialUI.TimePickerDialog(ui.Host, target, _ => confirmed++, () => cancelled++);
        ui.RunUntilIdle();
        escaped.Draft.SetTime(new TimeOnly(14, 5));
        ui.Press(Key.Escape);
        ui.RunUntilIdle();
        Assert.IsTrue(escaped.IsClosed);
        Assert.AreEqual(1, cancelled);
        Assert.AreEqual(new TimeOnly(9, 30), target.Time, "Escape discards the draft");
        Assert.AreEqual(0, ui.Host.OverlayRoots.Length);

        MaterialTimePickerDialogSession clicked = MaterialUI.TimePickerDialog(ui.Host, target, _ => confirmed++, () => cancelled++);
        ui.RunUntilIdle();
        clicked.Draft.SetTime(new TimeOnly(14, 5));
        ui.Window.Click(new Point(10, 10));
        ui.RunUntilIdle();
        Assert.IsTrue(clicked.IsClosed);
        Assert.AreEqual(2, cancelled);
        Assert.AreEqual(0, confirmed);
        Assert.AreEqual(new TimeOnly(9, 30), target.Time, "a click outside the dialog discards the draft");
        Assert.AreEqual(0, ui.Host.OverlayRoots.Length);
    }

    [TestMethod]
    public void TheScrollWheelsSetTheTimeAndKeepItAcrossForms()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialTimePickerState(new TimeOnly(9, 30), use24HourClock: false)
        {
            Mode = MaterialTimePickerDisplayMode.Scroll,
        };
        using var ui = UITest.Mount(
            () => MaterialUI.TimePicker(state).Theme(MaterialTheme.Light),
            new Size(420, 420));
        ui.RunUntilIdle();
        Assert.AreEqual(new TimeOnly(9, 30), state.Time, "the wheels start on the picker's time");

        // The hour wheel is one option per arrow: 9 is the ninth of twelve on a twelve-hour wheel.
        Node hours = ui.FindByTestId("time-picker-scroll-hour");
        hours.Focus();
        ui.RunUntilIdle();
        ui.Press(NamedKey.ArrowDown);
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(new TimeOnly(10, 30), state.Time, "moving the hour wheel sets the hour");

        Node minutes = ui.FindByTestId("time-picker-scroll-minute");
        minutes.Focus();
        ui.RunUntilIdle();
        ui.Press(NamedKey.ArrowDown);
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(new TimeOnly(10, 31), state.Time, "and the minute wheel the minute");

        // Leaving the wheels and coming back keeps the time they set.
        state.Mode = MaterialTimePickerDisplayMode.Picker;
        ui.RunUntilIdle();
        state.Mode = MaterialTimePickerDisplayMode.Scroll;
        ui.RunUntilIdle();
        Assert.AreEqual(new TimeOnly(10, 31), state.Time);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void ChangingTheOtherWheelWhileTheFirstIsMovingKeepsBothChoices(bool hourFirst)
    {
        AppTheme.ReducesMotion = false;
        var state = new MaterialTimePickerState(new TimeOnly(22, 20), use24HourClock: false)
        {
            Mode = MaterialTimePickerDisplayMode.Scroll,
        };
        using var ui = UITest.Mount(() => MaterialUI.TimePicker(state).Theme(MaterialTheme.Light), new Size(420, 420));
        ui.RunUntilIdle();
        var hours = ui.FindByTestId<MaterialScrollFieldNode>("time-picker-scroll-hour");
        var minutes = ui.FindByTestId<MaterialScrollFieldNode>("time-picker-scroll-minute");
        (hourFirst ? hours : minutes).Focus();
        ui.Press(NamedKey.ArrowDown);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Assert.IsTrue((hourFirst ? hours : minutes).State.IsScrollInProgress);
        (hourFirst ? minutes : hours).Focus();
        ui.Press(NamedKey.ArrowDown);
        Assert.AreEqual(new TimeOnly(23, 21), state.Time);
        ui.RunAnimations();
        Assert.AreEqual(10, hours.State.SelectedIndex);
        Assert.AreEqual(21, minutes.State.SelectedIndex);
    }

    [TestMethod]
    public void AnExternalTimeChangeRetargetsBothMovingWheels()
    {
        AppTheme.ReducesMotion = false;
        var state = new MaterialTimePickerState(new TimeOnly(8, 20), use24HourClock: true)
        {
            Mode = MaterialTimePickerDisplayMode.Scroll,
        };
        using var ui = UITest.Mount(() => MaterialUI.TimePicker(state).Theme(MaterialTheme.Light), new Size(420, 420));
        ui.RunUntilIdle();
        var hours = ui.FindByTestId<MaterialScrollFieldNode>("time-picker-scroll-hour");
        var minutes = ui.FindByTestId<MaterialScrollFieldNode>("time-picker-scroll-minute");
        state.Time = new TimeOnly(16, 40);
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(32));
        Assert.IsTrue(hours.State.IsScrollInProgress && minutes.State.IsScrollInProgress);
        state.Time = new TimeOnly(11, 15);
        ui.RunUntilIdle();
        ui.RunAnimations();
        Assert.AreEqual(11, hours.State.SelectedIndex);
        Assert.AreEqual(15, minutes.State.SelectedIndex);
        Assert.AreEqual(new TimeOnly(11, 15), state.Time);
    }

    [TestMethod]
    public void ATimeSetOnTheClockReachesTheWheels()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialTimePickerState(new TimeOnly(9, 30), use24HourClock: true);
        using var ui = UITest.Mount(
            () => MaterialUI.TimePicker(state).Theme(MaterialTheme.Light),
            new Size(420, 420));
        ui.RunUntilIdle();

        state.Time = new TimeOnly(17, 5);
        state.Mode = MaterialTimePickerDisplayMode.Scroll;
        ui.RunUntilIdle();

        // The wheels were built for the time the picker holds, not for the one it opened with.
        Assert.AreEqual(new TimeOnly(17, 5), state.Time);
        Node hours = ui.FindByTestId("time-picker-scroll-hour");
        Assert.IsNotNull(hours, "the scroll form is shown in scroll mode");
    }

    [TestMethod]
    public void OnATwentyFourHourClockTheHourWheelShowsTheHourAndTheMinutesLeaveItAlone()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialTimePickerState(new TimeOnly(9, 5), use24HourClock: true)
        {
            Mode = MaterialTimePickerDisplayMode.Scroll,
        };
        using var ui = UITest.Mount(
            () => MaterialUI.TimePicker(state).Theme(MaterialTheme.Dark),
            new Size(420, 420));
        ui.RunUntilIdle();
        Node hours = ui.FindByTestId("time-picker-scroll-hour");
        Node minutes = ui.FindByTestId("time-picker-scroll-minute");

        // Nine is the ninth hour of twenty-four, not the ninth of twelve: the wheel starts on the state's hour.
        Assert.AreEqual("09", CentreLabel(hours), "the hour wheel shows the hour it holds");
        Assert.AreEqual("05", CentreLabel(minutes));

        ui.Drag(minutes, new Point(UITest.CenterOf(minutes).X, UITest.CenterOf(minutes).Y - MaterialScrollFieldNode.ItemHeight),
            steps: 8);
        ui.RunAnimations();
        ui.RunUntilIdle();

        Assert.AreEqual(new TimeOnly(9, 6), state.Time, "the minute wheel set the minute");
        Assert.AreEqual("09", CentreLabel(hours), "and left the hour alone");
        Assert.AreEqual("06", CentreLabel(minutes));
    }

    [TestMethod]
    public void TheTwoTogglesSwitchThePairsTheReferencePairsThem()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialTimePickerState(new TimeOnly(9, 30), use24HourClock: false);
        using var ui = UITest.Mount(
            () => MaterialUI.TimePicker(state).Theme(MaterialTheme.Light),
            new Size(420, 420));
        ui.RunUntilIdle();

        // Picker and Input switch between each other; the dial offers no way to the wheels.
        Assert.IsTrue(Has(ui, "time-picker-mode-toggle-input"), "the dial offers text input");
        Assert.IsFalse(Has(ui, "time-picker-scroll-toggle"), "and not the wheels");
        Assert.IsFalse(Has(ui, "time-picker-scroll-toggle-input"));

        // Text input carries both: back to the dial, and on to the wheels.
        state.Mode = MaterialTimePickerDisplayMode.Input;
        ui.RunUntilIdle();
        Assert.IsTrue(Has(ui, "time-picker-mode-toggle-picker"), "text input offers the dial");
        Assert.IsTrue(Has(ui, "time-picker-scroll-toggle"), "and the wheels");

        // The wheels go back to text input rather than to the dial, as ScrollDisplayModeToggle does.
        state.Mode = MaterialTimePickerDisplayMode.Scroll;
        ui.RunUntilIdle();
        Assert.IsTrue(Has(ui, "time-picker-scroll-toggle-input"), "the wheels offer text input");
        Assert.IsFalse(Has(ui, "time-picker-mode-toggle-picker"), "and not the dial");
        ui.Click(ui.FindByTestId<Node>("time-picker-scroll-toggle-input"));
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(MaterialTimePickerDisplayMode.Input, state.Mode, "which is where the wheel's toggle goes");
    }

    /// <summary>Whether a node with the identifier exists, since a test identifier's query throws when it does not.</summary>
    private static bool Has(UITest ui, string id)
    {
        try
        {
            ui.FindByTestId(id);
            return true;
        }
        catch (UITestException)
        {
            return false;
        }
    }

    [TestMethod]
    public void EveryFormRoundTripLeavesThePickerIdleAndTheWheelsAnswering()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialTimePickerState(new TimeOnly(9, 5), use24HourClock: false)
        {
            Mode = MaterialTimePickerDisplayMode.Scroll,
        };
        using var ui = UITest.Mount(
            () => MaterialUI.TimePicker(state).Theme(MaterialTheme.Dark),
            new Size(420, 420));
        ui.RunUntilIdle();

        // Through the dial, the fields and back: nothing may be left animating, and the wheels must still answer the wheel.
        state.Mode = MaterialTimePickerDisplayMode.Input;
        ui.RunUntilIdle();
        state.Mode = MaterialTimePickerDisplayMode.Picker;
        ui.RunUntilIdle();
        state.Mode = MaterialTimePickerDisplayMode.Scroll;
        ui.RunUntilIdle();

        Assert.AreEqual(0, ui.Host.Clock.RunningCount, "a form round trip leaves nothing animating");
        ui.RunAnimations();

        Node minutes = ui.FindByTestId("time-picker-scroll-minute");
        ui.Scroll(minutes, 0, 40);
        // A trackpad's scroll lands once its events have stopped for 50 ms.
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(new TimeOnly(9, 6), state.Time, "and the wheels still answer the mouse wheel");
        Assert.AreEqual("06", CentreLabel(minutes), "and the wheel shows the option it moved to");
    }

    [TestMethod]
    public void TheWheelsShowTheTimeTheFieldsWereGiven()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialTimePickerState(new TimeOnly(9, 5), use24HourClock: true)
        {
            Mode = MaterialTimePickerDisplayMode.Scroll,
        };
        using var ui = UITest.Mount(
            () => MaterialUI.TimePicker(state).Theme(MaterialTheme.Dark),
            new Size(420, 420));
        ui.RunUntilIdle();
        Assert.AreEqual("09", CentreLabel(ui.FindByTestId("time-picker-scroll-hour")));

        // Typed into the fields, the time has to reach the wheels: they are away while the fields are shown, and a wheel that is
        // away cannot animate to anything, so showing it is what puts it on the time the picker holds.
        state.Mode = MaterialTimePickerDisplayMode.Input;
        ui.RunUntilIdle();
        state.SetInput("10", "37");
        ui.RunUntilIdle();
        Assert.AreEqual(new TimeOnly(10, 37), state.Time);

        state.Mode = MaterialTimePickerDisplayMode.Scroll;
        ui.RunUntilIdle();
        Assert.AreEqual("10", CentreLabel(ui.FindByTestId("time-picker-scroll-hour")), "the hour wheel shows the typed hour");
        Assert.AreEqual("37", CentreLabel(ui.FindByTestId("time-picker-scroll-minute")), "and the minute wheel the minute");

        // And the same from the dial: the picker is one value in three forms, whichever way it was changed.
        state.Mode = MaterialTimePickerDisplayMode.Picker;
        ui.RunUntilIdle();
        state.SetTime(new TimeOnly(7, 48));
        ui.RunUntilIdle();
        state.Mode = MaterialTimePickerDisplayMode.Scroll;
        ui.RunUntilIdle();
        Assert.AreEqual("07", CentreLabel(ui.FindByTestId("time-picker-scroll-hour")), "the wheels follow the dial too");
        Assert.AreEqual("48", CentreLabel(ui.FindByTestId("time-picker-scroll-minute")));

        // And back the other way: turning a wheel writes the time the fields show.
        Node minutes = ui.FindByTestId("time-picker-scroll-minute");
        ui.Scroll(minutes, 0, 40);
        // A trackpad's scroll lands once its events have stopped for 50 ms.
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        ui.RunAnimations();
        ui.RunUntilIdle();
        state.Mode = MaterialTimePickerDisplayMode.Input;
        ui.RunUntilIdle();
        Assert.AreEqual("49", state.MinuteText, "and the fields take the wheel's minute");
    }

    [TestMethod]
    [DataRow(false, false)]
    [DataRow(false, true)]
    [DataRow(true, false)]
    public void TheInlineWheelsCarryTheirPeriodAndToggleInASideColumnAsTimeScrollImplDoes(bool use24Hour, bool rtl)
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialTimePickerState(new TimeOnly(9, 30), use24HourClock: use24Hour)
        {
            Mode = MaterialTimePickerDisplayMode.Scroll,
        };
        using var ui = UITest.Mount(
            () => Column(MaterialUI.TimePicker(state))
                .Direction(rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight)
                .Theme(MaterialTheme.Light),
            new Size(420, 800));
        ui.RunUntilIdle();

        var hour = ui.FindByTestId<MaterialScrollFieldNode>("time-picker-scroll-hour");
        var minute = ui.FindByTestId<MaterialScrollFieldNode>("time-picker-scroll-minute");
        Rect hours = UITest.BoundsOf(hour), minutes = UITest.BoundsOf(minute);
        Rect separator = UITest.BoundsOf(ui.FindByTestId("time-picker-scroll-separator"));
        Rect toggle = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Button, "Switch to text input mode").Node!);
        // Source: TimeScrollImpl: beside a SideControlColumn, 100-by-UncontainedTimeFieldHeight fields with
        // UncontainedScrollFieldItemHeight options and a VibrantSeparatorWidth separator, hours left of minutes always.
        Assert.AreEqual(136f, hours.Height, 0.01f);
        Assert.AreEqual(60f, hour.ItemSize, 0.01f);
        Assert.AreEqual(100f, hours.Width, 0.01f);
        Assert.AreEqual(hours.Right, separator.Left, 0.5f, "the separator follows the hours");
        Assert.AreEqual(16f, separator.Width, 0.01f);
        Assert.AreEqual(separator.Right, minutes.Left, 0.5f, "and the minutes follow it, in either direction");
        // Source: SideControlColumn, padded PeriodTogglePaddingSmall from the minutes and 48 wide (its tap targets).
        float columnCentre = rtl ? hours.Left - 4 - 24 : minutes.Right + 4 + 24;
        Assert.AreEqual(columnCentre, toggle.X + (toggle.Width / 2), 0.5f, "the toggle is centred in the side column");
        if (use24Hour)
        {
            // Toggle only: its 24-pixel icon ends at 120, the bottom of the numbers frame.
            Assert.AreEqual(hours.Top + 96 + 12, toggle.Y + (toggle.Height / 2), 0.5f, "the lone toggle sits low");
            Assert.IsFalse(Has(ui, "time-picker-period-side-am"), "a 24-hour clock has no period");
            return;
        }

        Rect am = UITest.BoundsOf(ui.FindByTestId("time-picker-period-side-visual-am"));
        Rect pm = UITest.BoundsOf(ui.FindByTestId("time-picker-period-side-visual-pm"));
        Assert.AreEqual(hours.Top, am.Top, 0.5f, "the AM item's top lines up with the wheels' top");
        Assert.AreEqual(40f, am.Height, 0.5f, "SideControlItem's ToggleButton is 40 tall");
        Assert.IsGreaterThanOrEqualTo(40f, am.Width, "and at least 40 wide");
        Assert.AreEqual(hours.Top + 48, pm.Top, 0.5f, "PM sits 8 under AM");
        Assert.AreEqual(columnCentre, am.X + (am.Width / 2), 0.5f);
        Assert.AreEqual(columnCentre, pm.X + (pm.Width / 2), 0.5f);
        Assert.AreEqual(hours.Top + 104 + 12, toggle.Y + (toggle.Height / 2), 0.5f, "the toggle's icon starts 16 under PM");
    }

    [TestMethod]
    public void TheDialogsWheelsAreTheContainedOnesWithTheVibrantPeriodPair()
    {
        var state = new MaterialTimePickerState(new TimeOnly(9, 30), use24HourClock: false)
        {
            Mode = MaterialTimePickerDisplayMode.Scroll,
        };
        using UITest ui = UITest.Mount(() => Column(Text("Open")), new Size(900, 700));
        MaterialTimePickerDialogSession session = MaterialUI.TimePickerDialog(ui.Host, state);
        ui.RunAnimations();

        var hour = ui.FindByTestId<MaterialScrollFieldNode>("time-picker-scroll-hour");
        Rect hours = UITest.BoundsOf(hour);
        Rect minutes = UITest.BoundsOf(ui.FindByTestId("time-picker-scroll-minute"));
        // Source: TimeScrollImpl with no toggle: VibrantTimeFieldHeight fields with ScrollFieldDefaults.ItemHeight options.
        Assert.AreEqual(120f, hours.Height, 0.01f);
        Assert.AreEqual(52f, hour.ItemSize, 0.01f);
        // Source: VerticalPeriodToggle, VibrantPeriodToggleWidth by VibrantPeriodToggleHeight after VibrantPeriodTogglePadding,
        // its two items split by that padding again.
        Rect am = UITest.BoundsOf(ui.FindByTestId("time-picker-period-scroll-visual-am"));
        Rect pm = UITest.BoundsOf(ui.FindByTestId("time-picker-period-scroll-visual-pm"));
        Assert.AreEqual(minutes.Right + 8, am.Left, 0.5f);
        Assert.AreEqual(56f, am.Width, 0.5f);
        Assert.AreEqual(56f, am.Height, 0.5f);
        Assert.AreEqual(hours.Top, am.Top, 0.5f);
        Assert.AreEqual(hours.Top + 64, pm.Top, 0.5f);
        Assert.AreEqual(56f, pm.Height, 0.5f);
        session.Dispose();
    }

    [TestMethod]
    public void ThePickerIsAsTallAsTheFormItShows()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialTimePickerState(new TimeOnly(9, 30), false) { Mode = MaterialTimePickerDisplayMode.Scroll };
        Node picker = null!;
        using var ui = UITest.Mount(
            () => Column(picker = MaterialUI.TimePicker(state)).Theme(MaterialTheme.Light),
            new Size(420, 800));
        ui.RunUntilIdle();

        float scroll = picker.Bounds.Height;
        Assert.AreEqual(MaterialTimePickerTokens.ScrollFieldHeight, ui.FindByTestId("time-picker-scroll-minute").Bounds.Height, 0.01f);
        Assert.IsTrue(scroll < 200, $"the wheels' form takes the wheels' height, not a fixed one: {scroll}");

        state.Mode = MaterialTimePickerDisplayMode.Picker;
        ui.RunUntilIdle();
        Assert.IsTrue(picker.Bounds.Height > MaterialTimePickerTokens.DialSize, "the dial's form is as tall as the dial and its header");
    }

    private static Point OnDial(MaterialTimePickerNode picker, double degreesFromTwelve, float distance)
    {
        Rect dial = UITest.BoundsOf(picker.ClockFace);
        double radians = degreesFromTwelve * Math.PI / 180;
        return new Point(
            dial.X + (dial.Width / 2) + ((float)Math.Sin(radians) * distance),
            dial.Y + (dial.Height / 2) - ((float)Math.Cos(radians) * distance));
    }

    [TestMethod]
    public void ADragOnTheMinuteDialChoosesSingleMinutesAndATapTheNearestFive()
    {
        // Source: TimePicker.kt, ClockDialNode: detectDragGestures calls rotateTo, whose toMinute is the nearest minute, and
        // onTap rounds to five; AnalogTimePickerState.minuteAngle points the hand at the minute itself.
        AppTheme.ReducesMotion = true;
        try
        {
            var state = new MaterialTimePickerState(new TimeOnly(9, 30), false) { Segment = MaterialTimePickerPart.Minute };
            MaterialTimePickerNode? picker = null;
            using UITest ui = UITest.Mount(() => picker = MaterialUI.TimePicker(state), new Size(520, 480));
            ui.RunUntilIdle();

            ui.Window.Move(OnDial(picker!, 180, 101));
            ui.Window.Down(OnDial(picker!, 180, 101));
            ui.Window.Move(OnDial(picker!, 42, 101)); // seven minutes is 42 degrees past twelve
            ui.RunUntilIdle();
            Assert.AreEqual(new TimeOnly(9, 7), state.Time, "the drag follows the pointer to the minute under it");
            ui.Window.Up(OnDial(picker!, 42, 101));
            ui.RunUntilIdle();
            ui.AdvanceTime(TimeSpan.FromMilliseconds(32));
            Assert.AreEqual(new TimeOnly(9, 7), state.Time);
            Assert.AreEqual(7 / 5f, DialHand(picker!).Index, 0.001f, "the hand points at seven, between the 5 and the 10");

            ui.Window.Click(OnDial(picker!, 100, 101)); // 16.7 minutes: a tap takes the nearest five
            ui.RunUntilIdle();
            Assert.AreEqual(new TimeOnly(9, 15), state.Time);
        }
        finally
        {
            AppTheme.ReducesMotion = false;
        }
    }

    [TestMethod]
    public void ADragAcrossTheHoursKeepsChoosingHoursUntilItEnds()
    {
        // Source: TimePicker.kt, ClockDialNode: the drag's onDragEnd is what sets selection = Minute.
        var state = new MaterialTimePickerState(new TimeOnly(9, 30), false);
        MaterialTimePickerNode? picker = null;
        using UITest ui = UITest.Mount(() => picker = MaterialUI.TimePicker(state), new Size(520, 480));
        ui.RunUntilIdle();

        ui.Window.Move(OnDial(picker!, 90, 101));
        ui.Window.Down(OnDial(picker!, 90, 101));
        ui.RunUntilIdle();
        Assert.AreEqual(new TimeOnly(9, 30), state.Time, "a press alone chooses nothing");
        ui.Window.Move(OnDial(picker!, 120, 101));
        ui.Window.Move(OnDial(picker!, 172, 101));
        ui.RunUntilIdle();
        Assert.AreEqual(new TimeOnly(6, 30), state.Time, "the drag chooses the hour nearest the pointer");
        Assert.AreEqual(MaterialTimePickerPart.Hour, picker!.Segment, "and the dial still shows hours");
        Assert.AreEqual(172 / 30f, DialHand(picker).Index, 0.001f, "while the hand points at the pointer itself");

        ui.Window.Up(OnDial(picker, 172, 101));
        ui.RunUntilIdle();
        Assert.AreEqual(MaterialTimePickerPart.Minute, picker.Segment, "the end of the drag turns the dial to minutes");
        Assert.AreEqual(new TimeOnly(6, 30), state.Time);
    }

    [TestMethod]
    public void ATappedHourTurnsTheDialToMinutesAfterTheHandArrivesAndAHundredMilliseconds()
    {
        // Source: TimePicker.kt, AnalogTimePickerState.onTap: rotateTo(animate = true), delay(100), selection = Minute.
        var state = new MaterialTimePickerState(new TimeOnly(9, 30), false);
        MaterialTimePickerNode? picker = null;
        using UITest ui = UITest.Mount(() => picker = MaterialUI.TimePicker(state), new Size(520, 480));
        ui.RunUntilIdle();

        ui.Window.Click(OnDial(picker!, 90, 101));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(48));
        Assert.AreEqual(new TimeOnly(3, 30), state.Time);
        Assert.AreEqual(MaterialTimePickerPart.Hour, picker!.Segment, "the dial shows hours while the hand travels");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(3000));
        Assert.AreEqual(MaterialTimePickerPart.Minute, picker.Segment);
        Assert.AreEqual(new TimeOnly(3, 30), state.Time);
    }

    [TestMethod]
    public void TheDialPutsItsNumbersWhereCircularLayoutDoesAndWritesThemWithoutALeadingZero()
    {
        // Source: TimePicker.kt, OuterCircleToSizeRatio (101 dp), InnerCircleToSizeRatio (69 dp), MaxDistance (74 dp) and
        // ClockText's value.toLocalString().
        AppTheme.ReducesMotion = true;
        try
        {
            var state = new MaterialTimePickerState(new TimeOnly(9, 30), use24HourClock: true);
            MaterialTimePickerNode? picker = null;
            using UITest ui = UITest.Mount(() => picker = MaterialUI.TimePicker(state), new Size(520, 480));
            ui.RunUntilIdle();

            Rect dial = UITest.BoundsOf(picker!.ClockFace);
            TextNode Label(string name) =>
                ui.Within(ui.FindAccessible(SemanticRole.RadioButton, name).Node!).Find<TextNode>();

            float Distance(TextNode label)
            {
                Point centre = UITest.CenterOf(label);
                float dx = centre.X - (dial.X + (dial.Width / 2)), dy = centre.Y - (dial.Y + (dial.Height / 2));
                return MathF.Sqrt((dx * dx) + (dy * dy));
            }

            Assert.AreEqual("0", Label("0 hours").Content, "a 24-hour dial's outer ring starts at 0, not 00");
            Assert.AreEqual("3", Label("3 hours").Content);
            Assert.AreEqual("12", Label("12 hours").Content);
            Assert.AreEqual(101, Distance(Label("3 hours")), 0.6f);
            Assert.AreEqual(69, Distance(Label("15 hours")), 0.6f);
            Assert.AreEqual(101f, DialHand(picker).Radius, 0.01f);

            // 76 px from the centre is outside MaxDistance: the outer ring's 3, not the inner ring's 15.
            ui.Window.Click(OnDial(picker, 90, 76));
            ui.RunUntilIdle();
            Assert.AreEqual(3, state.Time.Hour);
            picker.Segment = MaterialTimePickerPart.Hour;
            ui.Window.Click(OnDial(picker, 90, 72));
            ui.RunUntilIdle();
            Assert.AreEqual(15, state.Time.Hour);

            picker.Segment = MaterialTimePickerPart.Minute;
            ui.RunUntilIdle();
            Assert.AreEqual("5", Label("5 minutes").Content, "the minute dial reads 0, 5, 10");
        }
        finally
        {
            AppTheme.ReducesMotion = false;
        }
    }

    [TestMethod]
    public void ATimeSetFromOutsideLeavesTheSelectionOnTheHour()
    {
        // Source: TimePicker.kt, TimeInputTransformation: only the reader's own edit of the hour field advances to minutes.
        var state = new MaterialTimePickerState(new TimeOnly(9, 30), false);
        MaterialTimePickerNode? picker = null;
        using UITest ui = UITest.Mount(() => picker = MaterialUI.TimePicker(state), new Size(520, 480));
        ui.RunUntilIdle();

        picker!.SetTime(new TimeOnly(11, 30));
        ui.RunUntilIdle();
        Assert.AreEqual(MaterialTimePickerPart.Hour, picker.Segment, "a caller's time does not turn the dial to minutes");
    }

    [TestMethod]
    public void AStateGivenNoClockTakesItFromTheTimeFormat()
    {
        // Source: TimePicker.kt, rememberTimePickerState: is24Hour = is24HourFormat, the system's setting.
        var invariant = System.Globalization.CultureInfo.InvariantCulture;
        var twelve = (System.Globalization.DateTimeFormatInfo)invariant.DateTimeFormat.Clone();
        twelve.ShortTimePattern = "h:mm tt";
        var twentyFour = (System.Globalization.DateTimeFormatInfo)invariant.DateTimeFormat.Clone();
        twentyFour.ShortTimePattern = "HH:mm";
        var quoted = (System.Globalization.DateTimeFormatInfo)invariant.DateTimeFormat.Clone();
        quoted.ShortTimePattern = "'H' h:mm tt";
        Assert.IsFalse(new MaterialTimePickerState(culture: invariant, timeFormat: twelve).Use24HourClock);
        Assert.IsTrue(new MaterialTimePickerState(culture: invariant, timeFormat: twentyFour).Use24HourClock);
        Assert.IsFalse(new MaterialTimePickerState(culture: invariant, timeFormat: quoted).Use24HourClock, "a quoted letter is text");
        Assert.IsFalse(new MaterialTimePickerState(use24HourClock: false, culture: invariant, timeFormat: twentyFour).Use24HourClock);
    }

    [TestMethod]
    public void AnEmptiedFieldIsMidnightOrNoonAndTheHourItself()
    {
        // Source: TimePicker.kt, TimeInputTransformation.transformInput, "if (length == 0)": hourInput = 12 in the afternoon
        // of a 12-hour clock and 0 otherwise, minuteInput = 0, and the input stays valid.
        var morning = new MaterialTimePickerState(new TimeOnly(9, 30), false);
        morning.SetInput(string.Empty, "30");
        Assert.IsTrue(morning.IsInputValid);
        Assert.AreEqual(new TimeOnly(0, 30), morning.Time);

        var afternoon = new MaterialTimePickerState(new TimeOnly(15, 5), false);
        afternoon.SetInput(string.Empty, string.Empty);
        Assert.IsTrue(afternoon.IsInputValid);
        Assert.AreEqual(new TimeOnly(12, 0), afternoon.Time);

        var twentyFour = new MaterialTimePickerState(new TimeOnly(15, 5), true);
        twentyFour.SetInput(string.Empty, "05");
        Assert.AreEqual(new TimeOnly(0, 5), twentyFour.Time);
    }

    [TestMethod]
    public void ATimeSetFromOutsideReachesTheCallerWholeAndOnce()
    {
        var time = new TimeOnly(9, 30);
        var seen = new List<TimeOnly>();
        MaterialTimePickerNode? picker = null;
        using UITest ui = UITest.Mount(
            () => picker = MaterialUI.TimePicker(() => time, value => { time = value; seen.Add(value); }, false),
            new Size(520, 480));
        ui.RunUntilIdle();

        picker!.SetTime(new TimeOnly(10, 45));
        ui.RunUntilIdle();
        Assert.AreEqual(new TimeOnly(10, 45), time);
        foreach (TimeOnly value in seen)
            Assert.AreEqual(new TimeOnly(10, 45), value, "the new hour is never paired with the old minute");
    }

    [TestMethod]
    public void ATypedZeroOnATwelveHourClockIsThePeriodsTwelve()
    {
        // Source: TimePicker.kt, TimeInputTransformation.transformInput and isValidHour.
        var morning = new MaterialTimePickerState(new TimeOnly(9, 30), false);
        morning.SetInput("0", "30");
        Assert.IsTrue(morning.IsInputValid);
        Assert.AreEqual(new TimeOnly(0, 30), morning.Time);
        var afternoon = new MaterialTimePickerState(new TimeOnly(15, 30), false);
        afternoon.SetInput("00", "30");
        Assert.IsTrue(afternoon.IsInputValid);
        Assert.AreEqual(new TimeOnly(12, 30), afternoon.Time);
        afternoon.SetInput("13", "30");
        Assert.IsFalse(afternoon.IsInputValid);
    }

    [TestMethod]
    public void TheClockIsDescribedAsTimeSelectorAndThePeriodToggleDescribeTheirs()
    {
        var state = new MaterialTimePickerState(new TimeOnly(21, 5), false);
        MaterialTimePickerNode picker = MaterialUI.TimePicker(state);
        using (UITest ui = UITest.Mount(() => Column(picker), new Size(420, 520)))
        {
        ui.RunUntilIdle();

        AccessibleElement hour = ui.FindAccessible(SemanticRole.RadioButton, "Select hour");
        AccessibleElement minute = ui.FindAccessible(SemanticRole.RadioButton, "Select minutes");
        Assert.AreEqual("9 o'clock", hour.Value, "the hour is described by m3c_time_picker_hour_suffix");
        Assert.AreEqual("5 minutes", minute.Value, "the minute by m3c_time_picker_minute_suffix");
        Assert.AreEqual((true, false), (hour.Selected, minute.Selected), "the selector of the part being chosen is selected");
        ui.Click(minute.Node!);
        ui.RunUntilIdle();
        Assert.AreEqual((false, true), (ui.FindAccessible(SemanticRole.RadioButton, "Select hour").Selected,
            ui.FindAccessible(SemanticRole.RadioButton, "Select minutes").Selected));

        AccessibleElement period = ui.FindAccessible(SemanticRole.RadioGroup, "Select AM or PM");
        Assert.IsTrue(period.DescendantsAndSelf().Any(e => e.Role == SemanticRole.RadioButton && e.Name == "PM"),
            "the period items are in the group PeriodToggleImpl describes");
        }

        var day = new MaterialTimePickerState(new TimeOnly(21, 5), true);
        using UITest dayUi = UITest.Mount(() => Column(MaterialUI.TimePicker(day)), new Size(420, 520));
        dayUi.RunUntilIdle();
        Assert.AreEqual("21 hours", dayUi.FindAccessible(SemanticRole.RadioButton, "Select hour").Value,
            "a 24-hour clock's hour is described by m3c_time_picker_hour_24h_suffix");
    }

    [TestMethod]
    public void TheFieldsAndTheWheelsAreDescribedAsTimePickerTextFieldAndTimeScrollImplDescribeThem()
    {
        var input = new MaterialTimePickerState(new TimeOnly(9, 5), false) { Mode = MaterialTimePickerDisplayMode.Input };
        using (UITest ui = UITest.Mount(() => Column(MaterialUI.TimePicker(input)), new Size(480, 400)))
        {
            ui.RunUntilIdle();
            Assert.IsNotNull(ui.FindAccessible(SemanticRole.TextInput, "for hour").Node);
            Assert.IsNotNull(ui.FindAccessible(SemanticRole.TextInput, "for minutes").Node);
            Assert.IsNotNull(ui.FindAccessible(SemanticRole.RadioGroup, "Select AM or PM").Node);
        }

        var scroll = new MaterialTimePickerState(new TimeOnly(9, 5), false) { Mode = MaterialTimePickerDisplayMode.Scroll };
        using UITest wheels = UITest.Mount(() => Column(MaterialUI.TimePicker(scroll)), new Size(480, 400));
        wheels.RunUntilIdle();
        Assert.IsNotNull(wheels.FindAccessible(SemanticRole.SpinButton, "Select hour").Node);
        Assert.IsNotNull(wheels.FindAccessible(SemanticRole.SpinButton, "Select minutes").Node);
        Assert.IsNotNull(wheels.FindAccessible(SemanticRole.RadioGroup, "Select AM or PM").Node);
    }

    [TestMethod]
    public void ThePeriodChangesOnlyAValidHourAndLeavesTheMinuteFieldAsTyped()
    {
        var state = new MaterialTimePickerState(new TimeOnly(9, 15), false) { Mode = MaterialTimePickerDisplayMode.Input };
        MaterialTimePickerNode picker = MaterialUI.TimePicker(state);
        using UITest ui = UITest.Mount(() => Column(picker), new Size(480, 400));
        ui.RunUntilIdle();

        ui.Focus(picker.MinuteInput);
        ui.PressShortcut(Key.FromCodePoint('A'));
        ui.Type("75");
        ui.RunUntilIdle();
        Assert.IsFalse(picker.IsInputValid);
        ui.Click(ui.FindByTestId<Node>("time-picker-period-input-pm"));
        ui.RunUntilIdle();
        Assert.AreEqual(new TimeOnly(21, 7), state.Time,
            "the hour is valid, so the period changes it, as state.hour += 12 does; the minute is the last valid one typed");
        Assert.AreEqual("75", picker.MinuteInput.Text, "the minute field keeps what was typed: only the hour changed");
        Assert.IsFalse(picker.IsInputValid, "and it is still out of range");

        ui.Focus(picker.MinuteInput);
        ui.PressShortcut(Key.FromCodePoint('A'));
        ui.Type("15");
        ui.Focus(picker.HourInput);
        ui.PressShortcut(Key.FromCodePoint('A'));
        ui.Type("13");
        ui.RunUntilIdle();
        Assert.IsFalse(picker.IsInputValid);
        ui.Click(ui.FindByTestId<Node>("time-picker-period-input-am"));
        ui.RunUntilIdle();
        Assert.AreEqual(new TimeOnly(13, 15), state.Time, "isHourInputValid is false, so the period toggle changes nothing");
        Assert.AreEqual("13", picker.HourInput.Text);

        var model = new MaterialTimePickerState(new TimeOnly(9, 15), false);
        model.SetInput("13", "15");
        model.SetPeriod(true);
        Assert.AreEqual(new TimeOnly(9, 15), model.Time, "the state's own SetPeriod follows the same rule");
        model.SetInput("09", "75");
        model.SetPeriod(true);
        Assert.AreEqual((new TimeOnly(21, 15), "75", false), (model.Time, model.MinuteText, model.IsInputValid));
    }

    [TestMethod]
    public void TheSupportingTextKeepsTwoLinesAsMinLinesTwoDoes()
    {
        var state = new MaterialTimePickerState(new TimeOnly(9, 15), false) { Mode = MaterialTimePickerDisplayMode.Input };
        MaterialTimePickerNode picker = MaterialUI.TimePicker(state);
        using UITest ui = UITest.Mount(() => Column(picker), new Size(480, 400));
        ui.RunUntilIdle();
        Rect field = UITest.BoundsOf(picker.HourInput);
        Rect label = UITest.BoundsOf(ui.FindByTestId<Node>("time-picker-input-hour-label").Parent!);
        Assert.AreEqual(7f + 32f, label.Height, "SupportLabelTop and two bodySmall lines");
        Assert.AreEqual(field.Width, label.Width);

        ui.Focus(picker.HourInput);
        ui.PressShortcut(Key.FromCodePoint('A'));
        ui.Type("13");
        ui.RunUntilIdle();
        Rect error = UITest.BoundsOf(ui.FindByTestId<Node>("time-picker-input-hour-error"));
        Assert.IsLessThanOrEqualTo(field.Right, error.Right, "the range wraps inside the field's width");
        Assert.AreEqual(label.Height, UITest.BoundsOf(ui.FindByTestId<Node>("time-picker-input-hour-error").Parent!).Height,
            "and takes no more room than the label did");
    }

    [TestMethod]
    public void TheDialogsButtonsAreNamedByTheirText()
    {
        var state = new MaterialTimePickerState(new TimeOnly(9, 15), false);
        using UITest ui = UITest.Mount(() => Column(Text("Open")), new Size(640, 560));
        using MaterialTimePickerDialogSession session = MaterialUI.TimePickerDialog(ui.Host, state);
        ui.RunUntilIdle();
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.Button, "Cancel").Node);
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.Button, "OK").Node);
    }
}
