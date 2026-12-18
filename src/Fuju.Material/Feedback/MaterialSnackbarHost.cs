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
    // Source: SnackbarHost.kt, FadeInFadeOutWithScale: the snackbar scales between 0.8 and 1 on FastSpatial and fades on
    // FastEffects. Ours: Fuju's Enter and Exit, which keep the outgoing snackbar in the tree until it has left, take a
    // timed motion and no spring, so the same two targets run on 200 ms in, 150 ms out and a 100 ms fade.
    private static readonly MotionToken SpatialEnter = MotionToken.Define(new Motion(MaterialMotion.Short4, MaterialMotion.StandardDecelerate));
    private static readonly MotionToken SpatialExit = MotionToken.Define(new Motion(MaterialMotion.Short3, MaterialMotion.StandardAccelerate));
    private static readonly Motion Fade = new(MaterialMotion.Short2, Easing.Linear);
    private readonly Queue<Request> _pending = new();
    private readonly Signal<Request?> _current = new(null);
    private WindowHost? _window;
    private readonly Timeout _timeout;
    private Inbox<Request>? _withdrawals;
    private int _uiThread;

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
    /// <param name="colors">The colour roles, or <see langword="null"/> for the inverse-surface defaults.</param>
    /// <param name="cancellationToken">Withdraws this request: a queued one is never shown and a shown one is hidden at
    /// once, and the task is cancelled. A cancellation after the request has ended does nothing.</param>
    /// <remarks>
    /// Call <see cref="Show"/> and <see cref="Dismiss"/> on the window's UI thread. A token cancelled on another thread is
    /// handled on the thread <see cref="Show"/> was called on.
    /// Source: SnackbarHost.kt, SnackbarHostState.showSnackbar: cancelling the calling coroutine removes the request,
    /// shown or not.
    /// </remarks>
    public Task<MaterialSnackbarResult> Show(string message, string? actionLabel = null, Action? onAction = null,
        TimeSpan? duration = null, bool withDismissAction = false, bool actionOnNewLine = false,
        MaterialSnackbarColors? colors = null, CancellationToken cancellationToken = default)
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
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled<MaterialSnackbarResult>(cancellationToken);
        var request = new Request(message, actionLabel, onAction, timeout, withDismissAction, actionOnNewLine, colors);
        // Queued before the token is registered: a token cancelled in between runs the callback inline here, and the
        // withdrawal must find the request to take it out.
        _pending.Enqueue(request);
        if (cancellationToken.CanBeCanceled)
        {
            // The token may be cancelled on any thread; the request is withdrawn on the thread Show was called on, the
            // window's, through an inbox there. The inbox lives in the host's own scope, not in the scope of whichever
            // caller first passed a token, which can end long before the host does.
            _withdrawals ??= new Scope(null, this).Run(() => new Inbox<Request>(Withdraw));
            _uiThread = Environment.CurrentManagedThreadId;
            request.Cancellation = cancellationToken.Register(static state =>
            {
                var (host, withdrawn) = ((MaterialSnackbarHost, Request))state!;
                if (Environment.CurrentManagedThreadId == host._uiThread)
                    host.Withdraw(withdrawn);
                else
                    host._withdrawals!.Send(withdrawn);
            }, (this, request));
        }

        ShowNext();
        return request.Completion.Task;
    }

    /// <summary>Takes a cancelled request out of the queue, or off the screen, and cancels its task.</summary>
    private void Withdraw(Request request)
    {
        if (request.Completion.Task.IsCompleted)
            return;
        if (ReferenceEquals(_current.Peek(), request))
        {
            _timeout.Cancel();
            _current.Value = null;
        }
        else
        {
            int count = _pending.Count;
            for (int i = 0; i < count; i++)
            {
                Request next = _pending.Dequeue();
                if (!ReferenceEquals(next, request))
                    _pending.Enqueue(next);
            }
        }

        request.Complete(null);
        ShowNext();
    }

    /// <summary>Dismisses the current message and advances the queue. Call on the window's UI thread.</summary>
    public void Dismiss() => Finish(MaterialSnackbarResult.Dismissed);

    // Source: Snackbar.kt, Snackbar(snackbarData): modifier.padding(12.dp) around the snackbar.
    private const float Inset = 12;

    /// <inheritdoc/>
    // Ours: the host fills the page to align its children. Only the message surface and its
    // controls take input. The space around them must leave the underlying page interactive.
    protected override bool HitsContent(float x, float y) => false;

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        var childConstraints = new Constraints(0, Math.Max(0, constraints.MaxWidth - (2 * Inset)), 0,
            Math.Max(0, constraints.MaxHeight - (2 * Inset)));
        Size natural = default;
        for (int i = 0; i < children.Count; i++)
        {
            Size child = children[i].Measure(childConstraints);
            natural = new Size(Math.Max(natural.Width, child.Width), Math.Max(natural.Height, child.Height));
        }
        Size size = constraints.Constrain(new Size(
            float.IsFinite(constraints.MaxWidth) ? constraints.MaxWidth : natural.Width + (children.Count == 0 ? 0 : 2 * Inset),
            float.IsFinite(constraints.MaxHeight) ? constraints.MaxHeight : natural.Height + (children.Count == 0 ? 0 : 2 * Inset)));
        for (int i = 0; i < children.Count; i++)
        {
            LayoutChild child = children[i];
            // Ours: the reference's host is placed by its Scaffold, at the bottom centre; a host on its own does the
            // same. Outgoing surfaces keep their position beneath the next request during the fade.
            Size measured = child.Size;
            child.Place((size.Width - measured.Width) / 2, Math.Max(0, size.Height - measured.Height - Inset));
        }
        return size;
    }

    /// <inheritdoc/>
    protected override void OnMount()
    {
        _window = WindowHost;
        if (_current.Peek() is { } current)
        {
            Present(current);
        }
        else
            ShowNext();
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        _timeout.Cancel();
        _window = null;
        _current.Peek()?.Complete(MaterialSnackbarResult.Dismissed);
        _current.Value = null;
        while (_pending.TryDequeue(out Request? request))
            request.Complete(MaterialSnackbarResult.Dismissed);
    }

    private void ShowNext()
    {
        if (_current.Peek() is not null || !_pending.TryDequeue(out Request? request))
            return;
        _current.Value = request;
        Present(request);
    }

    private void Present(Request request)
    {
        if (_window is not { } window)
            return;
        window.Announce(request.Message, LiveRegion.Polite);
        if (request.Duration is { } duration)
            _timeout.Start(window, duration);
    }

    private Node? BuildSurface()
    {
        if (_current.Value is not { } request)
            return null;
        return MaterialSnackbar.Create(request.Message, request.ActionLabel,
                request.ActionLabel is null ? null : () => FinishRequest(request, MaterialSnackbarResult.ActionPerformed),
                request.WithDismissAction ? () => FinishRequest(request, MaterialSnackbarResult.Dismissed) : null,
                request.ActionOnNewLine, request.Colors)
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
        _timeout.Cancel();
        _current.Value = null;
        try
        {
            if (result == MaterialSnackbarResult.ActionPerformed)
                done.OnAction?.Invoke();
        }
        finally
        {
            done.Complete(result);
            ShowNext();
        }
    }

    private sealed record Request(string Message, string? ActionLabel, Action? OnAction, TimeSpan? Duration,
        bool WithDismissAction, bool ActionOnNewLine, MaterialSnackbarColors? Colors)
    {
        public TaskCompletionSource<MaterialSnackbarResult> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public CancellationTokenRegistration Cancellation { get; set; }

        /// <summary>Completes the task with <paramref name="result"/>, or cancels it, and lets go of the token.</summary>
        public void Complete(MaterialSnackbarResult? result)
        {
            Cancellation.Dispose();
            if (result is { } value)
                Completion.TrySetResult(value);
            else
                Completion.TrySetCanceled();
        }
    }

    private sealed class Timeout(MaterialSnackbarHost owner) : MaterialDelay
    {
        protected override void Elapsed() => owner.Finish(MaterialSnackbarResult.Dismissed);
    }
}
