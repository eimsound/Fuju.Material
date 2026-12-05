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

/// <summary>Composable confirm/cancel dialog content. Place the returned node in <c>WindowHost.Current.ShowOverlay(node, true)</c>.</summary>
public static class MaterialTimePickerDialog
{
    /// <summary>
    /// The dialog's own label for a form, from TimePickerDialogDefaults.Title: "Select Time" for the clock and the wheels,
    /// "Enter Time" for text input.
    /// </summary>
    /// <param name="mode">The form the dialog shows.</param>
    internal static string TitleFor(MaterialTimePickerDisplayMode mode) =>
        mode == MaterialTimePickerDisplayMode.Input ? "Enter Time" : "Select Time";

    /// <summary>
    /// Builds Material surface content with an isolated draft; Confirm commits and Cancel leaves caller state untouched. The
    /// title is the one the form calls for unless the caller names its own, and the draft's form follows the state's.
    /// </summary>
    internal static Node Create(MaterialTimePickerState state, Action<TimeOnly> onConfirm, Action onCancel, string? title = null)
    {
        ArgumentNullException.ThrowIfNull(state);ArgumentNullException.ThrowIfNull(onConfirm);ArgumentNullException.ThrowIfNull(onCancel);
        title ??= TitleFor(state.Mode);
        var draft=new MaterialTimePickerState(state.Time,state.Use24HourClock,state.Culture,state.TimeFormat)
        {
            Mode = state.Mode,
        };
        var picker=MaterialTimePicker.Create(draft,title);
        Node confirm = Text("OK")
            .Clickable(() =>
            {
                if (!picker.IsInputValid)
                    return;
                state.SetTime(draft.Time);
                onConfirm(draft.Time);
            })
            .Role(SemanticRole.Button)
            .AccessibleName("Confirm time")
            .Enabled(() => picker.IsInputValid);
        Node cancel=Text("Cancel").Clickable(onCancel).Role(SemanticRole.Button).AccessibleName("Cancel time");
        return Column(Text(title).FontSize(20),picker,Row(Spacer().Grow(),cancel,confirm).AlignItems(Align.Center).Gap(16))
            .AlignItems(Align.Center).Gap(16).Padding(24).Background(MaterialTimePickerTokens.Surface).CornerRadius(28)
            .TestId("material-time-picker-dialog").Role(SemanticRole.Dialog).Semantics(s=>s.Name(title).Modal(true));
    }

    /// <summary>Shows a modal picker with an isolated draft, committing only when Confirm is invoked.</summary>
    internal static MaterialTimePickerDialogSession Show(WindowHost host, MaterialTimePickerState state,
        Action<TimeOnly>? onConfirm = null, Action? onCancel = null, string? title = null)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(state);
        var session = new MaterialTimePickerDialogSession(host, state, onConfirm, onCancel, title);
        session.Show();
        return session;
    }
}
