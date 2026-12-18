using Fuju.Accessibility;
using Fuju.Platform;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Reusable anchored date-picker popups for desktop. The popup follows the anchor and dismisses on outside
/// click or Escape; input within the popup, including date selection, is not an outside dismissal.</summary>
public static class MaterialDatePickerDocked
{
    /// <summary>Attaches a single-date popup to <paramref name="anchor"/>. Cancel and light-dismiss restore the opening
    /// selection; OK invokes <paramref name="onConfirm"/> and closes.</summary>
    internal static PopupNode Create(Node anchor, Func<bool> isOpen, Action close, MaterialDatePickerState state,
        Action<DateOnly?> onConfirm, Action? onDismiss = null, MaterialDatePickerSlots slots = default)
    {
        ArgumentNullException.ThrowIfNull(anchor); ArgumentNullException.ThrowIfNull(isOpen); ArgumentNullException.ThrowIfNull(close);
        ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(onConfirm);
        DateOnly? original = null;
        DateOnly originalMonth = default;
        MaterialDatePickerDisplayMode originalMode = default;
        PopupNode popup = ShowPopup(isOpen, () =>
        {
            original = state.SelectedDate;
            originalMonth = state.DisplayedMonth;
            originalMode = state.DisplayMode;
            Node cancel = ActionButton(static () => MaterialText.DialogDismiss, () => { state.SelectedDate = original; state.DisplayMode = originalMode; state.DisplayedMonth = originalMonth; close(); });
            Node confirm = ActionButton(static () => MaterialText.DialogConfirm, () => { onConfirm(state.SelectedDate); close(); });
            return Panel(MaterialDatePicker.DialogContent(state, slots), cancel, confirm, "date-picker-docked");
        }, new PopupOptions
        {
            Anchor = anchor, Direction = PopupDirection.Below, Align = PopupAlign.Start,
            Adjustments = PopupAdjustments.All, LightDismiss = true, TakesKeyboard = true,
            Dismissed = () => { state.SelectedDate = original; state.DisplayMode = originalMode; state.DisplayedMonth = originalMonth; close(); onDismiss?.Invoke(); }
        });
        anchor.AttachFragment(popup);
        return popup;
    }

    /// <summary>Attaches a range popup to <paramref name="anchor"/>. OK remains open until both dates are selected.</summary>
    internal static PopupNode CreateRange(Node anchor, Func<bool> isOpen, Action close, MaterialDateRangePickerState state,
        Action<DateOnly, DateOnly> onConfirm, Action? onDismiss = null, MaterialDatePickerSlots slots = default)
    {
        ArgumentNullException.ThrowIfNull(anchor); ArgumentNullException.ThrowIfNull(isOpen); ArgumentNullException.ThrowIfNull(close);
        ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(onConfirm);
        DateOnly? originalStart = null, originalEnd = null;
        DateOnly originalMonth = default;
        MaterialDatePickerDisplayMode originalMode = default;
        PopupNode popup = ShowPopup(isOpen, () =>
        {
            originalStart = state.SelectedStartDate;
            originalEnd = state.SelectedEndDate;
            originalMonth = state.DisplayedMonth;
            originalMode = state.DisplayMode;
            Node cancel = ActionButton(static () => MaterialText.DialogDismiss, () => { state.SetSelection(originalStart, originalEnd); state.DisplayMode = originalMode; state.DisplayedMonth = originalMonth; close(); });
            Node confirm = ActionButton(static () => MaterialText.DialogConfirm, () =>
            {
                if (state.SelectedStartDate is not { } start || state.SelectedEndDate is not { } end)
                {
                    return;
                }
                onConfirm(start, end);
                close();
            });
            return Panel(MaterialDateRangePicker.Create(state, slots: slots), cancel, confirm, "range-picker-docked");
        }, new PopupOptions
        {
            Anchor = anchor, Direction = PopupDirection.Below, Align = PopupAlign.Start,
            Adjustments = PopupAdjustments.All, LightDismiss = true, TakesKeyboard = true,
            Dismissed = () => { state.SetSelection(originalStart, originalEnd); state.DisplayMode = originalMode; state.DisplayedMonth = originalMonth; close(); onDismiss?.Invoke(); }
        });
        anchor.AttachFragment(popup);
        return popup;
    }

    // Ours: androidx.compose.material3 1.5.0 has no docked date picker and no DatePickerDockedTokens. The popup is the
    // dialog's surface (the picker over its end-aligned actions, at most 360 wide and 568 tall) anchored to a field, in
    // the large corner the Material 3 guidelines give a docked picker's container.
    private static Node Panel(Node picker, Node cancel, Node confirm, string testId) =>
        new MaterialDatePickerDialogSurface(picker, cancel, confirm)
            .Background(MaterialColors.SurfaceContainerHigh).Foreground(MaterialColors.OnSurface)
            .CornerRadius(MaterialCorners.Large).Clip().TestId(testId);

    // Ours: text buttons, as the dialog's actions are.
    private static Node ActionButton(Func<string> label, Action click) => MaterialButton.CreateBound(MaterialButtonVariant.Text, label, click);
}
