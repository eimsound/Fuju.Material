namespace Fuju.Material;

/// <summary>Caller-controlled requested visibility and popup mounted lifetime for one rich tooltip anchor.</summary>
public sealed class MaterialRichTooltipState
{
    internal readonly Signal<bool> Requested;
    internal readonly Signal<bool> Mounted;
    internal readonly Signal<float> Scale = new(MaterialRichTooltip.InitialScale);
    internal Node Anchor { get; set; } = null!;
    /// <summary>Whether the caller currently requests the tooltip to be open.</summary>
    public bool IsOpen => Requested.Value;
    /// <summary>The popup's current visual scale during entry or exit.</summary>
    public float VisualScale => Scale.Value;
    internal bool ExplicitOpen { get; private set; }
    internal bool ExplicitFocusRequested { get; private set; }
    internal bool PopupHadFocus { get; set; }
    /// <summary>Requests opening; a mounted exit reverses from its current visual progress.</summary>
    public void Open() => Show(persistent: true, focus: true);
    internal void OpenHover() => Show(persistent: false, focus: false);
    internal void OpenHold() => Show(persistent: true, focus: false);

    private void Show(bool persistent, bool focus)
    {
        ExplicitOpen = persistent;
        ExplicitFocusRequested = focus;
        Requested.Value = true;
        Mounted.Value = true;
    }

    /// <summary>Requests closing; the mounted surface fades and scales out before it is removed.</summary>
    public void Close() => Requested.Value = false;
    internal void CloseHover() { ExplicitFocusRequested = false; Requested.Value = false; }

    /// <summary>Creates a state, optionally initially open.</summary>
    public MaterialRichTooltipState(bool initiallyOpen = false)
    {
        Requested = new Signal<bool>(initiallyOpen);
        Mounted = new Signal<bool>(initiallyOpen);
        ExplicitOpen = initiallyOpen;
        ExplicitFocusRequested = initiallyOpen;
    }

    internal void NativeDismiss() { ExplicitFocusRequested = false; Requested.Value = false; Mounted.Value = false; }
}
