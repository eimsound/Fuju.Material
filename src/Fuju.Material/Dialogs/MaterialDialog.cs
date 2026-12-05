using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>A modal Material 3 basic dialog. Content is caller supplied and shown in a blocking overlay.</summary>
public static class MaterialDialog
{
    internal static readonly ElevationToken ContainerElevation = ElevationToken.Define(Elevation.ForDepth(6, false), Elevation.ForDepth(6, true), default);
    internal static readonly ColorToken Scrim = ColorToken.Define(
        Color.Hex(0x000000).WithAlpha(.32f), // Source: pinned Compose Material3 Dialog default scrim.
        Color.Hex(0x000000).WithAlpha(.32f), // Source: pinned Compose Material3 Dialog default scrim.
        HighContrastRole.Transparent);
    /// <summary>Shows a basic dialog with caller-built content and actions. The confirmation action receives initial focus by default.</summary>
    internal static MaterialDialogSession Show(WindowHost host, string title, Node content, Node confirmButton,
        Node? dismissButton = null, Node? icon = null, Node? initialFocus = null,
        Action? onDismiss = null, bool dismissOnClickOutside = true)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(confirmButton);
        var session = new MaterialDialogSession(host, title, content, confirmButton, dismissButton, icon, initialFocus, onDismiss, dismissOnClickOutside, fullScreen: false);
        session.Show();
        return session;
    }

    /// <summary>Shows a full-screen dialog with a pinned title and action bar. Dismissal is explicit or via Escape.</summary>
    internal static MaterialDialogSession ShowFullScreen(WindowHost host, string title, Node content, Node confirmButton,
        Node? dismissButton = null, Node? initialFocus = null, Action? onDismiss = null)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(confirmButton);
        var session = new MaterialDialogSession(host, title, content, confirmButton, dismissButton, null, initialFocus, onDismiss, false, fullScreen: true);
        session.Show();
        return session;
    }
}

/// <summary>Controls the lifetime of a shown Material dialog.</summary>
public sealed class MaterialDialogSession : IDisposable
{
    private readonly WindowHost _host;
    private readonly Node _overlay;
    private readonly Animated<float> _progress;
    private readonly Signal<float> _motion = new(0);
    private readonly Effect _effect;
    private readonly Node _initialFocus;
    private readonly Node? _previousFocus;
    private readonly Action? _onDismiss;
    private readonly bool _dismissOnClickOutside;
    private bool _closed;
    private bool _closing;
    private bool _notifyOnFinish;
    private int _generation;

    internal MaterialDialogSession(WindowHost host, string title, Node content, Node confirm, Node? dismiss, Node? icon,
        Node? initialFocus, Action? onDismiss, bool dismissOnClickOutside, bool fullScreen)
    {
        _host = host;
        _previousFocus = host.FocusedNode ?? host.LastFocused;
        _onDismiss = onDismiss;
        _dismissOnClickOutside = dismissOnClickOutside;
        _initialFocus = initialFocus ?? confirm;
        Node header = icon is null ? Text(title).TextStyle(fullScreen ? MaterialTypography.TitleLarge : MaterialTypography.HeadlineSmall) : Row(icon, Text(title).TextStyle(MaterialTypography.HeadlineSmall)).Gap(16);
        Node actions = dismiss is null ? Row(Spacer(), confirm).AlignItems(Align.Center) : Row(Spacer(), dismiss, confirm).Gap(8).AlignItems(Align.Center);
        _progress = Animated.Create(0, host.Clock);
        Node surface = (fullScreen
                ? Column(header.MaxWidth(560).Height(56).Padding(new Insets(24, 0, 24, 0)).AlignSelf(Align.Center),
                    ScrollView(content, ScrollAxes.Vertical).Grow().MaxWidth(560).MaxHeight(560).AlignSelf(Align.Center).TestId("material-dialog-scroll"),
                    actions.MaxWidth(560).Height(56).Padding(new Insets(24, 0, 24, 0)).AlignSelf(Align.Center))
                    .Gap(8).Padding(24).AlignItems(Align.Stretch)
                : Column(header, content, actions).Gap(16).Padding(24).MinWidth(280).MaxWidth(560).CornerRadius(28).Elevation(MaterialDialog.ContainerElevation))
            .Background(MaterialColors.SurfaceContainerHigh).Foreground(MaterialColors.OnSurface)
            .Opacity(() => Math.Clamp(_motion.Value, 0, 1))
            .Scale(() => fullScreen ? 1 : .96f + .04f * Math.Clamp(_motion.Value, 0, 1))
            .Translate(() => new Point(0, fullScreen ? (1 - Math.Clamp(_motion.Value, 0, 1)) * host.Size.Height : 0))
            .Role(SemanticRole.Dialog).Semantics(s => s.Name(title).Modal(true))
            .TestId("material-dialog-surface");
        Node backdrop = Stack().Cell(0, 0).AlignSelf(Align.Stretch)
            .Background(MaterialDialog.Scrim).Opacity(() => Math.Clamp(_motion.Value, 0, 1))
            .Focusable(false).TabStop(false).AccessibilityHidden()
            .TestId("material-dialog-backdrop");
        _overlay = Grid([Star], [Star], backdrop, (fullScreen ? surface.Cell(0, 0).AlignSelf(Align.Stretch) : surface.Cell(0, 0).AlignSelf(Align.Center)))
            .FocusScope(contain: true).TestId("material-dialog");
        backdrop.Clickable(() => { if (_dismissOnClickOutside) Dismiss(); });
        _overlay.OnControlKeyDown(e =>
        {
            if (e.Kind != KeyEventKind.Down) return;
            if (e.Key.Named == NamedKey.Escape) { Dismiss(); e.Handled = true; }
        }, first: true);
        _effect = Effect.Start(() => _motion.Value = _progress.Value);
    }

    /// <summary>True until closing begins. The dialog remains modal until its exit finishes.</summary>
    public bool IsOpen => !_closed && !_closing;

    internal void Show()
    {
        if (_host.Clock.ReducesMotion)
            _progress.SnapTo(1);
        _host.ShowOverlay(_overlay, modal: true);
        _initialFocus.Focus();
        if (!_host.Clock.ReducesMotion)
            _ = _progress.AnimateTo(1, MaterialMotion.SpatialDefault);
    }

    /// <summary>Starts closing the dialog without invoking its dismiss callback.</summary>
    public void Close() => BeginClose(false);
    /// <summary>Starts closing the dialog and invokes the dismiss callback once after focus is restored.</summary>
    public void Dismiss() => BeginClose(true);
    /// <summary>Reverses an in-progress dismissal while retaining the modal overlay.</summary>
    public void Reopen()
    {
        if (_closed) throw new InvalidOperationException("A completed dialog cannot be reopened; show a new session.");
        if (!_closing) return;
        _closing = false;
        _notifyOnFinish = false;
        _generation++;
        _ = _progress.AnimateTo(1, MaterialMotion.SpatialDefault);
        _initialFocus.Focus();
    }

    private void BeginClose(bool notify)
    {
        if (_closed || _closing) return;
        _notifyOnFinish = notify;
        _closing = true;
        if (_host.Clock.ReducesMotion)
            CompleteClose(notify);
        else
            _ = FinishClose(++_generation);
    }

    private async Task FinishClose(int generation)
    {
        bool done = await _progress.AnimateTo(0, MaterialMotion.SpatialDefault);
        if (!done || generation != _generation || !_closing || _closed) return;
        CompleteClose(_notifyOnFinish);
    }

    private void CompleteClose(bool notify)
    {
        if (_closed) return;
        _closed = true;
        _closing = false;
        _generation++;
        _progress.Stop();
        _effect.Dispose();
        _host.RemoveOverlay(_overlay);
        if (_previousFocus is { IsMounted: true, IsFocusable: true }) _previousFocus.Focus();
        if (notify) _onDismiss?.Invoke();
    }

    /// <summary>Completes closing synchronously, including any pending dismiss notification.</summary>
    public void Dispose() => CompleteClose(_notifyOnFinish);
}
