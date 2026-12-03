using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Input;
using Fuju.Theming;
using Fuju.Graphics;
using Fuju.Platform;
using Fuju.Styling;
using System.Runtime.CompilerServices;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>A modal Material date-picker session with explicit confirm and cancel operations.</summary>
public sealed class MaterialDatePickerDialogSession : IDisposable
{
    private readonly Func<bool> _confirm;
    private readonly Action _cancel;
    private readonly Action _dismiss;
    internal MaterialDatePickerDialogSession(Func<bool> confirm, Action cancel, Action dismiss) { _confirm = confirm; _cancel = cancel; _dismiss = dismiss; }
    /// <summary>Whether this session is still shown.</summary>
    public bool IsOpen { get; private set; } = true;
    /// <summary>Confirms and closes. A range dialog stays open if its range is incomplete.</summary>
    public bool Confirm() => IsOpen && _confirm();
    /// <summary>Restores the selection captured when shown and closes.</summary>
    public void Cancel() { if (IsOpen) _cancel(); }
    /// <summary>Restores the selection and notifies the caller after an outside-click or Escape dismissal.</summary>
    public void Dismiss() { if (IsOpen) _dismiss(); }
    /// <summary>Closes as a cancellation.</summary>
    public void Dispose() => Cancel();
    internal void MarkClosed() => IsOpen = false;
}

/// <summary>Creates modal Material picker dialogs. Inline and docked surfaces can use the picker factories directly.</summary>
public static class MaterialDatePickerDialog
{
    private static readonly ConditionalWeakTable<WindowHost, DialogExit> PendingExits = new();
    // Source: DatePickerModalTokens.ContainerWidth/Height/Shape/Elevation and Material scrim opacity.
    private const float ModalWidth = 360;
    private const float ModalMaximumHeight = 568;
    // Source: androidx.compose.material3 1.5.0 DatePickerDialog uses the standard dialog scrim at 32% opacity.
    private static readonly ColorToken Scrim = ColorToken.Define(
        Color.Hex(0x000000).WithAlpha(0.32f), Color.Hex(0x000000).WithAlpha(0.32f), HighContrastRole.Transparent);
    // Source: DatePickerModalTokens.ContainerElevation is ElevationTokens.Level3 (6); Fuju maps this to a desktop shadow.
    private static readonly ElevationToken ModalElevation = ElevationToken.Define(
        Elevation.ForDepth(6, dark: false), Elevation.ForDepth(6, dark: true), default);

    /// <summary>Shows a single-date modal picker. Cancelling restores the original selected date and month.</summary>
    public static MaterialDatePickerDialogSession Show(WindowHost host, MaterialDatePickerState state,
        Action<DateOnly?> onConfirm, Action? onDismiss = null, bool dismissOnClickOutside = true)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(onConfirm);
        DateOnly? original = state.SelectedDate;
        DateOnly originalMonth = state.DisplayedMonth;
        return ShowCore(host, MaterialDatePicker.Create(state), () => { onConfirm(state.SelectedDate); return true; },
            () => { state.SelectedDate = original; state.DisplayedMonth = originalMonth; }, onDismiss, "Select date", dismissOnClickOutside);
    }

    /// <summary>Shows a date-range modal. Confirmation requires both endpoints; cancellation restores range and month.</summary>
    public static MaterialDatePickerDialogSession ShowRange(WindowHost host, MaterialDateRangePickerState state,
        Action<DateOnly, DateOnly> onConfirm, Action? onDismiss = null, bool dismissOnClickOutside = true)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(onConfirm);
        DateOnly? originalStart = state.SelectedStartDate, originalEnd = state.SelectedEndDate;
        DateOnly originalMonth = state.DisplayedMonth;
        return ShowCore(host, MaterialDateRangePicker.Create(state), () =>
        {
            if (state.SelectedStartDate is not { } start || state.SelectedEndDate is not { } end) return false;
            onConfirm(start, end);
            return true;
        }, () => { state.SetSelection(originalStart, originalEnd); state.DisplayedMonth = originalMonth; }, onDismiss, "Select date range", dismissOnClickOutside);
    }

    private static MaterialDatePickerDialogSession ShowCore(WindowHost host, Node picker, Func<bool> onConfirm,
        Action restore, Action? onDismiss, string title, bool dismissOnClickOutside)
    {
        if (PendingExits.TryGetValue(host, out DialogExit? previousExit))
        {
            host.Clock.Remove(previousExit);
            previousExit.Finish();
        }
        MaterialDatePickerDialogSession? session = null;
        var closing = new Signal<bool>(false);
        Node closeButton = Button("Cancel", () => session!.Cancel()).TestId("date-dialog-cancel");
        Node confirmButton = Button("OK", () => session!.Confirm()).TestId("date-dialog-confirm");
        Node surface = Column(picker, Row(closeButton, Spacer(), confirmButton).Gap(8).Padding(new Insets(24, 8, 8, 8)))
            .Width(ModalWidth).MaxWidth(ModalWidth).MaxHeight(ModalMaximumHeight)
            .Background(MaterialColors.SurfaceContainerHigh).Foreground(MaterialColors.OnSurface)
            .CornerRadius(28).Elevation(ModalElevation)
            .Role(SemanticRole.Dialog).AccessibleName(title);
        Node backdrop = Stack().Cell(0, 0).AlignSelf(Align.Stretch).Background(Scrim).TestId("date-dialog-backdrop");
        Node overlay = Grid([Star], [Star], backdrop, surface.Cell(0, 0).AlignSelf(Align.Center))
            // Ours: desktop overlay close uses the 167 ms ContentDialog close window with an opacity/scale fade.
            .Style(() => new Style().Opacity(closing.Value ? 0 : 1).Scale(closing.Value ? .96f : 1)
                .Transition(StyleProperties.Opacity, Motion.Milliseconds(167, MaterialMotion.StandardAccelerate)) // Ours: desktop exit is timed like Fuju ContentDialog's close.
                .Transition(StyleProperties.Scale, Motion.Milliseconds(167, MaterialMotion.StandardAccelerate))) // Ours: paired scale exit for the desktop dialog surface.
            .TestId("date-picker-dialog");
        session = new MaterialDatePickerDialogSession(() =>
        {
            if (!onConfirm()) return false;
            Close();
            return true;
        }, () => { restore(); Close(); }, () => { restore(); Close(); onDismiss?.Invoke(); });
        void Close()
        {
            if (session is not { IsOpen: true }) return;
            session.MarkClosed();
            if (host.Clock.ReducesMotion)
            {
                host.RemoveOverlay(overlay);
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
        host.ShowOverlay(overlay, modal: true);
        return session;
    }

    private sealed class DialogExit(WindowHost host, Node overlay) : IAnimator
    {
        private long _end = -1;
        private bool _removed;
        public bool Tick(TimeSpan now, bool reduceMotion)
        {
            // Ours: keep the passive overlay through the same 167 ms visual close window; reduced motion removes it on the next frame.
            if (_end < 0) _end = now.Ticks + TimeSpan.FromMilliseconds(reduceMotion ? 0 : 167).Ticks; // Ours: match the close transition duration above.
            if (now.Ticks < _end) return true;
            Finish();
            return false;
        }

        public void Finish()
        {
            if (_removed) return;
            _removed = true;
            host.RemoveOverlay(overlay);
            if (PendingExits.TryGetValue(host, out DialogExit? active) && ReferenceEquals(active, this))
                PendingExits.Remove(host);
        }
    }

    private static Node Button(string text, Action click) => Stack(Text(text).TextStyle(MaterialTypography.LabelLarge).TextAlign(TextAlignment.Center))
        .MinHeight(40).MinWidth(64).Padding(new Insets(8, 0, 8, 0)).AlignItems(Align.Center)
        .Clickable(click).ClicksOnEnter().Role(SemanticRole.Button).AccessibleName(text);
}
