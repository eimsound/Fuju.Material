using Fuju.Animation;

namespace Fuju.Material;

/// <summary>A one-shot wait dated from the first frame after the request.</summary>
/// <remarks>
/// Ours: the previous frame may be long past when a window has been idle. Start on a fresh frame,
/// then sleep until the deadline. This also works while a popup has no platform window yet.
/// </remarks>
internal abstract class MaterialDelay : IAnimator
{
    private WindowHost? _window;
    private TimeSpan? _start;

    internal void Start(WindowHost window, TimeSpan delay)
    {
        Cancel();
        _window = window;
        _start = delay;
        window.Clock.Add(this);
    }

    internal void Cancel()
    {
        if (_window is not { } window)
            return;
        window.CancelWake(this);
        window.Clock.Remove(this);
        _window = null;
        _start = null;
    }

    protected abstract void Elapsed();

    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        if (_window is not { } window)
            return false;
        if (_start is null)
        {
            _window = null;
            Elapsed();
            // The callback can start the next wait in a queue on this very frame.
            if (!ReferenceEquals(_window, window))
                return false;
        }
        if (_start is { } delay)
        {
            _start = null;
            window.WakeAt(this, now + delay);
        }
        return false;
    }
}
