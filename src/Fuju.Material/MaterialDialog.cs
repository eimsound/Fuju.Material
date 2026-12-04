using Fuju.Accessibility;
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
    public static MaterialDialogSession Show(WindowHost host, string title, Node content, Node confirmButton,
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
    public static MaterialDialogSession ShowFullScreen(WindowHost host, string title, Node content, Node confirmButton,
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

/// <summary>Controls the lifetime of a shown basic dialog.</summary>
public sealed class MaterialDialogSession : IDisposable
{
    private readonly WindowHost _host;
    private readonly Node _overlay;
    private readonly Node _initialFocus;
    private readonly Node? _previousFocus;
    private readonly Action? _onDismiss;
    private readonly bool _dismissOnClickOutside;
    private bool _closed;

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
        Node surface = (fullScreen
                ? Column(header.MaxWidth(560).Height(56).Padding(new Insets(24, 0, 24, 0)).AlignSelf(Align.Center),
                    ScrollView(content, ScrollAxes.Vertical).Grow().MaxWidth(560).MaxHeight(560).AlignSelf(Align.Center).TestId("material-dialog-scroll"),
                    actions.MaxWidth(560).Height(56).Padding(new Insets(24, 0, 24, 0)).AlignSelf(Align.Center))
                    .Gap(8).Padding(24).AlignItems(Align.Stretch)
                : Column(header, content, actions).Gap(16).Padding(24).MinWidth(280).MaxWidth(560).CornerRadius(28).Elevation(MaterialDialog.ContainerElevation))
            .Background(MaterialColors.SurfaceContainerHigh).Foreground(MaterialColors.OnSurface)
            .Role(SemanticRole.Dialog).Semantics(s => s.Name(title).Modal(true))
            .TestId("material-dialog-surface");
        Node backdrop = Stack().Cell(0, 0).AlignSelf(Align.Stretch)
            .Background(MaterialDialog.Scrim)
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
    }

    /// <summary>True while the dialog is open.</summary>
    public bool IsOpen => !_closed;
    internal void Show() { _host.ShowOverlay(_overlay, modal: true); _initialFocus.Focus(); }
    /// <summary>Closes the dialog without invoking its dismiss callback.</summary>
    public void Close() { if (_closed) return; _closed = true; _host.RemoveOverlay(_overlay); _previousFocus?.Focus(); }
    /// <summary>Dismisses the dialog and invokes the dismiss callback once.</summary>
    public void Dismiss() { if (_closed) return; Close(); _onDismiss?.Invoke(); }
    /// <inheritdoc/>
    public void Dispose() => Close();
}
