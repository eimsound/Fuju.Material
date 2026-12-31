using System.Numerics;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;


/// <summary>
/// Paints the track the way Compose Material 3's default track does: the track breaks off 8 dp short of each handle, so
/// the surface shows through the gap, and its ends facing a handle take the 2 dp inside corner; a centred track also
/// breaks off 6 dp from the centre on the side the handle is not on. The handles are painted here too, so one picture
/// cannot show a handle and a track taken from different values.
/// </summary>
internal sealed class MaterialSliderTrack : Node, IAnimator
{
    private readonly Action _onFrame;
    private Track _positions;
    private AnimationClock? _clock;
    private readonly Func<int> _steps;
    private readonly Func<bool> _range;
    private readonly Func<bool> _vertical;
    private readonly Func<bool> _topToBottom;
    private readonly Func<bool> _centered;
    private readonly Func<MaterialSliderMetrics> _metrics;
    private readonly Func<MaterialSliderIconStyle> _iconStyle;
    private readonly Func<VectorPath?> _insetIconForCurrentValue;

    public MaterialSliderTrack(Action onFrame, Func<int> steps, Func<bool> range,
        Func<bool> vertical, Func<bool> topToBottom, Func<bool>? centered, Func<MaterialSliderMetrics> metrics,
        Func<MaterialSliderIconStyle> iconStyle, Func<VectorPath?>? insetIcon = null)
    {
        _iconStyle = iconStyle;
        _insetIconForCurrentValue = insetIcon ?? (static () => null);
        _onFrame = onFrame;
        _steps = steps;
        _range = range;
        _vertical = vertical;
        _topToBottom = topToBottom;
        _centered = centered ?? (static () => false);
        _metrics = metrics;
    }

    // Source: Slider.kt, SliderImpl and RangeSliderImpl place the handles directly at their values.
    // Ours: let the handles and track travel together so a change to a shared value is easy to follow.
    // Animate distances after snapping and corner insets so even the first and last steps move continuously.
    internal void GlideTo(float start, float end)
    {
        Vector4 target = new(start, end, 0, 0);
        if (_positions.Target != target)
            Travel(target);
    }

    /// <summary>Takes hold of the handles where they show, and sends them to where a drag was pressed.</summary>
    internal void Grab(float start, float end)
    {
        _positions.Stop(); // A handle caught as it glides goes no further.
        Travel(new Vector4(start, end, 0, 0));
    }

    private void Travel(Vector4 target)
    {
        if (WindowHost is { IsShowing: true, Clock.ReducesMotion: false })
            Spring(_positions.Value, target);
        else
            SnapTo(target.X, target.Y);
    }

    /// <summary>
    /// Moves the handles by as much as their target moved: at once, so that a dragged handle keeps up with the pointer,
    /// while a glide under way goes on covering the distance that was left.
    /// </summary>
    // Ours: the least movement of a mouse makes a press a drag, so a click on the track often is one; the handle glides
    // from where it was to the pointer then too, as it does for a tap.
    internal void Follow(float start, float end)
    {
        Vector4 target = new(start, end, 0, 0);
        if (_clock is null)
            _positions.SnapTo(target);
        else if (_positions.Target != target)
            Spring(_positions.Value + (target - _positions.Target), target);
    }

    internal void SnapTo(float start, float end)
    {
        StopGlide();
        _positions.SnapTo(new Vector4(start, end, 0, 0));
    }

    private void Spring(Vector4 from, Vector4 to)
    {
        _positions.StartSpring(from, to, MaterialMotionTokens.SpatialDefault.At(this));
        _clock = WindowHost!.Clock;
        // Layout sees every slider's new value after bindings flush. This frame already paints the start.
        _positions.StartAt(_clock.Now);
        if (!_clock.IsAnimating(this))
            _clock.Add(this);
    }

    private void StopGlide()
    {
        if (_clock is null)
            return;
        _clock.Remove(this);
        _clock = null;
        _positions.SnapTo(_positions.Target);
    }

    internal (float Start, float End) Positions(float length)
    {
        float end = Math.Clamp(_positions.Value.Y, 0, length);
        return (Math.Clamp(_positions.Value.X, 0, end), end);
    }

    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        bool running = _positions.Advance(now, reduceMotion);
        if (!running)
            _clock = null;
        _onFrame();
        return running;
    }

    protected override void OnUnmount()
    {
        StopGlide();
        base.OnUnmount();
    }

    /// <summary>Whether the first handle is drawn for its value's end of the range.</summary>
    public bool PaintsFirst { get; set; }

    /// <summary>Whether a second handle is drawn for the other end.</summary>
    public bool PaintsSecond { get; set; }

    /// <summary>Whether the first handle is drawn in its narrow pressed or focused form.</summary>
    public Func<bool> FirstNarrowed { get; set; } = static () => false;

    /// <summary>Whether the second handle is drawn in its narrow pressed or focused form.</summary>
    public Func<bool> SecondNarrowed { get; set; } = static () => false;

    /// <summary>Whether the first handle has the inset focus ring around it, which also widens the gaps beside it.</summary>
    public Func<bool> FirstRinged { get; set; } = static () => false;

    /// <summary>Whether the second handle has the inset focus ring around it.</summary>
    public Func<bool> SecondRinged { get; set; } = static () => false;

    /// <summary>Runs when the slider's interaction state changes, for the parts the slider lays out from it.</summary>
    public Action? InteractionChanged { get; set; }

    /// <summary>A handle's press, focus or drag redraws the hands it draws, and tells the slider.</summary>
    protected override void OnStateSourceChanged()
    {
        base.OnStateSourceChanged();
        InvalidatePaint();
        InteractionChanged?.Invoke();
    }

    protected override Size MeasureContent(LayoutPass pass, in Constraints constraints, in Edges padding) =>
        constraints.Min;

    protected override void PaintContent(PaintContext context)
    {
        MaterialSliderMetrics metrics = _metrics();
        bool vertical = _vertical();
        bool range = _range();
        bool topToBottom = _topToBottom();
        int steps = _steps();

        float ownLength = vertical ? Bounds.Size.Height : Bounds.Size.Width;
        float ownThickness = vertical ? Bounds.Size.Width : Bounds.Size.Height;
        float length = MathF.Max(0, ownLength - MaterialSliderMetrics.HandleWidth);
        float offset = MaterialSliderMetrics.HandleWidth / 2;
        float thickness = metrics.TrackHeight;
        float cross = (ownThickness - thickness) / 2;
        bool mirrored = !vertical && IsRightToLeft;
        float corner = metrics.TrackCorner;
        var region = new Segment(offset, cross, length, thickness, vertical);

        // Source: Slider.kt, SliderDefaults.drawTrack. The track is worked out along the axis the value grows on, from 0 at
        // the range's start to the track's length, and drawn mirrored where the value grows the other way: in
        // right-to-left layout, and in a vertical slider that grows upwards (Slider.kt flips that one's canvas).
        bool centered = _centered();
        bool flipped = mirrored || (vertical && !topToBottom);
        (float valueStart, float valueEnd) = Positions(length);
        float lowAlong = flipped ? length - valueStart : valueStart;
        float highAlong = flipped ? length - valueEnd : valueEnd;
        float origin = flipped ? length : 0;
        float centre = length / 2;

        Color active = context.IsDisabled
            ? MaterialSliderTokens.Resolve(context.Theme, MaterialSliderTokens.DisabledActive, MaterialSliderTokens.DisabledActiveOpacity)
            : context.Theme.Get(MaterialSliderTokens.Active);
        Color inactive = context.IsDisabled
            ? MaterialSliderTokens.Resolve(context.Theme, MaterialSliderTokens.DisabledInactive, MaterialSliderTokens.DisabledInactiveOpacity)
            : context.Theme.Get(MaterialSliderTokens.Inactive);

        // Source: Slider.kt, TrackImpl: a gap is half the handle's width and the 6 dp space; a centred track has the
        // handle's half only on the side the handle is on, so the gap at the centre is the 6 dp alone, and a plain
        // slider has no start gap.
        // Under the inset focus ring a focused handle's gaps are 4 dp wider (insetFocusRingPadding), to hold the ring.
        bool firstRinged = PaintsFirst && FirstRinged();
        bool secondRinged = PaintsSecond && SecondRinged();
        float half = MaterialSliderMetrics.HandleWidth / 2;
        float endSpace = MaterialSliderMetrics.ThumbTrackGap
            + ((range ? secondRinged : firstRinged) ? MaterialSliderMetrics.FocusRingPadding : 0);
        float startSpace = MaterialSliderMetrics.ThumbTrackGap
            + (firstRinged ? MaterialSliderMetrics.FocusRingPadding : 0);
        float startGap = 0;
        float endGap = half + endSpace;
        if (centered)
        {
            startGap = (valueEnd > centre ? 0 : half) + startSpace;
            endGap = (valueEnd < centre ? 0 : half) + endSpace;
        }
        else if (range)
        {
            startGap = half + startSpace;
        }

        // Source: Slider.kt, drawTrack: a segment shorter than the track's corner is left out, except on CenteredTrack,
        // which enables corner shrinking for a continuous track.
        bool cornerShrinking = centered && steps == 0;
        float cornerThreshold = cornerShrinking ? 0 : corner;

        // The inactive track before the start handle of a range, or before the handle or the centre of a centred track,
        // with its stop mark.
        float adjustedEnd = centered ? MathF.Min(valueEnd, centre) : valueStart;
        if ((centered || range) && adjustedEnd > startGap + cornerThreshold)
        {
            PaintSegment(context, 0, adjustedEnd - startGap, startIsTrackEnd: true, endIsTrackEnd: false, flipped,
                inactive, region, metrics);
            PaintDot(context, flipped ? length - corner : corner, active, region);
        }

        // The inactive track after the handle, or after the centre of a centred track, with its stop mark.
        float adjustedStart = centered ? MathF.Max(valueEnd, centre) : valueEnd;
        if (adjustedStart < length - endGap - cornerThreshold)
        {
            PaintSegment(context, adjustedStart + endGap, length, startIsTrackEnd: false, endIsTrackEnd: true, flipped,
                inactive, region, metrics);
            PaintDot(context, flipped ? corner : length - corner, active, region);
        }

        // The active track: from the range's start, the start handle or the centre, to the handle.
        float activeFrom = centered
            ? adjustedEnd + (adjustedEnd < centre ? startGap : 0)
            : range ? valueStart + startGap : 0;
        float activeTo = centered
            ? adjustedStart - (adjustedStart > centre ? endGap : 0)
            : valueEnd - endGap;
        // Source: Slider.kt, drawTrack, activeTrackThreshold: the active track's start corner, which is the inside corner
        // for a centred or range track and, as the source reads, for a horizontal track in right-to-left layout.
        float activeThreshold = cornerShrinking ? 0
            : centered || range || mirrored ? MaterialSliderMetrics.InsideCorner : corner;
        if (activeTo - activeFrom > activeThreshold)
            PaintSegment(context, activeFrom, activeTo, startIsTrackEnd: !centered && !range, endIsTrackEnd: false,
                flipped, active, region, metrics);

        // The same span in drawing order, for what is laid over the track.
        float activeStart = flipped ? length - activeTo : activeFrom;
        float activeEnd = flipped ? length - activeFrom : activeTo;

        // Source: Slider.kt, drawTrack: the ticks stand on the grid inside the track's corners. The last one is where the
        // end stop mark is, and so is the first of a centred or range track; a tick inside a gap is left out.
        if (steps > 0)
        {
            // Source: Slider.kt, defaultSliderColors: a tick on the active track takes the inactive track's colour and
            // one on the inactive track the active track's.
            Color activeTick = inactive;
            Color inactiveTick = active;
            float centreGap = valueEnd > centre ? startGap : endGap;
            float handleGap = centered ? (valueEnd > centre ? endGap : startGap) : endGap;
            for (int i = 0; i <= steps + 1; i++)
            {
                if (i == steps + 1 || ((centered || range) && i == 0))
                    continue;
                float tick = MaterialSliderGeometry.Tick(i / (float)(steps + 1), length, corner);
                if ((centered && MathF.Abs(tick - centre) <= centreGap)
                    || (range && MathF.Abs(tick - valueStart) <= startGap)
                    || MathF.Abs(tick - valueEnd) <= handleGap)
                    continue;
                bool selected = tick >= activeFrom && tick <= activeTo;
                PaintDot(context, flipped ? length - tick : tick, selected ? activeTick : inactiveTick, region);
            }
        }

        Color handle = context.IsDisabled
            ? MaterialSliderTokens.ResolveHandle(context.Theme)
            : context.Theme.Get(MaterialSliderTokens.Active);
        // Each handle follows its own value, whichever side of the track right-to-left layout puts it on.
        if (PaintsFirst)
            PaintHandle(context, lowAlong, FirstNarrowed(), handle, region, metrics);
        if (PaintsSecond)
            PaintHandle(context, highAlong, SecondNarrowed(), handle, region, metrics);
        if (firstRinged)
            PaintFocusRing(context, lowAlong, region, metrics);
        if (secondRinged)
            PaintFocusRing(context, highAlong, region, metrics);

        // An inset icon sits inside the track at the end the value grows from, with a margin from the track's own end
        // and edges: a volume glyph at a slider's low end, as the official sliders page shows it. It reports the value's
        // stage (the caller picks the glyph), keeps its place, and takes the role of whatever it lies on: OnPrimary over
        // the active track or a handle that has arrived, OnSecondaryContainer on the inactive track.
        MaterialSliderIconStyle style = _iconStyle();
        if (_insetIconForCurrentValue() is { } inset && !range && !_centered() && style.Size > 0)
        {
            // The caller's margin is the distance from the track's own end; the glyph keeps a smaller margin from the
            // track's edges so that a large end margin moves the icon without shrinking it.
            float size = MathF.Min(style.Size, thickness - (2 * style.EdgeMargin));
            if (size >= style.MinimumSize)
            {
                float margin = style.Margin;
                float direction = origin <= 0.01f ? 1 : -1;
                float startEdge = origin + (direction * margin);
                float left = MathF.Min(startEdge, startEdge + (direction * size));
                float across = cross + ((thickness - size) / 2);
                float middle = left + (size / 2);
                // Whatever direction layout draws it in, the icon lies under the fill when its middle is inside the active
                // segment's own span, which is already in drawing order.
                bool underFill = middle >= activeStart - 0.01f && middle <= activeEnd + 0.01f;
                // A handle standing on the icon counts as well, so the glyph never sits unreadable under one.
                float reach = (size / 2) + (MaterialSliderMetrics.HandleWidth / 2);
                bool underHandle = MathF.Abs(lowAlong - middle) <= reach || MathF.Abs(highAlong - middle) <= reach;
                // Ours: the reference has no inset icon, so its disabled ink follows the package's disabled content — the
                // on-surface role at the 38 percent the disabled track and handle use, not the 12 percent of a track.
                Color ink = context.IsDisabled
                    ? active
                    : context.Theme.Get(underFill || underHandle ? MaterialColors.OnPrimary : MaterialColors.OnSecondaryContainer);
                context.FillPath(inset, vertical ? new Point(across, left) : new Point(left, across),
                    size / style.Size, ink);
            }
        }
    }

    /// <summary>Where the track lies inside the slider node: its start, its thickness axis and its length.</summary>
    private readonly struct Segment(float offset, float cross, float length, float thickness, bool vertical)
    {
        public float Offset { get; } = offset;
        public float Cross { get; } = cross;
        public float Length { get; } = length;
        public float Thickness { get; } = thickness;
        public bool Vertical { get; } = vertical;
    }

    /// <summary>
    /// Fills a segment given along the axis the value grows on, mirrored when the track is drawn the other way; each end
    /// takes the track's corner or the inside corner.
    /// </summary>
    private static void PaintSegment(PaintContext context, float from, float to, bool startIsTrackEnd, bool endIsTrackEnd,
        bool flipped, Color color, in Segment region, MaterialSliderMetrics metrics)
    {
        if (!(to - from > 0))
            return;
        float start = flipped ? region.Length - to : from;
        float end = flipped ? region.Length - from : to;
        Rect rect = region.Vertical
            ? new Rect(region.Cross, region.Offset + start, region.Thickness, end - start)
            : new Rect(region.Offset + start, region.Cross, end - start, region.Thickness);
        context.FillQuad(rect, color, default, default, MaterialSliderGeometry.Radii(
            flipped ? endIsTrackEnd : startIsTrackEnd, flipped ? startIsTrackEnd : endIsTrackEnd, rect.Width,
            rect.Height, region.Vertical, metrics.TrackCorner, MaterialSliderMetrics.InsideCorner));
    }

    private static void PaintHandle(PaintContext context, float along, bool narrowed, Color color, in Segment region,
        MaterialSliderMetrics metrics)
    {
        // Compose's default handle swaps its width with no animation: SliderDefaults.Thumb sizes a spacer to half the
        // width while an interaction is on, so the pill is drawn at whichever width the state asks for now.
        float thickness = narrowed ? MaterialSliderMetrics.FocusHandleWidth : MaterialSliderMetrics.HandleWidth;
        float length = metrics.HandleLength;
        Rect rect = region.Vertical
            ? new Rect(region.Cross + ((region.Thickness - length) / 2), region.Offset + along - (thickness / 2),
                length, thickness)
            : new Rect(region.Offset + along - (thickness / 2), region.Cross + ((region.Thickness - length) / 2),
                thickness, length);
        context.FillQuad(rect, color, default, default, new CornerRadii(thickness / 2));
    }

    /// <summary>The inset focus ring around a handle: the handle's box grown by the ring's padding on every side.</summary>
    private static void PaintFocusRing(PaintContext context, float along, in Segment region, MaterialSliderMetrics metrics)
    {
        // Source: Slider.kt, SliderImpl, focusRingModifier: the ring has the handle's shape and lies in the 4 dp padding
        // around the handle. Ripple.kt, RippleDefaults.InsetFocusRingThemeConfiguration: an inner stroke 3 dp wide at
        // 1 dp in the on-secondary role under an outer one 2 dp wide at the edge in the secondary role.
        // Ours: the ring appears and leaves at once; the reference grows and shrinks it on the fast springs.
        const float Padding = MaterialSliderMetrics.FocusRingPadding;
        float thickness = MaterialSliderMetrics.HandleWidth + (2 * Padding);
        float length = metrics.HandleLength + (2 * Padding);
        Rect outer = region.Vertical
            ? new Rect(region.Cross + ((region.Thickness - length) / 2), region.Offset + along - (thickness / 2),
                length, thickness)
            : new Rect(region.Offset + along - (thickness / 2), region.Cross + ((region.Thickness - length) / 2),
                thickness, length);
        var inner = new Rect(outer.X + 1, outer.Y + 1, outer.Width - 2, outer.Height - 2);
        context.FillQuad(inner, default, context.Theme.Get(MaterialColors.OnSecondary), new Edges(3),
            new CornerRadii((thickness - 2) / 2));
        context.FillQuad(outer, default, context.Theme.Get(MaterialColors.Secondary), new Edges(2),
            new CornerRadii(thickness / 2));
    }

    private static void PaintDot(PaintContext context, float along, Color color, in Segment region)
    {
        const float Size = MaterialSliderMetrics.StopSize;
        Rect rect = region.Vertical
            ? new Rect(region.Cross + ((region.Thickness - Size) / 2), region.Offset + along - (Size / 2), Size, Size)
            : new Rect(region.Offset + along - (Size / 2), region.Cross + ((region.Thickness - Size) / 2), Size, Size);
        context.FillQuad(rect, color, default, default, new CornerRadii(Size / 2));
    }
}
