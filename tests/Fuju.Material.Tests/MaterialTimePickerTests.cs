using System.Diagnostics.CodeAnalysis;
using Fuju.Accessibility;
using Fuju;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialTimePickerTests
{
    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "The headless test inspects diagnostic properties on the untrimmed internal dial node.")]
    private static (float Index, float Radius, float TargetRadius) DialHand(MaterialTimePickerNode picker)
    {
        Type dialType = picker.ClockFace.GetType();
        return ((float)dialType.GetProperty("HandIndex")!.GetValue(picker.ClockFace)!,
            (float)dialType.GetProperty("HandRadius")!.GetValue(picker.ClockFace)!,
            (float)dialType.GetProperty("HandTargetRadius")!.GetValue(picker.ClockFace)!);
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
        MaterialTimePickerNode picker = MaterialTimePicker.Create(state, "Appointment time");
        using UITest ui = UITest.Mount(() => Column(picker), new Size(400, 500));
        Assert.AreEqual(SemanticRole.Group, ui.FindAccessible(SemanticRole.Group, "Appointment time").Role);
        Assert.AreEqual("09:25", ui.FindAccessible(SemanticRole.Group, "Appointment time").Value);
        Assert.AreEqual(new TimeOnly(9, 25), picker.Time);
        picker.Segment = MaterialTimePickerPart.Minute;
        ui.Focus(picker);
        ui.Press(Key.FromNamed(NamedKey.ArrowUp));
        Assert.AreEqual(new TimeOnly(9, 26), state.Time);
        picker.Mode = MaterialTimePickerDisplayMode.Input;
        Assert.AreEqual(MaterialTimePickerDisplayMode.Input, picker.Mode);
        picker.Mode = MaterialTimePickerDisplayMode.Clock;
        Assert.AreEqual(MaterialTimePickerDisplayMode.Clock, picker.Mode);
    }

    [TestMethod]
    public void DialHandShowsAnIntermediateFrameAndSnapsWhenMotionIsReduced()
    {
        var state = new MaterialTimePickerState(new TimeOnly(9, 0), true);
        MaterialTimePickerNode picker = MaterialTimePicker.Create(state);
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
    public void TimePickerTokensResolveToMaterialRolesAndSystemHighContrast()
    {
        Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.SurfaceContainerHighest), MaterialTheme.Light.Get(Material3TimePickerTokens.Dial));
        Assert.AreEqual(MaterialTheme.Dark.Get(MaterialColors.Primary), MaterialTheme.Dark.Get(Material3TimePickerTokens.Selected));
        var system = new HighContrastColors(Color.Rgb(1,2,3),Color.Rgb(4,5,6),Color.Rgb(7,8,9),Color.Rgb(10,11,12),Color.Rgb(13,14,15),Color.Rgb(16,17,18),Color.Rgb(19,20,21),Color.Rgb(22,23,24));
        Theme hc = Theme.Create(ThemeVariant.HighContrast, highContrast: system);
        Assert.AreEqual(system.Highlight, hc.Get(Material3TimePickerTokens.Selected));
        Assert.AreEqual(system.ButtonFace, hc.Get(Material3TimePickerTokens.Dial));
    }

    [TestMethod]
    public void ModeCrossfadeKeepsOnlyTheCurrentModeInFocusAndHonorsReducedMotion()
    {
        var state = new MaterialTimePickerState(new TimeOnly(9, 25), true);
        MaterialTimePickerNode picker = MaterialTimePicker.Create(state);
        using UITest ui = UITest.Mount(() => Column(picker), new Size(420, 480));

        Image clock = ui.Capture();
        picker.Mode = MaterialTimePickerDisplayMode.Input;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Assert.AreSame(picker.HourInput, ui.FocusedNode, "input mode puts focus in the hour editor");
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.TextInput, "Hour"));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(80));
        Image middle = ui.Capture();
        ui.RunAnimations();
        Image input = ui.Capture();
        CollectionAssert.AreNotEqual(clock.Bytes, middle.Bytes, "the mode switch paints an observable intermediate frame");
        CollectionAssert.AreNotEqual(middle.Bytes, input.Bytes, "the crossfade reaches its terminal frame");
        Assert.AreSame(picker.HourInput, ui.FocusedNode);

        picker.Mode = MaterialTimePickerDisplayMode.Clock;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Assert.AreNotSame(picker.HourInput, ui.FocusedNode, "the exited editor releases focus immediately");
        Assert.IsNotNull(ui.FocusedNode, "focus moves to a control in the clock mode");
        Assert.IsTrue(IsMissingAccessible(ui, SemanticRole.TextInput, "Hour"),
            "the exiting editor is removed from the keyboard/accessibility tree while its pixels fade out");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(80));
        Image reverseMiddle = ui.Capture();
        ui.RunAnimations();
        Assert.AreNotEqual(MaterialTimePickerDisplayMode.Input, picker.Mode);
        CollectionAssert.AreNotEqual(input.Bytes, reverseMiddle.Bytes);
        Assert.IsTrue(IsMissingAccessible(ui, SemanticRole.TextInput, "Hour"));

        picker.Mode = MaterialTimePickerDisplayMode.Input;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(80));
        Image interruptedInput = ui.Capture();
        picker.Mode = MaterialTimePickerDisplayMode.Clock;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(80));
        Image interruptedClock = ui.Capture();
        picker.Mode = MaterialTimePickerDisplayMode.Input;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(80));
        Image resumedInput = ui.Capture();
        ui.RunAnimations();
        Assert.AreEqual(MaterialTimePickerDisplayMode.Input, picker.Mode);
        CollectionAssert.AreNotEqual(interruptedInput.Bytes, interruptedClock.Bytes);
        CollectionAssert.AreNotEqual(interruptedClock.Bytes, resumedInput.Bytes);
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.TextInput, "Hour"), "interruption leaves one live input branch");
        Assert.AreSame(picker.HourInput, ui.FocusedNode);

        ui.Appearance = ui.Appearance with { ReducesMotion = true };
        picker.Mode = MaterialTimePickerDisplayMode.Clock;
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
        MaterialTimePickerNode picker = MaterialTimePicker.Create(state);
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
    public void ClockAndInputAdaptInCompactLandscapeAndRtlWithoutReversingClockwiseDial()
    {
        var state12 = new MaterialTimePickerState(new TimeOnly(10, 15), false);
        MaterialTimePickerNode compact = MaterialTimePicker.Create(state12);
        using (UITest ui = UITest.Mount(() => Column(compact), new Size(220, 300)))
        {
            Assert.IsTrue(UITest.BoundsOf(compact.ClockFace).Width <= 220, "compact dial fits the available width");
            Assert.IsTrue(UITest.BoundsOf(compact.ClockFace).Width < Material3TimePickerTokens.DialSize,
                "compact dial scales below its token diameter");
            Assert.AreEqual(10, state12.Time.Hour);
        }

        var state24 = new MaterialTimePickerState(new TimeOnly(22, 45), true);
        MaterialTimePickerNode landscape = MaterialTimePicker.Create(state24).Direction(LayoutDirection.RightToLeft);
        using (UITest ui = UITest.Mount(() => Column(landscape), new Size(800, 320)))
        {
            Rect dial = UITest.BoundsOf(landscape.ClockFace);
            Assert.AreEqual(Material3TimePickerTokens.DialSize, dial.Width, "landscape keeps the full clock token size");
            Assert.AreEqual("22:45", ui.FindAccessible(SemanticRole.Group, "Select time").Value);
            Assert.IsTrue(dial.X < 300, "RTL mirrors the logical horizontal arrangement and places the dial on the leading side");
            ui.Drag(landscape.ClockFace, new Point(dial.X + dial.Width / 2 + Material3TimePickerTokens.DialInnerRadius,
                dial.Y + dial.Height / 2));
            Assert.AreEqual(15, state24.Time.Hour, "the inner right hand remains the clockwise three o'clock step (15) under RTL");
            landscape.Mode = MaterialTimePickerDisplayMode.Input;
            ui.RunAnimations();
            Rect hourBounds = UITest.BoundsOf(landscape.HourInput);
            Rect minuteBounds = UITest.BoundsOf(landscape.MinuteInput);
            Assert.IsTrue(hourBounds.X > minuteBounds.X,
                $"RTL mirrors hour/minute logical ordering; hourX={hourBounds.X}, minuteX={minuteBounds.X}, rtl={landscape.IsRightToLeft}");
        }
    }

    [TestMethod]
    public void ModeToggleIconAndAccessibleNameFollowTheTargetMode()
    {
        var state = new MaterialTimePickerState(new TimeOnly(9, 30), true);
        MaterialTimePickerNode picker = MaterialTimePicker.Create(state);
        using UITest ui = UITest.Mount(() => Column(picker), new Size(420, 480));

        Assert.AreEqual("⌨", ui.FindByTestId<TextNode>("time-picker-mode-toggle-input").Content);
        AccessibleElement toInput = ui.FindAccessible(SemanticRole.Button, "Switch to text input");
        Assert.IsTrue(ui.PerformAccessibilityAction(toInput, SemanticAction.Click));
        ui.RunUntilIdle();
        Assert.AreEqual(MaterialTimePickerDisplayMode.Input, picker.Mode);
        Assert.AreEqual("◷", ui.FindByTestId<TextNode>("time-picker-mode-toggle-clock").Content);
        AccessibleElement toClock = ui.FindAccessible(SemanticRole.Button, "Switch to clock input");
        Assert.IsTrue(ui.PerformAccessibilityAction(toClock, SemanticAction.Click));
        ui.RunUntilIdle();
        Assert.AreEqual(MaterialTimePickerDisplayMode.Clock, picker.Mode);
        Assert.AreEqual("⌨", ui.FindByTestId<TextNode>("time-picker-mode-toggle-input").Content);
    }

    [TestMethod]
    public void TwentyFourHourInnerHandAnimatesAngleAndRadiusAndSnapsForReducedMotionInRtl()
    {
        var state = new MaterialTimePickerState(new TimeOnly(11, 0), true);
        MaterialTimePickerNode picker = MaterialTimePicker.Create(state).Direction(LayoutDirection.RightToLeft);
        using UITest ui = UITest.Mount(() => Column(picker), new Size(500, 480));
        ui.Host.Clock.ReducesMotion = false;
        picker.Segment = MaterialTimePickerPart.Hour;
        Assert.AreEqual((11f, Material3TimePickerTokens.DialLabelRadius, Material3TimePickerTokens.DialLabelRadius), DialHand(picker));

        picker.SetTime(new TimeOnly(15, 0));
        ui.RunUntilIdle();
        picker.Segment = MaterialTimePickerPart.Hour;
        Assert.AreEqual(MaterialTimePickerPart.Hour, picker.Segment, "the selected hour hand remains active before its first frame");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Assert.AreEqual(MaterialTimePickerPart.Hour, picker.Segment, "an animation frame does not switch the active hand");
        (float enteringAngle, float enteringRadius, float enteringTarget) = DialHand(picker);
        Assert.IsTrue(enteringAngle > 11 && enteringAngle < 15, $"15:00 hand angle interpolates clockwise in RTL; got {enteringAngle}");
        Assert.IsTrue(enteringRadius < Material3TimePickerTokens.DialLabelRadius && enteringRadius > Material3TimePickerTokens.DialInnerRadius,
            $"15:00 selector radius animates toward the inner 12–23 ring; got {enteringRadius}, target={enteringTarget}, time={picker.Time}, part={picker.Segment}");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        (float innerAngle, float innerRadius, float innerTarget) = DialHand(picker);
        Assert.AreEqual(15f, innerAngle, 0.01f);
        Assert.AreEqual(Material3TimePickerTokens.DialInnerRadius, innerRadius, 0.01f);
        Assert.AreEqual(Material3TimePickerTokens.DialInnerRadius, innerTarget, 0.01f);

        picker.SetTime(new TimeOnly(3, 0));
        ui.RunUntilIdle();
        picker.Segment = MaterialTimePickerPart.Hour;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        (float leavingAngle, float leavingRadius, _) = DialHand(picker);
        Assert.AreEqual(15f, leavingAngle, 0.01f, "the same clock angle remains continuous across 15:00 and 3:00");
        Assert.IsTrue(leavingRadius > Material3TimePickerTokens.DialInnerRadius && leavingRadius < Material3TimePickerTokens.DialLabelRadius,
            $"3:00 selector animates back to the outer ring; got {leavingRadius}");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        (float outerAngle, float outerRadius, float outerTarget) = DialHand(picker);
        Assert.AreEqual(15f, outerAngle, 0.01f);
        Assert.AreEqual(Material3TimePickerTokens.DialLabelRadius, outerRadius, 0.01f);
        Assert.AreEqual(Material3TimePickerTokens.DialLabelRadius, outerTarget, 0.01f);

        ui.Host.Clock.ReducesMotion = true;
        picker.SetTime(new TimeOnly(15, 0));
        ui.RunUntilIdle();
        picker.Segment = MaterialTimePickerPart.Hour;
        Assert.AreEqual((15f, Material3TimePickerTokens.DialInnerRadius, Material3TimePickerTokens.DialInnerRadius), DialHand(picker),
            "reduced motion snaps the hour hand and selector onto the inner ring");
    }

    [TestMethod]
    public void DisabledPickerBlocksPeriodAndKeyboardChangesAndDialogDraftCommitsOrCancelsWithFocusRestoration()
    {
        var disabledState = new MaterialTimePickerState(new TimeOnly(9, 30), false);
        MaterialTimePickerNode disabled = MaterialTimePicker.Create(disabledState);
        disabled.IsEnabled = false;
        using (UITest ui = UITest.Mount(() => Column(disabled), new Size(400, 480)))
        {
            AccessibleElement pm = ui.FindAccessible(SemanticRole.RadioButton, "PM");
            Assert.IsTrue(pm.IsDisabled);
            Assert.IsFalse(ui.PerformAccessibilityAction(pm, SemanticAction.Click));
            ui.Focus(disabled);
            ui.Press(Key.FromNamed(NamedKey.ArrowUp));
            Assert.AreEqual(new TimeOnly(9, 30), disabledState.Time);
        }

        var target = new MaterialTimePickerState(new TimeOnly(8, 15), true);
        int confirmed = 0, cancelled = 0;
        using UITest dialogUi = UITest.Mount(() => Column(Text("Open").Clickable(() => { }).Role(SemanticRole.Button).AccessibleName("Open dialog")), new Size(640, 560));
        Node trigger = dialogUi.FindAccessible(SemanticRole.Button, "Open dialog").Node!;
        dialogUi.Focus(trigger);
        MaterialTimePickerDialogSession cancelSession = MaterialTimePickerDialog.Show(dialogUi.Host, target,
            _ => confirmed++, () => cancelled++);
        Assert.AreEqual(1, dialogUi.Host.OverlayRoots.Length);
        Assert.IsNotNull(dialogUi.FindAccessible(SemanticRole.Dialog, "Select time").Node);
        Assert.IsNotNull(dialogUi.FindAccessible(SemanticRole.Button, "Switch to text input").Node);
        Assert.IsNotNull(dialogUi.FindAccessible(SemanticRole.Button, "Cancel time").Node);
        Assert.IsNotNull(dialogUi.FindAccessible(SemanticRole.Button, "Confirm time").Node);
        Assert.IsTrue(dialogUi.PerformAccessibilityAction(
            dialogUi.FindAccessible(SemanticRole.Button, "Switch to text input"), SemanticAction.Click));
        dialogUi.RunUntilIdle();
        Assert.AreEqual(MaterialTimePickerDisplayMode.Input, cancelSession.Picker.Mode);
        Assert.IsTrue(dialogUi.PerformAccessibilityAction(
            dialogUi.FindAccessible(SemanticRole.Button, "Switch to clock input"), SemanticAction.Click));
        dialogUi.RunUntilIdle();
        Assert.AreEqual(MaterialTimePickerDisplayMode.Clock, cancelSession.Picker.Mode);
        Assert.IsTrue(dialogUi.PerformAccessibilityAction(
            dialogUi.FindAccessible(SemanticRole.Button, "Switch to text input"), SemanticAction.Click));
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
        Assert.AreEqual(0, dialogUi.Host.OverlayRoots.Length);
        Assert.AreSame(trigger, dialogUi.FocusedNode, "closing the modal restores the invoking control's focus");

        MaterialTimePickerDialogSession confirmSession = MaterialTimePickerDialog.Show(dialogUi.Host, target, _ => confirmed++, () => cancelled++);
        confirmSession.Picker.Mode = MaterialTimePickerDisplayMode.Input;
        dialogUi.Focus(confirmSession.Picker.HourInput);
        dialogUi.PressShortcut(Key.FromCodePoint('A'));
        dialogUi.Type("1");
        dialogUi.Type("7");
        confirmSession.Confirm();
        Assert.AreEqual(new TimeOnly(17, 15), target.Time, "confirm commits the isolated draft");
        Assert.AreEqual(1, confirmed);
        Assert.AreEqual(1, cancelled);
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
}
