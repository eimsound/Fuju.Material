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
