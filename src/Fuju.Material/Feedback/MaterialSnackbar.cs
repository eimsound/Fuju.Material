using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material 3 snackbar display and its single-message host.</summary>
public sealed class MaterialSnackbarHost : Layout
{
    // Source: SnackbarHost.kt fades and scales from 80%. Fuju's enter/exit API accepts timed curves.
    private static readonly MotionToken SpatialEnter = MotionToken.Define(new Motion(MaterialMotion.Short4, MaterialMotion.StandardDecelerate));
    private static readonly MotionToken SpatialExit = MotionToken.Define(new Motion(MaterialMotion.Short3, MaterialMotion.StandardAccelerate));
    private static readonly Motion Fade = new(MaterialMotion.Short2, Easing.Linear);
    private readonly Queue<Request> _pending = new();
    private readonly Signal<Request?> _current = new(null);
    private WindowHost? _window;
    private readonly Timeout _timeout;

    /// <summary>Creates a host that can be placed in a window's root layout.</summary>
    public MaterialSnackbarHost()
    {
        _timeout = new Timeout(this);
        AddChild(Dynamic(BuildSurface));
    }

    /// <summary>Queues a message and completes with the action or dismissal outcome.</summary>
    /// <param name="message">The message to announce and display.</param>
    /// <param name="actionLabel">Optional action button label.</param>
    /// <param name="onAction">Optional callback for host actions; even without a callback, activating the host's action completes as <see cref="MaterialSnackbarResult.ActionPerformed"/>.</param>
    /// <param name="duration">Display duration. Omit for four seconds without an action and indefinitely with one.</param>
    /// <param name="withDismissAction">Shows an accessible close button, recommended for indefinite messages.</param>
    /// <param name="actionOnNewLine">Places the action and close affordance on a second line instead of beside the message.</param>
    /// <remarks>Call <see cref="Show"/> and <see cref="Dismiss"/> on the window's UI thread.</remarks>
    public Task<MaterialSnackbarResult> Show(string message, string? actionLabel = null, Action? onAction = null,
        TimeSpan? duration = null, bool withDismissAction = false, bool actionOnNewLine = false)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (actionLabel is not null && string.IsNullOrWhiteSpace(actionLabel))
            throw new ArgumentException("The action label cannot be empty.", nameof(actionLabel));
        if (actionLabel is null && onAction is not null)
            throw new ArgumentException("An action callback requires an action label.", nameof(onAction));
        if (duration is { } value && value <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(duration), "A finite duration must be positive.");

        // Source: pinned SnackbarHost.kt SnackbarDuration.Short; its ordinary short-message duration is 4000 ms.
        TimeSpan? timeout = duration ?? (actionLabel is null ? TimeSpan.FromMilliseconds(4000) : null);
        var request = new Request(message, actionLabel, onAction, timeout, withDismissAction, actionOnNewLine);
        _pending.Enqueue(request);
        ShowNext();
        return request.Completion.Task;
    }

    /// <summary>Dismisses the current message and advances the queue. Call on the window's UI thread.</summary>
    public void Dismiss() => Finish(MaterialSnackbarResult.Dismissed);

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        var childConstraints = new Constraints(0, Math.Max(0, constraints.MaxWidth - 32), 0, constraints.MaxHeight);
        Size natural = default;
        for (int i = 0; i < children.Count; i++)
        {
            Size child = children[i].Measure(childConstraints);
            natural = new Size(Math.Max(natural.Width, child.Width), Math.Max(natural.Height, child.Height));
        }
        Size size = constraints.Constrain(new Size(
            float.IsFinite(constraints.MaxWidth) ? constraints.MaxWidth : natural.Width + (children.Count == 0 ? 0 : 32),
            float.IsFinite(constraints.MaxHeight) ? constraints.MaxHeight : natural.Height + (children.Count == 0 ? 0 : 24)));
        for (int i = 0; i < children.Count; i++)
        {
            LayoutChild child = children[i];
            // Outgoing surfaces keep their position beneath the next request during the fade.
            Size measured = child.Size;
            child.Place((size.Width - measured.Width) / 2, Math.Max(0, size.Height - measured.Height - 24));
        }
        return size;
    }

    /// <inheritdoc/>
    protected override void OnMount()
    {
        _window = WindowHost;
        if (_current.Peek() is { } current)
        {
            if (current.Duration is { } duration && _window is { IsShowing: true } window)
                window.WakeAt(_timeout, window.Clock.Now + duration);
            _window?.Announce(current.Message, LiveRegion.Polite);
        }
        else
            ShowNext();
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        _window?.CancelWake(_timeout);
        _window?.Clock.Remove(_timeout);
        _window = null;
        _current.Peek()?.Completion.TrySetResult(MaterialSnackbarResult.Dismissed);
        _current.Value = null;
        while (_pending.TryDequeue(out Request? request))
            request.Completion.TrySetResult(MaterialSnackbarResult.Dismissed);
    }

    private void ShowNext()
    {
        if (_current.Peek() is not null || !_pending.TryDequeue(out Request? request))
            return;
        _current.Value = request;
        _window?.Announce(request.Message, LiveRegion.Polite);
        if (request.Duration is { } duration && _window is { IsShowing: true } window)
            window.WakeAt(_timeout, window.Clock.Now + duration);
    }

    private Node? BuildSurface()
    {
        if (_current.Value is not { } request)
            return null;
        return MaterialSnackbar.Create(request.Message, request.ActionLabel,
                request.ActionLabel is null ? null : () => FinishRequest(request, MaterialSnackbarResult.ActionPerformed),
                request.WithDismissAction ? () => FinishRequest(request, MaterialSnackbarResult.Dismissed) : null,
                request.ActionOnNewLine)
            .Enter(static s => s.Opacity(0).Scale(0.8f), SpatialEnter)
            .Exit(static s => s.Opacity(0).Scale(0.8f), SpatialExit)
            .EnterTiming(StyleProperties.Opacity, Fade)
            .ExitTiming(StyleProperties.Opacity, Fade);
    }

    private void FinishRequest(Request request, MaterialSnackbarResult result)
    {
        if (ReferenceEquals(_current.Peek(), request))
            Finish(result);
    }

    private void Finish(MaterialSnackbarResult result)
    {
        Request? done = _current.Peek();
        if (done is null)
            return;
        _window?.CancelWake(_timeout);
        _window?.Clock.Remove(_timeout);
        _current.Value = null;
        try
        {
            if (result == MaterialSnackbarResult.ActionPerformed)
                done.OnAction?.Invoke();
        }
        finally
        {
            done.Completion.TrySetResult(result);
            ShowNext();
        }
    }

    private sealed record Request(string Message, string? ActionLabel, Action? OnAction, TimeSpan? Duration,
        bool WithDismissAction, bool ActionOnNewLine)
    {
        public TaskCompletionSource<MaterialSnackbarResult> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private sealed class Timeout(MaterialSnackbarHost owner) : IAnimator
    {
        public bool Tick(TimeSpan now, bool reduceMotion)
        {
            owner.Finish(MaterialSnackbarResult.Dismissed);
            return false;
        }
    }
}

/// <summary>The way a snackbar request completed.</summary>
public enum MaterialSnackbarResult : byte
{
    /// <summary>The message was dismissed by its timeout, close affordance, or host disposal.</summary>
    Dismissed,
    /// <summary>The message action was activated.</summary>
    ActionPerformed,
}

/// <summary>Builds the pinned Material 3 snackbar visual with its message and optional actions.</summary>
public static class MaterialSnackbar
{
    /// <summary>Creates a Material snackbar. Actions are inline by default and keyboard-operable.</summary>
    /// <remarks>Call this method on the window's UI thread when the returned node is mounted or updated.</remarks>
    internal static Node Create(string message, string? actionLabel = null, Action? onAction = null,
        Action? onDismiss = null, bool actionOnNewLine = false)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (actionLabel is not null && string.IsNullOrWhiteSpace(actionLabel))
            throw new ArgumentException("The action label cannot be empty.", nameof(actionLabel));
        if (actionLabel is null && onAction is not null)
            throw new ArgumentException("An action callback requires an action label.", nameof(onAction));
        if (actionLabel is not null && onAction is null)
            throw new ArgumentNullException(nameof(onAction), "A standalone snackbar action needs a callback.");

        Node text = Text(message).TextStyle(MaterialTypography.BodyMedium).Foreground(MaterialColors.InverseOnSurface)
            .Wrap().Semantics(s => s.LiveRegion(LiveRegion.Polite, atomic: true));
        var actions = new List<Node>(2);
        if (actionLabel is { } label)
            actions.Add(ActionButton(label, onAction!, MaterialColors.InversePrimary));
        if (onDismiss is not null)
            actions.Add(DismissButton(onDismiss));

        // Source: Snackbar.kt OneRowSnackbar: 16 dp leading inset, 8 dp end inset when dismiss is present,
        // 8 dp extra at the text end otherwise. The inline row constrains text before its actions in RTL and LTR.
        Insets contentInsets = new(16, 0, actions.Count == 0 ? 16 : onDismiss is null ? 16 : 0, 0);
        Node body;
        if (actionOnNewLine && actions.Count > 0)
        {
            Node actionRow = Row(actions.ToArray()).Gap(0).AlignItems(Align.Center)
                .AlignSelf(Align.End).Padding(new Insets(0, 0, onDismiss is null ? 8 : 0, 0));
            body = Column(text.Padding(new Insets(0, 14)), actionRow).Padding(contentInsets);
        }
        else
        {
            text.Grow();
            Node[] children = actions.Count == 0 ? [text] : [text, .. actions];
            body = Row(children).AlignItems(Align.Center).Padding(contentInsets).MinHeight(48);
        }

        // Source: SnackbarTokens.kt single-line (48 dp) and two-line (68 dp) minimum heights.
        return Column(body).Background(MaterialColors.InverseSurface).Foreground(MaterialColors.InverseOnSurface)
            .CornerRadius(MaterialCorners.ExtraSmall).Style(MaterialSnackbarStyles.Surface)
            .Width(float.PositiveInfinity).MinHeight(actionOnNewLine && actions.Count > 0 ? 68 : 48);
    }

    private static Node ActionButton(string label, Action onAction, ColorToken color)
    {
        Node content = Stack(Text(label).TextStyle(MaterialTypography.LabelLarge).Foreground(color))
            .AlignItems(Align.Center).Padding(new Insets(8, 0)).MinHeight(48).MinWidth(48);
        Node button = new MaterialRipple(color, MaterialCorners.Full) { FocusIndicator = MaterialFocusIndicator.InsetRing }
            .Wrap(content).Clickable(onAction).Role(SemanticRole.Button).AccessibleName(label).ClicksOnEnter();
        return button;
    }

    private static Node DismissButton(Action onDismiss)
    {
        Node content = Stack(Text("×").TextStyle(MaterialTypography.TitleLarge).Foreground(MaterialColors.InverseOnSurface))
            .Width(48).Height(48).AlignItems(Align.Center);
        return new MaterialRipple(MaterialColors.InverseOnSurface, MaterialCorners.Full)
            { FocusIndicator = MaterialFocusIndicator.InsetRing }
            .Wrap(content).Clickable(onDismiss).Role(SemanticRole.Button).AccessibleName("Dismiss").ClicksOnEnter();
    }
}

/// <summary>The shared surface style of a Material snackbar.</summary>
public static class MaterialSnackbarStyles
{
    private static Style? s_surface;

    // Source: SnackbarTokens.ContainerElevation is level 3 (6 dp). Ours: desktop shadow approximation.
    /// <summary>The snackbar's surface: the inverse-surface background and the level-3 shadow.</summary>
    public static Style Surface => s_surface ??= BuildSurface();

    private static Style BuildSurface()
    {
        var shadow = new Elevation(
            new Shadow(0, 2, new Color(0, 0, 0, 0.30f)), // Ours: ambient shadow approximation.
            new Shadow(1, 3, new Color(0, 0, 0, 0.15f))); // Ours: directional shadow approximation.
        var style = new Style().Shadow(shadow);
        style.Freeze();
        return style;
    }
}
