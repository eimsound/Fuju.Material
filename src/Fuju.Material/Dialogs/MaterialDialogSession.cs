using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Controls the lifetime of a shown Material dialog.</summary>
public sealed class MaterialDialogSession : IDisposable
{
    private readonly WindowHost _host;
    private readonly Node _overlay;
    private readonly Node _surface;
    private readonly Animated<float> _progress;
    private readonly Signal<float> _motion = new(0);
    private readonly Effect _effect;
    private readonly Func<bool> _focusInitial;
    private readonly Action? _dismissRequest;
    private readonly Node? _previousFocus;
    private readonly Action? _onDismiss;
    private readonly bool _dismissOnClickOutside;
    private bool _closed;
    private bool _closing;
    private bool _notifyOnFinish;
    private int _generation;

    /// <summary>
    /// Shows a surface built elsewhere, with its own title, padding, shape and elevation, on the dialog's scrim, motion and
    /// focus handling. <paramref name="dismissRequest"/>, when given, is what the scrim and Escape ask for in place of
    /// <see cref="Dismiss"/>.
    /// </summary>
    internal MaterialDialogSession(WindowHost host, Node body, Func<string> title, Func<bool> focusInitial,
        Action? onDismiss, bool dismissOnClickOutside, bool fullScreen, Action? dismissRequest,
        string surfaceTestId = "material-dialog-surface", ColorToken? containerColor = null,
        bool dismissOnEscape = true, bool customSurface = false)
    {
        _host = host;
        _previousFocus = host.FocusedNode ?? host.LastFocused;
        _onDismiss = onDismiss;
        _dismissOnClickOutside = dismissOnClickOutside;
        _focusInitial = focusInitial;
        _dismissRequest = dismissRequest;
        _progress = Animated.Create(0, host.Clock);
        // Source: AlertDialog.kt, AlertDialogDefaults.containerColor: DialogTokens.ContainerColor (SurfaceContainerHigh).
        // Ours: the reference shows a dialog in a platform window, which brings its own entrance, exit and dimming. Here
        // the surface fades and grows from 96 % (a full-screen dialog rises from the bottom edge instead) on the default
        // spatial spring, over the scrim the package's other modal surfaces use.
        if (fullScreen)
            body = new MaterialSafeDrawingBox(body, fill: true);
        if (!customSurface)
            body.Background(containerColor ?? MaterialColors.SurfaceContainerHigh).Foreground(MaterialColors.OnSurface);
        _surface = body
            .Opacity(() => Math.Clamp(_motion.Value, 0, 1))
            .Scale(() => fullScreen ? 1 : .96f + .04f * Math.Clamp(_motion.Value, 0, 1))
            .Translate(() => new Point(0, fullScreen ? (1 - Math.Clamp(_motion.Value, 0, 1)) * host.Size.Height : 0))
            .Role(SemanticRole.Dialog).Semantics(s => s.Name(title()).Modal(true))
            .TestId(surfaceTestId);
        Node backdrop = Stack().Cell(0, 0).AlignSelf(Align.Stretch)
            .Background(MaterialColors.Scrim).Opacity(() => MaterialColors.ScrimOpacity * Math.Clamp(_motion.Value, 0, 1))
            .Focusable(false).TabStop(false).AccessibilityHidden()
            .TestId("material-dialog-backdrop");
        // Ours: the content keeps clear of the window's bars and keyboard, the scrim does not. A full-screen surface
        // still fills the window and keeps its own content clear instead.
        Node placed = fullScreen ? _surface : new MaterialSafeDrawingBox(_surface, fill: false);
        _overlay = Grid([Star], [Star], backdrop, placed.Cell(0, 0).AlignSelf(Align.Stretch))
            .FocusScope(contain: true).TestId("material-dialog");
        backdrop.Clickable(DismissFromBackdrop);
        _overlay.OnControlKeyDown(e =>
        {
            if (e.Kind != KeyEventKind.Down)
            {
                return;
            }
            if (dismissOnEscape && e.Key.Named == NamedKey.Escape)
            {
                RequestDismiss();
                e.Handled = true;
            }
        }, first: true);
        _effect = Effect.Start(() => _motion.Value = _progress.Value);
    }

    internal static Node AlertBody(Node? title, Node? content, Node confirm, Node? dismiss, Node? icon)
    {
        // Source: AlertDialog.kt, AlertDialogContent puts the icon, title and message in a column above the buttons.
        var parts = new List<Node>(3);
        if (icon is not null)
        {
            // Source: AlertDialog.kt, AlertDialogContent: the icon is centred with IconPadding (16 dp) below it, in
            // DialogTokens.IconColor (Secondary).
            parts.Add(Stack(icon).Foreground(MaterialColors.Secondary).Padding(new Insets(0, 0, 0, 16))
                .AlignSelf(Align.Center).TestId("material-dialog-icon"));
        }

        // Source: AlertDialog.kt, AlertDialogContent: DialogTokens.HeadlineFont (HeadlineSmall) in HeadlineColor
        // (OnSurface), TitlePadding (16 dp) below, at the start, or centred when there is an icon.
        if (title is not null)
            parts.Add(Stack(title).TextStyle(MaterialTypography.HeadlineSmall).Foreground(MaterialColors.OnSurface)
                .Padding(new Insets(0, 0, 0, 16))
                .AlignSelf(icon is null ? Align.Start : Align.Center).TestId("material-dialog-title"));
        // Source: AlertDialogContent, DialogTokens.SupportingTextFont and SupportingTextColor,
        // AlertDialogDefaults.textPadding (24 dp with touch sizing).
        if (content is not null)
            parts.Add(Stack(content).TextStyle(MaterialTypography.BodyMedium).Foreground(MaterialColors.OnSurfaceVariant)
                .AlignSelf(Align.Start).TestId("material-dialog-text"));
        Node actions = new MaterialDialogButtons(confirm, dismiss)
            .TextStyle(MaterialTypography.LabelLarge).Foreground(MaterialColors.Primary)
            .TestId("material-dialog-buttons");
        return new MaterialAlertLayout(parts.Count == 0 ? null : Column(parts.ToArray()), actions, content is not null)
            .Padding(MaterialAlertLayout.Inset, 0).MinWidth(MaterialDialog.MinWidth).MaxWidth(MaterialDialog.MaxWidth)
            .CornerRadius(MaterialCorners.ExtraLarge).Elevation(MaterialDialog.ContainerElevation);
    }

    /// <summary>The full-screen dialog's surface: its title, its content in a scrolling column, and its actions.</summary>
    // Ours: keep a full-screen form, its title and its actions in a column up to 560 dp wide.
    // The title and actions grow past 56 dp when a longer translation needs more space.
    internal static Node FullScreenBody(string title, Node content, Node confirm, Node? dismiss)
    {
        Node header = Stack(Text(title).TextStyle(MaterialTypography.TitleLarge).Wrap())
            .AlignItems(Align.Center).MinHeight(56);
        Node actions = Stack(new MaterialDialogButtons(confirm, dismiss, dismissFirst: true))
            .AlignItems(Align.Center).MinHeight(56);
        ScrollViewNode form = ScrollView(content, ScrollAxes.Vertical);
        return Column(
            header.MaxWidth(MaterialDialog.MaxWidth).AlignSelf(Align.Center),
            form.Grow().MaxWidth(MaterialDialog.MaxWidth).AlignSelf(Align.Center)
                .TabStop(() => form.MaxScrollOffset.Y > 0).TestId("material-dialog-scroll"),
            actions.MaxWidth(MaterialDialog.MaxWidth).AlignSelf(Align.Center))
            .Gap(8).Padding(24).AlignItems(Align.Stretch);
    }

    /// <summary>True until closing begins. The dialog remains modal until its exit finishes.</summary>
    public bool IsOpen => !_closed && !_closing;

    internal void Show()
    {
        if (_host.Clock.ReducesMotion)
            _progress.SnapTo(1);
        MaterialOverlay.Show(_host, _overlay);
        FocusInitial();
        if (!_host.Clock.ReducesMotion)
            _ = _progress.AnimateTo(1, MaterialMotionTokens.SpatialDefault.At(_overlay));
    }

    private void FocusInitial()
    {
        if (_focusInitial())
            return;
        // Ours: an alert can have disabled actions, and custom content may have no
        // controls at all. Keep Escape in the modal layer even when Tab has no stop.
        _surface.Focusable().TabStop(false).Focus();
        _host.MoveFocus();
    }

    /// <summary>Starts closing the dialog without invoking its dismiss callback.</summary>
    public void Close() => BeginClose(false);
    /// <summary>Starts closing the dialog and invokes the dismiss callback once after focus is restored.</summary>
    public void Dismiss() => BeginClose(true);

    /// <summary>The backdrop is the dialog's light-dismiss target when the caller asked for one.</summary>
    // Ours: the press cleared the window's focus; a dialog the caller keeps open gives it back.
    private void DismissFromBackdrop()
    {
        Node? had = _host.LastFocused;
        if (_dismissOnClickOutside)
            RequestDismiss();
        MaterialOverlay.KeepFocus(_host, _overlay, had, stays: IsOpen);
    }
    private void RequestDismiss()
    {
        if (!IsOpen)
            return;
        if (_dismissRequest is { } request)
            request();
        else
            Dismiss();
    }

    /// <summary>Reverses an in-progress dismissal while retaining the modal overlay.</summary>
    public void Reopen()
    {
        if (_closed)
        {
            throw new InvalidOperationException("A completed dialog cannot be reopened; show a new session.");
        }
        if (!_closing)
        {
            return;
        }
        _closing = false;
        _notifyOnFinish = false;
        _generation++;
        _ = _progress.AnimateTo(1, MaterialMotionTokens.SpatialDefault.At(_overlay));
        FocusInitial();
    }

    private void BeginClose(bool notify)
    {
        if (_closed || _closing)
        {
            return;
        }
        _notifyOnFinish = notify;
        _closing = true;
        if (_host.Clock.ReducesMotion)
            CompleteClose(notify);
        else
            _ = FinishClose(++_generation);
    }

    private async Task FinishClose(int generation)
    {
        bool done = await _progress.AnimateTo(0, MaterialMotionTokens.SpatialDefault.At(_overlay));
        if (!done || generation != _generation || !_closing || _closed)
        {
            return;
        }
        CompleteClose(_notifyOnFinish);
    }

    private void CompleteClose(bool notify)
    {
        if (_closed)
        {
            return;
        }
        _closed = true;
        _closing = false;
        _generation++;
        _progress.Stop();
        _effect.Dispose();
        // Focus goes back only if it is still in this dialog: one shown from a callback while this one played its exit
        // keeps it.
        bool focusHere = _host.FocusedNode is not { } focused || _overlay.IsAncestorOrSelf(focused);
        MaterialOverlay.Remove(_host, _overlay);
        if (focusHere && _previousFocus is { IsMounted: true, IsFocusable: true })
        {
            _previousFocus.Focus();
        }
        if (notify)
        {
            _onDismiss?.Invoke();
        }
    }

    /// <summary>Completes closing synchronously, including any pending dismiss notification.</summary>
    public void Dispose() => CompleteClose(_notifyOnFinish);
}
