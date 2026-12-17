// Adapted from Scrollbar.kt, Copyright 2026 The Android Open Source Project,
// licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>A visual scrollbar. The scroller underneath keeps all pointer and keyboard interaction.</summary>
public sealed class MaterialScrollbarNode : Node, IAnimator
{
    private readonly ColorToken? _thumbColor, _trackColor;
    private readonly float _thickness, _minLength, _maxFraction, _mainInset, _crossInset;
    private readonly bool _fade;
    private readonly TimeSpan _duration, _delay;
    private Effect? _watch;
    private float _lastOffset;
    private bool _pending;
    private TimeSpan _start;

    internal MaterialScrollbarNode(Scroller state, Orientation orientation, ColorToken? thumbColor, ColorToken? trackColor,
        float thickness, float thumbMinLength, float thumbMaxLengthFraction, bool isFadeEnabled,
        int fadeDurationMillis, int fadeDelayMillis, float mainAxisTrackInset, float crossAxisTrackInset)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (orientation is not (Orientation.Vertical or Orientation.Horizontal))
            throw new ArgumentOutOfRangeException(nameof(orientation));
        // Source: Scrollbar.kt, nonInteractiveScrollbar. Ours: keep undefined dimensions and negative
        // times out of the painter and the window clock as well.
        if (thumbMaxLengthFraction is not (>= 0 and <= 1))
            throw new ArgumentOutOfRangeException(nameof(thumbMaxLengthFraction));
        if (!float.IsFinite(thickness) || thickness <= 0)
            throw new ArgumentOutOfRangeException(nameof(thickness));
        if (!float.IsFinite(thumbMinLength) || thumbMinLength < 0)
            throw new ArgumentOutOfRangeException(nameof(thumbMinLength));
        if (!float.IsFinite(mainAxisTrackInset) || mainAxisTrackInset < 0)
            throw new ArgumentOutOfRangeException(nameof(mainAxisTrackInset));
        if (!float.IsFinite(crossAxisTrackInset) || crossAxisTrackInset < 0)
            throw new ArgumentOutOfRangeException(nameof(crossAxisTrackInset));
        ArgumentOutOfRangeException.ThrowIfNegative(fadeDurationMillis);
        ArgumentOutOfRangeException.ThrowIfNegative(fadeDelayMillis);

        State = state;
        Orientation = orientation;
        _thumbColor = thumbColor;
        _trackColor = trackColor;
        _thickness = thickness;
        _minLength = thumbMinLength;
        _maxFraction = thumbMaxLengthFraction;
        _mainInset = mainAxisTrackInset;
        _crossInset = crossAxisTrackInset;
        _fade = isFadeEnabled;
        _duration = TimeSpan.FromMilliseconds(fadeDurationMillis);
        _delay = TimeSpan.FromMilliseconds(fadeDelayMillis);
        // Ours: allow either or both axes over the same scroller in a Stack without changing the
        // scroller's measure or exposing an inert second control to assistive technology.
        this.AlignSelf(Align.Stretch).AccessibilityHidden();
    }

    /// <summary>The scroll view or virtual list whose position this bar represents.</summary>
    public Scroller State { get; }

    /// <summary>The axis along which the thumb travels.</summary>
    public Orientation Orientation { get; }

    private bool Vertical => Orientation == Orientation.Vertical;
    private float Offset => Vertical ? State.ScrollOffset.Y : State.ScrollOffset.X;
    private float Viewport => Vertical ? State.ViewportSize.Height : State.ViewportSize.Width;
    private float Content => Vertical ? State.ContentSize.Height : State.ContentSize.Width;

    internal float FadeAlpha { get; private set; }

    /// <inheritdoc/>
    protected override bool HitsContent(float x, float y) => false;

    /// <inheritdoc/>
    protected override void OnMount()
    {
        // Source: NonInteractiveScrollbarNode.onAttach. Restoring a scrolled page is not a scroll.
        _lastOffset = Reactive.Untracked(() => Offset);
        FadeAlpha = _fade ? 0 : 1;
        _watch = Effect.Start(Update);
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        _watch?.Dispose();
        _watch = null;
        Cancel();
    }

    private void Cancel()
    {
        _pending = false;
        WindowHost?.CancelWake(this);
        WindowHost?.Clock.Remove(this);
    }

    private void Update()
    {
        // Source: NonInteractiveScrollbarNode.draw. Only a change of offset on this axis extends
        // the visible interval. A different content estimate still needs a new thumb length.
        float offset = Offset;
        bool moved = offset != _lastOffset;
        _lastOffset = offset;
        bool fits = Content <= Viewport || Viewport <= 0;
        if (_fade && fits)
        {
            Cancel();
            FadeAlpha = 0;
        }
        else if (_fade && moved && WindowHost is { } host)
        {
            host.CancelWake(this);
            FadeAlpha = 1;
            _pending = true;
            host.Clock.Add(this);
        }
        InvalidatePaint();
    }

    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        // Ours: date the last movement on its frame, including after an idle window. Sleep for
        // the idle delay instead of requesting frames throughout it.
        if (_pending)
        {
            _pending = false;
            _start = now + _delay;
            if (_delay > TimeSpan.Zero)
            {
                WindowHost?.WakeAt(this, _start);
                return false;
            }
        }
        // Source: Scrollbar.kt, tween(fadeDurationMillis), FastOutSlowInEasing.
        FadeAlpha = reduceMotion || _duration == TimeSpan.Zero || !IsEffectivelyVisible
            ? 0 : 1 - MaterialMotion.Legacy.Evaluate((float)((now - _start) / _duration));
        InvalidatePaint();
        return FadeAlpha > 0;
    }

    // Source: Scrollbar.kt, NonInteractiveScrollbarNode.draw. Offset is logical on both axes.
    internal (Rect Track, Rect Thumb) Geometry()
    {
        float viewport = Viewport, content = Content;
        float length = (Vertical ? Bounds.Height : Bounds.Width) - 2 * _mainInset;
        float across = (Vertical ? Bounds.Width : Bounds.Height) - _crossInset;
        if (viewport <= 0 || content <= viewport || length <= 0 || length < _minLength || across <= 0)
            return default;

        // Ours: in a very short viewport the minimum can exceed the fractional cap. The minimum
        // wins whenever it still fits the track.
        float thumb = Math.Clamp(length * (viewport / content), _minLength, Math.Max(_minLength, length * _maxFraction));
        float distance = Math.Clamp(Offset / (content - viewport), 0, 1) * (length - thumb);
        float thickness = Math.Min(_thickness, across);
        if (Vertical)
        {
            float x = IsRightToLeft ? _crossInset : across - thickness;
            return (new Rect(x, _mainInset, thickness, length), new Rect(x, _mainInset + distance, thickness, thumb));
        }
        float y = across - thickness;
        float start = IsRightToLeft ? Bounds.Width - _mainInset - thumb - distance : _mainInset + distance;
        return (new Rect(_mainInset, y, length, thickness), new Rect(start, y, thumb, thickness));
    }

    /// <inheritdoc/>
    protected override void PaintContent(PaintContext context)
    {
        if (FadeAlpha <= 0)
            return;
        var (track, thumb) = Geometry();
        if (track.Width <= 0 || track.Height <= 0)
            return;
        // Source: NonInteractiveScrollbarDefaults.thumbColor and NonInteractiveScrollbarNode.draw.
        if (_trackColor is { } role)
        {
            Color fill = context.Theme.Get(role);
            context.FillRect(track, fill.WithAlpha(fill.A * FadeAlpha));
        }
        Color color = _thumbColor is { } token ? context.Theme.Get(token)
            : context.Theme.Get(MaterialColors.Outline).WithAlpha(MaterialScrollbarDefaults.ThumbOpacity);
        context.FillQuad(thumb, color.WithAlpha(color.A * FadeAlpha), default, default, new CornerRadii(_thickness / 2));
    }
}
