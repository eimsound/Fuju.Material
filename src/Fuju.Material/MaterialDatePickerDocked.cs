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
    public static PopupNode Create(Node anchor, Func<bool> isOpen, Action close, MaterialDatePickerState state,
        Action<DateOnly?> onConfirm, Action? onDismiss = null)
    {
        ArgumentNullException.ThrowIfNull(anchor); ArgumentNullException.ThrowIfNull(isOpen); ArgumentNullException.ThrowIfNull(close);
        ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(onConfirm);
        DateOnly? original = null;
        DateOnly originalMonth = default;
        PopupNode popup = ShowPopup(isOpen, () =>
        {
            original = state.SelectedDate;
            originalMonth = state.DisplayedMonth;
            Node cancel = ActionButton("Cancel", () => { state.SelectedDate = original; state.DisplayedMonth = originalMonth; close(); });
            Node confirm = ActionButton("OK", () => { onConfirm(state.SelectedDate); close(); });
            return Panel(MaterialDatePicker.Create(state), cancel, confirm, "date-picker-docked");
        }, new PopupOptions
        {
            Anchor = anchor, Direction = PopupDirection.Below, Align = PopupAlign.Start,
            Adjustments = PopupAdjustments.All, LightDismiss = true, TakesKeyboard = true,
            Dismissed = () => { state.SelectedDate = original; state.DisplayedMonth = originalMonth; close(); onDismiss?.Invoke(); }
        });
        anchor.AttachFragment(popup);
        return popup;
    }

    /// <summary>Attaches a range popup to <paramref name="anchor"/>. OK remains open until both dates are selected.</summary>
    public static PopupNode CreateRange(Node anchor, Func<bool> isOpen, Action close, MaterialDateRangePickerState state,
        Action<DateOnly, DateOnly> onConfirm, Action? onDismiss = null)
    {
        ArgumentNullException.ThrowIfNull(anchor); ArgumentNullException.ThrowIfNull(isOpen); ArgumentNullException.ThrowIfNull(close);
        ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(onConfirm);
        DateOnly? originalStart = null, originalEnd = null;
        DateOnly originalMonth = default;
        PopupNode popup = ShowPopup(isOpen, () =>
        {
            originalStart = state.SelectedStartDate;
            originalEnd = state.SelectedEndDate;
            originalMonth = state.DisplayedMonth;
            Node cancel = ActionButton("Cancel", () => { state.SetSelection(originalStart, originalEnd); state.DisplayedMonth = originalMonth; close(); });
            Node confirm = ActionButton("OK", () =>
            {
                if (state.SelectedStartDate is not { } start || state.SelectedEndDate is not { } end) return;
                onConfirm(start, end);
                close();
            });
            return Panel(MaterialDateRangePicker.Create(state), cancel, confirm, "range-picker-docked");
        }, new PopupOptions
        {
            Anchor = anchor, Direction = PopupDirection.Below, Align = PopupAlign.Start,
            Adjustments = PopupAdjustments.All, LightDismiss = true, TakesKeyboard = true,
            Dismissed = () => { state.SetSelection(originalStart, originalEnd); state.DisplayedMonth = originalMonth; close(); onDismiss?.Invoke(); }
        });
        anchor.AttachFragment(popup);
        return popup;
    }

    private static Node Panel(Node picker, Node cancel, Node confirm, string testId) =>
        Column(picker, Row(cancel, Spacer(), confirm).Gap(8).Padding(8))
            .Background(MaterialColors.SurfaceContainerHigh).CornerRadius(16).TestId(testId);

    private static Node ActionButton(string label, Action click) => Stack(Text(label).TextStyle(MaterialTypography.LabelLarge)
        .TextAlign(TextAlignment.Center)).MinHeight(40).MinWidth(64).Padding(new Insets(8, 0, 8, 0))
        .AlignItems(Align.Center).Clickable(click).ClicksOnEnter().Role(SemanticRole.Button).AccessibleName(label);
}
