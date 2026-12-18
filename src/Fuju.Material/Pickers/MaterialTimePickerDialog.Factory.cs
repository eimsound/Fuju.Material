using System.Globalization;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>The time picker dialog: TimePickerDialog's surface, shown modally over a scrim or placed by the caller.</summary>
public static class MaterialTimePickerDialog
{
    /// <summary>
    /// The dialog's own label for a form, from TimePickerDialogDefaults.Title: "Select Time" for the clock and the wheels,
    /// "Enter Time" for text input.
    /// </summary>
    /// <param name="mode">The form the dialog shows.</param>
    internal static string TitleFor(MaterialTimePickerDisplayMode mode) =>
        mode switch
        {
            MaterialTimePickerDisplayMode.Input => MaterialText.TimeInputDialogTitle,
            MaterialTimePickerDisplayMode.Scroll => MaterialText.TimeScrollDialogTitle,
            _ => MaterialText.TimePickerDialogTitle,
        };

    /// <summary>
    /// Builds the dialog's surface, with an isolated draft; Confirm commits and Cancel leaves caller state untouched. The
    /// title follows the form the draft shows unless the caller names its own, and the draft's form starts as the
    /// state's. The surface is as large as its content: a host centres it over its own scrim, as
    /// <see cref="Show"/> does.
    /// </summary>
    internal static Node Create(MaterialTimePickerState state, Action<TimeOnly> onConfirm, Action onCancel,
        string? title = null, bool vibrant = false, MaterialTimePickerDialogButtons buttons = default)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(onConfirm);
        ArgumentNullException.ThrowIfNull(onCancel);
        var draft = state.Draft();
        var picker = MaterialTimePicker.CreateForDialog(draft);
        Node body = Layout(draft, picker, title, onCancel, () =>
        {
            if (!picker.IsInputValid)
                return;
            state.SetTime(draft.Time);
            onConfirm(draft.Time);
        }, vibrant, buttons);
        return body.Background(ContainerColor(vibrant)).Foreground(MaterialColors.OnSurface)
            .Role(SemanticRole.Dialog).Semantics(s => s.Name(title ?? TitleFor(draft.Mode)).Modal(true))
            .TestId("material-time-picker-dialog");
    }

    // Source: TimePickerDialog.kt, TimePickerDialogDefaults.containerColor and vibrantContainerColor.
    internal static ColorToken ContainerColor(bool vibrant) =>
        vibrant ? MaterialColors.SurfaceContainer : MaterialColors.SurfaceContainerHigh;

    internal static Node Layout(MaterialTimePickerState draft, MaterialTimePickerNode picker, string? title, Action cancel,
        Action confirm, bool vibrant, MaterialTimePickerDialogButtons buttons = default)
    {
        // Source: TimePickerDialogDefaults.Title is labelMedium with 20 dp under it, and its text follows the form shown.
        // Source: TimePickerDialog.kt, VibrantTimePickerDialogLayout omits the title row.
        Node? heading = vibrant ? null : Text(() => title ?? TitleFor(draft.Mode)).TextStyle(MaterialTypography.LabelMedium)
            .Padding(new Insets(0, 0, 0, 20));
        // Source: the samples pass TextButtons; TimePickerDialogLayout spaces the actions 8 dp apart, after a weighted
        // spacer, so they sit at the end, and puts the form toggle before the spacer.
        // The buttons are named by their text, as the samples' TextButton { Text("Cancel") } and { Text("OK") } are.
        // Source: TimePickerDialog.kt, TimePickerDialog's confirmButton and dismissButton are the caller's. Ours: a
        // caller's button is given the dialog's action, which confirms only a valid time.
        Node dismissButton = buttons.Dismiss is { } dismiss
            ? dismiss(cancel)
            : MaterialUI.TextButton(static () => MaterialText.DialogDismiss, cancel);
        Node confirmButton = buttons.Confirm is { } custom
            ? custom(confirm)
            : MaterialUI.TextButton(static () => MaterialText.DialogConfirm, confirm).Enabled(() => picker.IsInputValid);
        // Ours: stack translated buttons that cannot share a row with the mode toggle.
        Node actions = new MaterialDialogButtons(confirmButton, dismissButton, dismissFirst: true);
        Node surface = new MaterialTimePickerDialogLayout(heading, picker, picker.BuildDialogModeToggle(), actions)
            .CornerRadius(MaterialCorners.ExtraLarge);
        // Source: TimePickerDialogDefaults.vibrantShape and shape both give CornerExtraLarge. Tonal
        // elevation leaves SurfaceContainer unchanged. Ours: the standard dialog also casts a shadow.
        return vibrant ? surface : surface.Elevation(MaterialDialog.ContainerElevation);
    }

    /// <summary>Shows a modal picker with an isolated draft, committing only when Confirm is invoked.</summary>
    internal static MaterialTimePickerDialogSession Show(WindowHost host, MaterialTimePickerState state,
        Action<TimeOnly>? onConfirm = null, Action? onCancel = null, string? title = null, bool dismissOnClickOutside = true,
        bool vibrant = false, MaterialTimePickerDialogButtons buttons = default)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(state);
        var session = new MaterialTimePickerDialogSession(host, state, onConfirm, onCancel, title, dismissOnClickOutside, vibrant,
            buttons);
        session.Show();
        return session;
    }
}
