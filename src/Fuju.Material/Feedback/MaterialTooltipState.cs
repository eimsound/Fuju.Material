namespace Fuju.Material;

/// <summary>Controls a tooltip on one anchor. A mouse hover lasts until the pointer leaves.</summary>
public class MaterialTooltipState
{
    // Source: internal/BasicTooltip.kt, BasicTooltipDefaults.TooltipDuration.
    private static readonly TimeSpan Duration = TimeSpan.FromMilliseconds(1500);
    private Timeout? _timeout;
    private bool _timed;
    private bool _attached;

    internal readonly Signal<bool> Requested;
    internal readonly Signal<bool> Mounted;
    internal readonly Signal<float> Scale = new(MaterialTooltipBox.InitialScale);
    internal Node Anchor { get; set; } = null!;
    internal bool ExplicitOpen { get; private set; }
    internal bool ExplicitFocusRequested { get; private set; }
    internal bool PopupHadFocus { get; set; }
    internal bool RestoringFocus { get; private set; }

    /// <summary>Creates a state for one tooltip.</summary>
    /// <param name="initiallyOpen">Whether it opens when mounted.</param>
    /// <param name="isPersistent">Keep it open until dismissed. Use this for tooltips with actions.</param>
    public MaterialTooltipState(bool initiallyOpen = false, bool isPersistent = false)
    {
        IsPersistent = isPersistent;
        Requested = new Signal<bool>(initiallyOpen);
        Mounted = new Signal<bool>(initiallyOpen);
        ExplicitOpen = initiallyOpen;
        ExplicitFocusRequested = initiallyOpen;
        _timed = initiallyOpen && !isPersistent;
    }

    /// <summary>Whether the tooltip stays until dismissed.</summary>
    public bool IsPersistent { get; }

    /// <summary>Whether the tooltip is requested to be open. Tracked.</summary>
    public bool IsOpen => Requested.Value;

    /// <summary>The popup's current visual scale during entry or exit. Tracked.</summary>
    public float VisualScale => Scale.Value;

    /// <summary>Opens the tooltip or restarts its 1.5 second timeout. Reverses an exit in progress.</summary>
    public void Open() => Show(explicitOpen: true, focus: true);

    /// <summary>Requests closing. The surface fades and scales out before it is removed.</summary>
    public void Close()
    {
        _timed = false;
        _timeout?.Cancel();
        Requested.Value = false;
    }

    internal void OpenHover() => Show(explicitOpen: false, focus: false, hover: true);
    // Source: internal/BasicTooltip.kt, keyboardBehavior shows the tooltip with MutatePriority.PreventUserInput, which
    // TooltipStateImpl.show times out without dismissing; the loss of focus dismisses it.
    internal void OpenFocus() => Show(explicitOpen: false, focus: false, untimed: true);

    // Ours: handleGestures shows a hold's tooltip with PreventUserInput too and dismisses it when the finger lifts, however
    // long after the timeout. Fuju ends the press when a hold is handled and offers no public notice of the finger
    // lifting elsewhere, so a hold's tooltip keeps the 1.5 second timeout.
    internal void OpenHold() => Show(explicitOpen: true, focus: false);

    internal void CloseWithoutRestoringFocus()
    {
        ExplicitFocusRequested = false;
        Close();
    }

    internal void RestoreFocus()
    {
        if (!ExplicitFocusRequested || !PopupHadFocus || !Anchor.IsMounted || !Anchor.IsFocusable)
            return;

        // Ours: a desktop popup returns focus synchronously. Its own restoration can make the
        // anchor keyboard-focused for the first time. That must not start another tooltip.
        RestoringFocus = true;
        try { Anchor.Focus(); }
        finally { RestoringFocus = false; }
    }

    internal void NativeDismiss()
    {
        CloseWithoutRestoringFocus();
        Mounted.Value = false;
    }

    internal void Attach()
    {
        _attached = true;
        RestartTimeout();
    }

    internal void Detach()
    {
        _attached = false;
        _timeout?.Cancel();
    }

    private void Show(bool explicitOpen, bool focus, bool hover = false, bool untimed = false)
    {
        // Source: Tooltip.kt, TooltipStateImpl.show. Mouse input and persistent hints have no timeout.
        _timed = !IsPersistent && !hover && !untimed;
        ExplicitOpen = explicitOpen;
        ExplicitFocusRequested = focus;
        Requested.Value = true;
        Mounted.Value = true;
        RestartTimeout();
    }

    private void RestartTimeout()
    {
        if (_attached && _timed && Anchor.WindowHost is { } owner)
            (_timeout ??= new Timeout(this)).Start(owner, Duration);
        else
            _timeout?.Cancel();
    }

    private sealed class Timeout(MaterialTooltipState state) : MaterialDelay
    {
        protected override void Elapsed() => state.Close();
    }
}
