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
