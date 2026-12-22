using System.Globalization;
using Fuju.Accessibility;
using Fuju.Platform;
using Fuju.Testing;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>
/// What the sliders tell an application apart: a step (<c>.OnStep</c>), a value to set, and where a drag starts and ends.
/// </summary>
[TestClass]
public sealed class MaterialSliderStepTests
{
    private readonly List<string> _calls = [];

    private Action<double> Log(string what) => v => _calls.Add(what + " " + v.ToString(CultureInfo.InvariantCulture));

    private void Finished() => _calls.Add("finished");

    /// <summary>Asserts everything that reached the application since the last call, in order.</summary>
    private void Received(params string[] calls)
    {
        Assert.AreEqual(string.Join(", ", calls), string.Join(", ", _calls));
        _calls.Clear();
    }

    [TestMethod]
    public void AStepGoesToItsHandlerAsAskedForAndSetsNothing()
    {
        // At the maximum, where a value worked out for a step up would be the one it has.
        MaterialSliderNode slider = MaterialUI.Slider(() => 30, Log("set"), 0, 30, 29, "Level").OnStep(Log("step"));
        using var ui = UITest.Mount(() => Column(slider), new Size(240, 80));
        Assert.IsTrue(ui.Focus(slider));
        foreach (Key key in (Key[])[Key.ArrowRight, Key.ArrowUp, Key.PageUp, Key.ArrowLeft, Key.ArrowDown, Key.PageDown])
            ui.Press(key);
        Received("step 1", "step 1", "step 3", "step -1", "step -1", "step -3");

        AccessibleElement level = ui.FindAccessible(SemanticRole.Slider, "Level");
        Assert.IsTrue(ui.PerformAccessibilityAction(level, SemanticAction.Increment));
        Assert.IsTrue(ui.PerformAccessibilityAction(level, SemanticAction.Decrement));
        slider.Range.Step(forward: true);
        Received("step 1", "step -1", "step 1");

        // What names a value is set, as without the handler.
        ui.Press(Key.Home);
        ui.PerformAccessibilityAction(level, new SemanticActionRequest(SemanticAction.SetValue) { Number = 7.2 });
        Received("set 0", "set 7");
    }

    [TestMethod]
    public void AStepsSignIsTheValuesDirectionWhicheverWayTheSliderRuns()
    {
        MaterialSliderNode mirrored = MaterialUI.Slider(() => 15, Log("set"), 0, 30, 29).OnStep(Log("step"));
        MaterialSliderNode down = MaterialUI.VerticalSlider(() => 15, Log("set"), 0, 30, 29).OnStep(Log("step"));
        MaterialSliderNode up = MaterialUI.VerticalSlider(() => 15, Log("set"), 0, 30, 29, topToBottom: false).OnStep(Log("step"));
        MaterialRangeSliderNode range = MaterialUI.RangeSlider(() => 10, Log("set"), () => 20, Log("set"), 0, 30, 29);
        range.EndThumb.OnStep(Log("step"));
        using var ui = UITest.Mount(() => Column(
            Column(mirrored, range).Direction(LayoutDirection.RightToLeft), Row(down, up).Height(160)), new Size(240, 300));
        foreach (Node handle in (Node[])[mirrored, range.EndThumb, down, up])
        {
            Assert.IsTrue(ui.Focus(handle));
            ui.Press(Key.ArrowRight);
            ui.Press(Key.ArrowUp);
            ui.Press(Key.PageUp);
        }

        Received(
            "step -1", "step 1", "step 3", // Right to left: Right lowers the value, Up and Page Up raise it.
            "step -1", "step 1", "step 3",
            "step -1", "step -1", "step -3", // The minimum at the top: Up and Page Up go to it.
            "step 1", "step 1", "step 3");
    }

    [TestMethod]
    public void AtItsLimitAHandleOffersAStepOnlyToAHandlerThatTakesIt()
    {
        MaterialSliderNode setting = MaterialUI.Slider(() => 10, Log("set"), 0, 10, 9, "Setting");
        MaterialSliderNode stepping = MaterialUI.Slider(() => 10, Log("set"), 0, 10, 9, "Stepping").OnStep(Log("step"));
        MaterialSliderNode disabled = MaterialUI.Slider(() => 5, Log("set"), 0, 10, 9, "Disabled").OnStep(Log("step")).Enabled(false);
        // The handles have met, so each is at its limit towards the other.
        MaterialRangeSliderNode range = MaterialUI.RangeSlider(() => 4, Log("set start"), () => 4, Log("set end"), 0, 10, 9, "From", "To");
        range.EndThumb.OnStep(Log("step end"));
        using var ui = UITest.Mount(() => Column(setting, stepping, disabled, range), new Size(240, 300));

        const SemanticActions Both = SemanticActions.Increment | SemanticActions.Decrement;
        SemanticActions Offered(string name) => ui.FindAccessible(SemanticRole.Slider, name).Actions & Both;
        Assert.AreEqual(SemanticActions.Decrement, Offered("Setting"));
        Assert.AreEqual(Both, Offered("Stepping"), "the value the handler holds may be another");
        Assert.AreEqual((SemanticActions)0, Offered("Disabled"));
        Assert.AreEqual(SemanticActions.Decrement, Offered("From"), "a handle without a handler of its own");
        Assert.AreEqual(Both, Offered("To"));

        bool Perform(string name, SemanticAction action) =>
            ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.Slider, name), action);
        Assert.IsFalse(Perform("Setting", SemanticAction.Increment));
        Assert.IsTrue(Perform("Stepping", SemanticAction.Increment));
        Assert.IsFalse(Perform("Disabled", SemanticAction.Increment));
        Assert.IsTrue(Perform("From", SemanticAction.Decrement));
        Assert.IsTrue(Perform("To", SemanticAction.Decrement));
        Received("step 1", "set start 3", "step end -1");
    }

    [TestMethod]
    public void EachHandleOfARangeSliderHandsOverItsOwnSteps()
    {
        MaterialRangeSliderNode range = MaterialUI.RangeSlider(() => 10, Log("set start"), () => 10, Log("set end"), 0, 30, 29, "From", "To");
        range.StartThumb.OnStep(Log("step start"));
        range.EndThumb.OnStep(Log("step end"));
        using var ui = UITest.Mount(() => Column(range), new Size(240, 80));
        Assert.IsTrue(ui.Focus(range.StartThumb));
        ui.Press(Key.ArrowRight); // Towards the other handle, which it has met.
        ui.Press(Key.PageDown);
        ui.Press(Key.Home);
        Received("step start 1", "step start -3", "set start 0");

        Assert.IsTrue(ui.Focus(range.EndThumb));
        ui.Press(Key.ArrowLeft);
        ui.Press(Key.PageUp);
        ui.Press(Key.End);
        Received("step end -1", "step end 3", "set end 30");

        ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.Slider, "From"), SemanticAction.Increment);
        ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.Slider, "To"), SemanticAction.Decrement);
        Received("step start 1", "step end -1");
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void AChangeOfHandedOverStepsFinishesAsOneOfSetValuesDoes(bool range)
    {
        Node slider, handle;
        if (range)
        {
            MaterialRangeSliderNode both = MaterialUI.RangeSlider(() => 0, Log("set"), () => 10, Log("set"), 0, 10, 9)
                .OnValueChangeFinished(Finished);
            (slider, handle) = (both, both.EndThumb);
        }
        else
        {
            slider = handle = MaterialUI.Slider(() => 10, Log("set"), 0, 10, 9).OnValueChangeFinished(Finished);
        }

        handle.OnStep(Log("step"));
        using var ui = UITest.Mount(() => Column(slider), new Size(240, 80));
        Assert.IsTrue(ui.Focus(handle));
        ui.Window.KeyDown(Key.ArrowRight);
        ui.Window.KeyDown(Key.ArrowRight, repeat: true);
        Received("step 1", "step 1");
        ui.Window.KeyUp(Key.ArrowRight);
        Received("finished");

        ui.PerformAccessibilityAction(ui.AccessibleElementOf(handle)!, SemanticAction.Decrement);
        Received("step -1", "finished");
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void ADragIsReportedAroundTheValuesItSetsAndEndsOnce(bool range)
    {
        Signal<double> start = new(2), value = new(5);
        Action? afterStart = null, afterSet = null;
        Action<double> Into(Signal<double> signal) => v =>
        {
            Log("set")(v);
            signal.Value = v;
            afterSet?.Invoke();
        };
        void Dragged(DragEventArgs e)
        {
            _calls.Add(e.Phase.ToString());
            if (e.Phase == DragPhase.Started)
                afterStart?.Invoke();
        }

        Node slider = range
            ? MaterialUI.RangeSlider(() => start.Value, Into(start), () => value.Value, Into(value), 0, 10, 9)
                .OnValueChangeFinished(Finished).OnDrag(Dragged)
            : MaterialUI.Slider(() => value.Value, Into(value), 0, 10, 9).OnValueChangeFinished(Finished).OnDrag(Dragged);
        using var ui = UITest.Mount(() => Column(slider), new Size(204, 100));
        float y = UITest.CenterOf(slider).Y;
        Point At(float along) => new(2 + along, y); // 200 px of travel, so one stop is 20 px.

        // A finger's drag starts with the movement that tells it from a swipe of the page, and so with a value.
        ui.Window.TouchDown(At(100));
        ui.Window.TouchMove(At(140));
        ui.Window.TouchUp(At(140));
        Received("Started", "set 7", "finished", "Ended");

        ui.RunAnimations();
        ui.Window.Down(At(140));
        ui.Window.Move(At(100));
        ui.Window.Up(At(100));
        Received("Started", "set 5", "Moved", "finished", "Ended");

        ui.RunAnimations();
        ui.Window.Down(At(80));
        ui.Window.Up(At(80));
        Received("Started", "set 4", "finished", "Ended");

        ui.RunAnimations();
        ui.Window.Down(At(80));
        ui.Window.Pointer(new PointerEvent(PointerEventKind.Cancel, At(80), PointerButton.Primary));
        Received("Started", "Cancelled");

        ui.Window.Down(At(80));
        ui.Window.Move(At(100));
        ui.Window.Pointer(new PointerEvent(PointerEventKind.Cancel, At(100), PointerButton.Primary));
        Received("Started", "set 5", "Moved", "finished", "Cancelled");

        // Setting a value can end the press itself, as a dialog that opens over the window does.
        ui.RunAnimations();
        afterSet = ui.Host.CancelPress;
        ui.Window.Down(At(100));
        ui.Window.Move(At(120));
        ui.Window.Up(At(120));
        Received("Started", "set 6", "finished", "Cancelled");

        // So can the handler, before there is a value.
        ui.RunAnimations();
        afterStart = ui.Host.CancelPress;
        ui.Window.Down(At(120));
        ui.Window.Move(At(160));
        ui.Window.Up(At(160));
        Received("Started", "Cancelled");
    }
}
