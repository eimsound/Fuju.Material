using System.Runtime.CompilerServices;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Creates modal Material picker dialogs. Inline and docked surfaces can use the picker factories directly.</summary>
public static class MaterialDatePickerDialog
{
    private static readonly ConditionalWeakTable<WindowHost, DialogExit> PendingExits = new();

    /// <summary>Shows a single-date modal picker. Cancelling restores the original selected date, month and form.</summary>
    internal static MaterialDatePickerDialogSession Show(WindowHost host, MaterialDatePickerState state,
        Action<DateOnly?> onConfirm, Action? onDismiss = null, bool dismissOnClickOutside = true,
        MaterialDatePickerSlots slots = default)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(onConfirm);
        DateOnly? original = state.SelectedDate;
        DateOnly originalMonth = state.DisplayedMonth;
        MaterialDatePickerDisplayMode originalMode = state.DisplayMode;
        return ShowCore(host, MaterialDatePicker.DialogContent(state, slots), () => { onConfirm(state.SelectedDate); return true; },
            () => { state.SelectedDate = original; state.DisplayMode = originalMode; state.DisplayedMonth = originalMonth; },
            onDismiss, static () => MaterialText.DatePickerTitle, dismissOnClickOutside);
    }

    /// <summary>Shows a date-range modal. Confirmation requires both endpoints; cancellation restores the range, the month and the form.</summary>
    internal static MaterialDatePickerDialogSession ShowRange(WindowHost host, MaterialDateRangePickerState state,
        Action<DateOnly, DateOnly> onConfirm, Action? onDismiss = null, bool dismissOnClickOutside = true,
        MaterialDatePickerSlots slots = default)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(onConfirm);
        DateOnly? originalStart = state.SelectedStartDate, originalEnd = state.SelectedEndDate;
        DateOnly originalMonth = state.DisplayedMonth;
        MaterialDatePickerDisplayMode originalMode = state.DisplayMode;
        return ShowCore(host, MaterialDateRangePicker.Create(state, slots: slots), () =>
        {
            if (state.SelectedStartDate is not { } start || state.SelectedEndDate is not { } end)
            {
                return false;
            }
            onConfirm(start, end);
            return true;
        }, () => { state.SetSelection(originalStart, originalEnd); state.DisplayMode = originalMode; state.DisplayedMonth = originalMonth; },
            onDismiss, static () => MaterialText.DateRangePickerTitle, dismissOnClickOutside);
    }

    private static MaterialDatePickerDialogSession ShowCore(WindowHost host, Node picker, Func<bool> onConfirm,
        Action restore, Action? onDismiss, Func<string> title, bool dismissOnClickOutside)
    {
        if (PendingExits.TryGetValue(host, out DialogExit? previousExit))
        {
            host.Clock.Remove(previousExit);
            previousExit.Finish();
        }
        MaterialDatePickerDialogSession? session = null;
        var closing = new Signal<bool>(false);
        Node closeButton = Button(static () => MaterialText.DialogDismiss, () => session!.Cancel()).TestId("date-dialog-cancel");
        Node confirmButton = Button(static () => MaterialText.DialogConfirm, () => session!.Confirm()).TestId("date-dialog-confirm");
        // Source: DatePickerDialog.android.kt: a Surface of DatePickerDefaults.shape (CornerExtraLarge) in the picker's
        // container colour with DatePickerDefaults.TonalElevation, Level0, and no shadow elevation.
        // Ours: the reference's dialog is a platform window, which this overlay is not; it carries the shadow
        // MaterialDialog's basic dialog draws, as the time picker dialog does.
        Node surface = new MaterialDatePickerDialogSurface(picker, closeButton, confirmButton)
            .Background(MaterialColors.SurfaceContainerHigh).Foreground(MaterialColors.OnSurface)
            .CornerRadius(MaterialCorners.ExtraLarge).Clip().Elevation(MaterialDialog.ContainerElevation)
            .Role(SemanticRole.Dialog).AccessibleName(title)
            .TestId("date-dialog-surface");
        // Ours: a Fuju window does not dim like a platform dialog, so the overlay draws the Scrim role at ScrimOpacity
        // behind the surface, as the package's other dialogs do.
        Node backdrop = Stack().Cell(0, 0).AlignSelf(Align.Stretch).Background(MaterialColors.Scrim).Opacity(MaterialColors.ScrimOpacity).TestId("date-dialog-backdrop");
        // Ours: the surface keeps clear of the window's bars and keyboard, as the package's other dialogs do.
        Node overlay = Grid([Star], [Star], backdrop,
                new MaterialSafeDrawingBox(surface, fill: false).Cell(0, 0).AlignSelf(Align.Stretch))
            // Ours: desktop overlay close uses the 167 ms ContentDialog close window with an opacity/scale fade.
            .Style(() => new Style().Opacity(closing.Value ? 0 : 1).Scale(closing.Value ? .96f : 1)
                .Transition(StyleProperties.Opacity, Motion.Milliseconds(167, MaterialMotion.StandardAccelerate)) // Ours: desktop exit is timed like Fuju ContentDialog's close.
                .Transition(StyleProperties.Scale, Motion.Milliseconds(167, MaterialMotion.StandardAccelerate))) // Ours: paired scale exit for the desktop dialog surface.
            .TestId("date-picker-dialog");
        session = new MaterialDatePickerDialogSession(() =>
        {
            if (!onConfirm())
            {
                return false;
            }
            Close();
            return true;
        }, () => { restore(); Close(); }, () => { restore(); Close(); onDismiss?.Invoke(); });
        void Close()
        {
            if (session is not { IsOpen: true })
            {
                return;
            }
            session.MarkClosed();
            if (host.Clock.ReducesMotion)
            {
                MaterialOverlay.Remove(host, overlay);
                return;
            }
            host.SetOverlayPassive(overlay);
            closing.Value = true;
            var exit = new DialogExit(host, overlay);
            PendingExits.Remove(host);
            PendingExits.Add(host, exit);
            host.Clock.Add(exit);
        }
        backdrop.Clickable(() => { if (dismissOnClickOutside) session.Dismiss(); });
        overlay.OnControlKeyDown(e =>
        {
            if (e.Kind == KeyEventKind.Down && e.Key.Named == NamedKey.Escape)
            {
                session.Dismiss();
                e.Handled = true;
            }
        }, first: true);
        MaterialOverlay.Show(host, overlay);
        return session;
    }

    private sealed class DialogExit(WindowHost host, Node overlay) : IAnimator
    {
        private long _end = -1;
        private bool _removed;
        public bool Tick(TimeSpan now, bool reduceMotion)
        {
            // Ours: keep the passive overlay through the same 167 ms visual close window; reduced motion removes it on the next frame.
            if (_end < 0)
            {
                // Ours: match the close transition duration above.
                _end = now.Ticks + TimeSpan.FromMilliseconds(reduceMotion ? 0 : 167).Ticks;
            }
            if (now.Ticks < _end)
            {
                return true;
            }
            Finish();
            return false;
        }

        public void Finish()
        {
            if (_removed)
            {
                return;
            }
            _removed = true;
            MaterialOverlay.Remove(host, overlay);
            if (PendingExits.TryGetValue(host, out DialogExit? active) && ReferenceEquals(active, this))
                PendingExits.Remove(host);
        }
    }

    // Source: DatePickerDialog's samples pass TextButtons for its confirmButton and dismissButton.
    private static Node Button(Func<string> text, Action click) => MaterialButton.CreateBound(MaterialButtonVariant.Text, text, click);
}

/// <summary>
/// The dialog's surface: the picker over the actions. Source: DatePickerDialog.android.kt: requiredWidth(ContainerWidth)
/// and heightIn(max = ContainerHeight); the content in a Box of weight 1 that does not fill, so the actions keep their
/// room and the surface shrinks with the input form; the actions end-aligned in DialogButtonsPadding (bottom 8, end 6),
/// the dismiss action before the confirm action, DialogButtonsMainAxisSpacing (8) apart.
/// </summary>
internal sealed class MaterialDatePickerDialogSurface : Layout
{
    private readonly float _maxHeight;

    public MaterialDatePickerDialogSurface(Node picker, Node dismiss, Node confirm,
        float maxHeight = MaterialDatePickerTokens.ContainerHeight)
    {
        _maxHeight = maxHeight;
        AddChild(picker);
        // Source: DatePickerDialog.android.kt, DatePickerDialog: AlertDialogFlowRow with
        // DialogButtonsMainAxisSpacing and DialogButtonsCrossAxisSpacing, both 8 dp.
        AddChild(new MaterialDialogButtons(confirm, dismiss, dismissFirst: true));
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        // Ours: a Fuju overlay or anchored popup shares the window. Its last column and
        // confirm button must remain reachable when there is less room than requiredWidth.
        float width = MathF.Min(MaterialDatePickerTokens.ContainerWidth, constraints.MaxWidth);
        float maxHeight = MathF.Min(_maxHeight, constraints.MaxHeight);
        LayoutChild picker = children[0];
        LayoutChild actions = children[1];
        float actionsWidth = MathF.Max(0, width - MaterialDatePickerTokens.DialogButtonsEnd);
        Size actionsSize = actions.Measure(new Constraints(0, actionsWidth, 0, float.PositiveInfinity));
        float actionsHeight = actionsSize.Height + MaterialDatePickerTokens.DialogButtonsBottom;
        Size pickerSize = picker.Measure(new Constraints(width, width, 0, MathF.Max(0, maxHeight - actionsHeight)));
        picker.Place(0, 0);
        actions.Place(actionsWidth - actionsSize.Width, pickerSize.Height);
        return new Size(width, pickerSize.Height + actionsHeight);
    }
}
