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

    internal MaterialDialogSession(WindowHost host, string title, Node content, Node confirm, Node? dismiss, Node? icon,
        Node? initialFocus, Action? onDismiss, bool dismissOnClickOutside, bool fullScreen)
        : this(host, Body(title, content, confirm, dismiss, icon, fullScreen), () => title,
            () => (initialFocus ?? confirm).Focus(), onDismiss, dismissOnClickOutside, fullScreen, dismissRequest: null)
    {
    }

    /// <summary>
    /// Shows a surface built elsewhere, with its own title, padding, shape and elevation, on the dialog's scrim, motion and
    /// focus handling. <paramref name="dismissRequest"/>, when given, is what the scrim and Escape ask for in place of
    /// <see cref="Dismiss"/>.
    /// </summary>
    internal MaterialDialogSession(WindowHost host, Node body, Func<string> title, Func<bool> focusInitial,
        Action? onDismiss, bool dismissOnClickOutside, bool fullScreen, Action? dismissRequest,
        string surfaceTestId = "material-dialog-surface")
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
        Node surface = body
            .Background(MaterialColors.SurfaceContainerHigh).Foreground(MaterialColors.OnSurface)
            .Opacity(() => Math.Clamp(_motion.Value, 0, 1))
            .Scale(() => fullScreen ? 1 : .96f + .04f * Math.Clamp(_motion.Value, 0, 1))
            .Translate(() => new Point(0, fullScreen ? (1 - Math.Clamp(_motion.Value, 0, 1)) * host.Size.Height : 0))
            .Role(SemanticRole.Dialog).Semantics(s => s.Name(title()).Modal(true))
            .TestId(surfaceTestId);
        Node backdrop = Stack().Cell(0, 0).AlignSelf(Align.Stretch)
            .Background(MaterialColors.Scrim).Opacity(() => MaterialColors.ScrimOpacity * Math.Clamp(_motion.Value, 0, 1))
            .Focusable(false).TabStop(false).AccessibilityHidden()
            .TestId("material-dialog-backdrop");
        _overlay = Grid([Star], [Star], backdrop, (fullScreen ? surface.Cell(0, 0).AlignSelf(Align.Stretch) : surface.Cell(0, 0).AlignSelf(Align.Center)))
            .FocusScope(contain: true).TestId("material-dialog");
        // An overlay has no parent, so it would take the window's direction rather than the one the content sets.
        if (host.Root is { } content)
            _overlay.Direction(content.ResolvedDirection);
        backdrop.Clickable(DismissFromBackdrop);
        _overlay.OnControlKeyDown(e =>
        {
            if (e.Kind != KeyEventKind.Down)
            {
                return;
            }
            if (e.Key.Named == NamedKey.Escape)
            {
                RequestDismiss();
                e.Handled = true;
            }
        }, first: true);
        _effect = Effect.Start(() => _motion.Value = _progress.Value);
    }

    private static Node Body(string title, Node content, Node confirm, Node? dismiss, Node? icon, bool fullScreen)
    {
        if (fullScreen)
            return FullScreenBody(title, content, confirm, dismiss);

        // Source: AlertDialog.kt, AlertDialogContent: a Column inside AlertDialogDefaults.dialogPadding (24 dp with touch
        // sizing) of the icon, the title, the text and the buttons.
        var parts = new List<Node>(4);
        if (icon is not null)
        {
            // Source: AlertDialog.kt, AlertDialogContent: the icon is centred with IconPadding (16 dp) below it, in
            // DialogTokens.IconColor (Secondary).
            parts.Add(Stack(icon).Foreground(MaterialColors.Secondary).Padding(new Insets(0, 0, 0, 16))
                .AlignSelf(Align.Center).TestId("material-dialog-icon"));
        }

        // Source: AlertDialog.kt, AlertDialogContent: DialogTokens.HeadlineFont (HeadlineSmall) in HeadlineColor
        // (OnSurface), TitlePadding (16 dp) below, at the start, or centred when there is an icon.
        parts.Add(Text(title).TextStyle(MaterialTypography.HeadlineSmall).Foreground(MaterialColors.OnSurface).Wrap()
            .Padding(new Insets(0, 0, 0, 16))
            .AlignSelf(icon is null ? Align.Start : Align.Center).TestId("material-dialog-title"));
        // Source: AlertDialog.kt, AlertDialogContent: DialogTokens.SupportingTextFont (BodyMedium) in SupportingTextColor
        // (OnSurfaceVariant), AlertDialogDefaults.textPadding (24 dp with touch sizing) below, at the start.
        parts.Add(Stack(content).TextStyle(MaterialTypography.BodyMedium).Foreground(MaterialColors.OnSurfaceVariant)
            .Padding(new Insets(0, 0, 0, 24))
            .AlignSelf(Align.Start).TestId("material-dialog-text"));
        // Source: AlertDialog.kt, AlertDialogContent: the buttons at the end.
        parts.Add(new MaterialDialogButtons(confirm, dismiss).AlignSelf(Align.End).TestId("material-dialog-buttons"));
        // Source: AlertDialog.kt, DialogMinWidth (280 dp) and DialogMaxWidth (560 dp); DialogTokens.ContainerShape
        // (CornerExtraLarge, 28 dp).
        return Column(parts.ToArray()).Padding(24)
            .MinWidth(280).MaxWidth(560).CornerRadius(28)
            .Elevation(MaterialDialog.ContainerElevation);
    }

    /// <summary>The full-screen dialog's surface: its title, its content in a scrolling column, and its actions.</summary>
    // Ours: androidx.compose.material3 has no full-screen dialog, so nothing here is taken from it. The title bar and the
    // action bar are 56 dp rows pinned above and below a content column that scrolls between them; the column and both
    // bars are at most 560 dp wide and centred, so a wide window does not stretch a form across itself. The title is
    // TitleLarge, the style the reference gives a top app bar's title, and the actions are the caller's, dismiss before
    // confirm, at the end.
    private static Node FullScreenBody(string title, Node content, Node confirm, Node? dismiss)
    {
        Node header = Text(title).TextStyle(MaterialTypography.TitleLarge);
        Node actions = dismiss is null
            ? Row(Spacer(), confirm).AlignItems(Align.Center)
            : Row(Spacer(), dismiss, confirm).Gap(8).AlignItems(Align.Center);
        return Column(
            header.MaxWidth(560).Height(56).Padding(new Insets(24, 0, 24, 0)).AlignSelf(Align.Center),
            ScrollView(content, ScrollAxes.Vertical).Grow().MaxWidth(560).MaxHeight(560)
                .AlignSelf(Align.Center).TestId("material-dialog-scroll"),
            actions.MaxWidth(560).Height(56).Padding(new Insets(24, 0, 24, 0)).AlignSelf(Align.Center))
            .Gap(8).Padding(24).AlignItems(Align.Stretch);
    }

    /// <summary>
    /// A basic dialog's buttons, from AlertDialog.kt's <c>AlertDialogFlowRow</c>: side by side with the confirm button
    /// last, or, when they do not fit, one under the other with the confirm button first, at the end either way.
    /// </summary>
    private sealed class MaterialDialogButtons : Layout
    {
        // Source: AlertDialog.kt, ButtonsMainAxisSpacing: 8.dp.
        private const float MainAxisSpacing = 8;

        // Source: AlertDialog.kt, AlertDialogImpl: crossAxisSpacing = (ButtonsCrossAxisSpacing - buttonPaddingFromMICS)
        // .coerceIn(0.dp, ButtonsCrossAxisSpacing), where ButtonsCrossAxisSpacing is 8 dp and buttonPaddingFromMICS is
        // the 48 dp minimum interactive size less ButtonDefaults.MinHeight (40 dp): nothing is added between stacked
        // buttons, because their 48 dp targets already leave 8 dp between their 40 dp containers. A Material button
        // here is laid out as its 48 dp target too.
        private const float CrossAxisSpacing = 0;

        public MaterialDialogButtons(Node confirm, Node? dismiss)
        {
            // The confirm button is the first child, as in the reference, so focus reaches it first.
            AddChild(confirm);
            if (dismiss is not null)
                AddChild(dismiss);
        }

        /// <inheritdoc/>
        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            // Each button is measured once, at its own width up to the row's.
            var loose = new Constraints(0, constraints.MaxWidth, 0, float.PositiveInfinity);
            Size confirm = children[0].Measure(loose);
            if (children.Count == 1)
            {
                children[0].Place(0, 0);
                return constraints.Constrain(confirm);
            }

            Size dismiss = children[1].Measure(loose);
            if (confirm.Width + MainAxisSpacing + dismiss.Width <= constraints.MaxWidth)
            {
                // Source: AlertDialogFlowRow: the row runs against the layout direction, so the first child, confirm,
                // is at the end and dismiss before it. FlowRow aligns a line's children to its top.
                children[1].Place(0, 0);
                children[0].Place(dismiss.Width + MainAxisSpacing, 0);
                return constraints.Constrain(new Size(confirm.Width + MainAxisSpacing + dismiss.Width,
                    Math.Max(confirm.Height, dismiss.Height)));
            }

            // Stacked: confirm above dismiss, each line starting at the end edge.
            float width = Math.Max(confirm.Width, dismiss.Width);
            children[0].Place(width - confirm.Width, 0);
            children[1].Place(width - dismiss.Width, confirm.Height + CrossAxisSpacing);
            return constraints.Constrain(new Size(width, confirm.Height + CrossAxisSpacing + dismiss.Height));
        }
    }

    /// <summary>True until closing begins. The dialog remains modal until its exit finishes.</summary>
    public bool IsOpen => !_closed && !_closing;

    internal void Show()
    {
        if (_host.Clock.ReducesMotion)
            _progress.SnapTo(1);
        _host.ShowOverlay(_overlay, modal: true);
        _focusInitial();
        if (!_host.Clock.ReducesMotion)
            _ = _progress.AnimateTo(1, MaterialMotion.SpatialDefault);
    }

    /// <summary>Starts closing the dialog without invoking its dismiss callback.</summary>
    public void Close() => BeginClose(false);
    /// <summary>Starts closing the dialog and invokes the dismiss callback once after focus is restored.</summary>
    public void Dismiss() => BeginClose(true);

    /// <summary>The backdrop is the dialog's light-dismiss target when the caller asked for one.</summary>
    private void DismissFromBackdrop()
    {
        if (_dismissOnClickOutside)
            RequestDismiss();
    }
    private void RequestDismiss()
    {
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
        _ = _progress.AnimateTo(1, MaterialMotion.SpatialDefault);
        _focusInitial();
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
        bool done = await _progress.AnimateTo(0, MaterialMotion.SpatialDefault);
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
        _host.RemoveOverlay(_overlay);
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
