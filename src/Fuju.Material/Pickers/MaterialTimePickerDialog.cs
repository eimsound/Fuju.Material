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
        Node confirm=Text("OK").Clickable(()=>{if(!picker.IsInputValid)return;state.SetTime(draft.Time);onConfirm(draft.Time);}).Role(SemanticRole.Button).AccessibleName("Confirm time").Enabled(()=>picker.IsInputValid);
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

/// <summary>A shown time picker dialog whose private draft is committed by Confirm and discarded by Cancel.</summary>
public sealed class MaterialTimePickerDialogSession : IDisposable
{
    private readonly WindowHost _host;
    private readonly MaterialTimePickerState _target;
    private readonly Action<TimeOnly>? _onConfirm;
    private readonly Action? _onCancel;
    private readonly Node? _previousFocus;
    private readonly Node _root;
    private bool _closed;

    internal MaterialTimePickerDialogSession(WindowHost host, MaterialTimePickerState target,
        Action<TimeOnly>? onConfirm, Action? onCancel, string? title)
    {
        _host = host;
        _target = target;
        _onConfirm = onConfirm;
        _onCancel = onCancel;
        _previousFocus = host.FocusedNode ?? host.LastFocused;
        title ??= MaterialTimePickerDialog.TitleFor(target.Mode);
        Draft = new MaterialTimePickerState(target.Time, target.Use24HourClock, target.Culture, target.TimeFormat)
        {
            Mode = target.Mode,
        };
        Picker = MaterialTimePicker.Create(Draft, title);
        Node confirm = Text("OK").Clickable(Confirm).Role(SemanticRole.Button).AccessibleName("Confirm time").Enabled(() => Picker.IsInputValid);
        Node cancel = Text("Cancel").Clickable(Cancel).Role(SemanticRole.Button).AccessibleName("Cancel time");
        _root = Column(Text(title).FontSize(20), Picker, Row(Spacer().Grow(), cancel, confirm)
                .AlignItems(Align.Center).Gap(16))
            .AlignItems(Align.Center).Gap(16).Padding(24).Background(MaterialTimePickerTokens.Surface).CornerRadius(28)
            .TestId("material-time-picker-dialog").Role(SemanticRole.Dialog).Semantics(s=>s.Name(title).Modal(true))
            .Focusable().TabStop(false).FocusScope(contain: true);
        if (host.Root is { } content)
            _root.Direction(content.ResolvedDirection);
    }

    /// <summary>Private editable time, kept separate from the caller's selected value until confirmation.</summary>
    public MaterialTimePickerState Draft { get; }
    /// <summary>Picker controls in this session.</summary>
    public MaterialTimePickerNode Picker { get; }
    /// <summary>True once the overlay has been removed.</summary>
    public bool IsClosed => _closed;

    internal void Show()
    {
        _host.ShowOverlay(_root, modal: true);
        Picker.FocusInitialControl();
    }

    /// <summary>Commits a valid draft, invokes the callback, removes the overlay, and returns focus.</summary>
    public void Confirm()
    {
        if (_closed || !Picker.IsInputValid)
            return;
        TimeOnly value = Draft.Time;
        _target.SetTime(value);
        Close();
        _onConfirm?.Invoke(value);
    }

    /// <summary>Discards the draft, invokes the cancel callback, removes the overlay, and returns focus.</summary>
    public void Cancel()
    {
        if (_closed)
            return;
        Close();
        _onCancel?.Invoke();
    }

    /// <summary>Disposes the session as a cancellation.</summary>
    public void Dispose() => Cancel();

    private void Close()
    {
        _closed = true;
        _host.RemoveOverlay(_root);
        if (_previousFocus is { IsMounted: true } previous &&
            (_host.FocusedNode is null || _host.FocusedNode == previous))
            previous.Focus();
    }
}
