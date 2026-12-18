namespace Fuju.Material;

/// <summary>A shown time picker dialog whose private draft is committed by Confirm and discarded by Cancel.</summary>
public sealed class MaterialTimePickerDialogSession : IDisposable
{
    private readonly MaterialTimePickerState _target;
    private readonly Action<TimeOnly>? _onConfirm;
    private readonly Action? _onCancel;
    private readonly MaterialDialogSession _dialog;
    private bool _closed;

    internal MaterialTimePickerDialogSession(WindowHost host, MaterialTimePickerState target,
        Action<TimeOnly>? onConfirm, Action? onCancel, string? title, bool dismissOnClickOutside, bool vibrant,
        MaterialTimePickerDialogButtons buttons = default)
    {
        _target = target;
        _onConfirm = onConfirm;
        _onCancel = onCancel;
        Draft = target.Draft();
        Picker = MaterialTimePicker.CreateForDialog(Draft);
        Node body = MaterialTimePickerDialog.Layout(Draft, Picker, title, Cancel, Confirm, vibrant, buttons);
        // Source: TimePickerDialog is a Dialog, whose onDismissRequest a click outside it or Back (Escape here) calls;
        // the dialog treats that as Cancel.
        _dialog = new MaterialDialogSession(host, body, () => title ?? MaterialTimePickerDialog.TitleFor(Draft.Mode),
            Picker.FocusInitialControl, onDismiss: null, dismissOnClickOutside, fullScreen: false,
            dismissRequest: Cancel, surfaceTestId: "material-time-picker-dialog",
            containerColor: MaterialTimePickerDialog.ContainerColor(vibrant));
    }

    /// <summary>Private editable time, kept separate from the caller's selected value until confirmation.</summary>
    public MaterialTimePickerState Draft { get; }
    /// <summary>Picker controls in this session.</summary>
    public MaterialTimePickerNode Picker { get; }
    /// <summary>True once Confirm or Cancel has closed the dialog; its exit may still be playing.</summary>
    public bool IsClosed => _closed;

    internal void Show() => _dialog.Show();

    /// <summary>Commits a valid draft, invokes the callback, closes the dialog, and returns focus once it has gone.</summary>
    public void Confirm()
    {
        if (_closed || !Picker.IsInputValid)
            return;
        TimeOnly value = Draft.Time;
        _target.SetTime(value);
        _closed = true;
        _dialog.Close();
        _onConfirm?.Invoke(value);
    }

    /// <summary>Discards the draft, invokes the cancel callback, closes the dialog, and returns focus once it has gone.</summary>
    public void Cancel()
    {
        if (_closed)
            return;
        _closed = true;
        _dialog.Close();
        _onCancel?.Invoke();
    }

    /// <summary>Cancels the dialog if it is open, and removes it at once rather than after its exit.</summary>
    public void Dispose()
    {
        Cancel();
        _dialog.Dispose();
    }
}
