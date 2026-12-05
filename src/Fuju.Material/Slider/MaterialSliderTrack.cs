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
/// Paints the track the way Compose Material 3's default track does: the inactive track breaks off 8 dp short of each
/// handle, so the surface shows through the gap, and its ends facing a handle take the 2 dp inside corner. The handles
/// are painted here too, so one picture cannot show a handle and a track taken from different values.
/// </summary>
internal sealed class MaterialSliderTrack : Node, IAnimator
{
    private readonly Func<(double Low, double High)> _fractions;
    private readonly Func<int> _steps;
    private readonly Func<bool> _range;
    private readonly Func<bool> _vertical;
    private readonly Func<bool> _topToBottom;
    private readonly Func<bool> _centered;
    private readonly Func<MaterialSliderMetrics> _metrics;
    private readonly Func<MaterialSliderIconStyle> _iconStyle;
    private readonly Func<VectorPath?> _insetIconForCurrentValue;
    private Track _glideFirst;
    private Track _glideSecond;
    private AnimationClock? _clock;

    public MaterialSliderTrack(Func<(double Low, double High)> fractions, Func<int> steps, Func<bool> range,
        Func<bool> vertical, Func<bool> topToBottom, Func<bool>? centered, Func<MaterialSliderMetrics> metrics,
        Func<MaterialSliderIconStyle> iconStyle, Func<VectorPath?>? insetIcon = null)
    {
        _iconStyle = iconStyle;
        _insetIconForCurrentValue = insetIcon ?? (static () => null);
        _fractions = fractions;
        _steps = steps;
        _range = range;
        _vertical = vertical;
        _topToBottom = topToBottom;
        _centered = centered ?? (static () => false);
        _metrics = metrics;
    }

    /// <summary>Whether the first handle is drawn for its value's end of the range.</summary>
    public bool PaintsFirst { get; set; }

    /// <summary>Whether a second handle is drawn for the other end.</summary>
    public bool PaintsSecond { get; set; }

    /// <summary>Whether the first handle is drawn in its narrow pressed or focused form.</summary>
    public Func<bool> FirstNarrowed { get; set; } = static () => false;

    /// <summary>Whether the second handle is drawn in its narrow pressed or focused form.</summary>
    public Func<bool> SecondNarrowed { get; set; } = static () => false;

    /// <summary>
    /// Moves a handle over to a fraction instead of putting it there: a clicked slider glides, a dragged one follows the
    /// pointer, so the painted handle is the value's own fraction unless a glide is running.
    /// </summary>
    public void Glide(bool first, float from, float to)
    {
        if (first)
            Glide(ref _glideFirst, from, to);
        else
            Glide(ref _glideSecond, from, to);
        InvalidatePaint();
    }

    private void Glide(ref Track glide, float from, float to)
    {
        glide.StartSpring(new Vector4(from, 0, 0, 0), new Vector4(to, 0, 0, 0), MaterialMotion.SpatialDefault);
        if (WindowHost is { } host)
        {
            _clock ??= host.Clock;
            if (!_clock.IsAnimating(this))
                _clock.Add(this);
        }
    }

    /// <summary>A frame of the click glide: the handles are drawn again where the springs put them.</summary>
    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        bool first = _glideFirst.Advance(now, reduceMotion);
        bool second = _glideSecond.Advance(now, reduceMotion);
        InvalidatePaint();
        if (first || second)
            return true;

        _clock?.Remove(this);
        return false;
    }

    /// <summary>The fraction a handle is painted at: a glide under way, else the value's own.</summary>
    private static float Shown(ref Track glide, float value) => glide.IsActive ? glide.Value.X : value;

    /// <summary>The fraction a handle is painted at now, for a change that has to glide from where it shows.</summary>
    public float Painted(bool first, float fraction) =>
        first ? Shown(ref _glideFirst, fraction) : Shown(ref _glideSecond, fraction);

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
        (double low, double high) = _fractions();

        float ownLength = vertical ? Bounds.Size.Height : Bounds.Size.Width;
        float ownThickness = vertical ? Bounds.Size.Width : Bounds.Size.Height;
        float length = MathF.Max(0, ownLength - MaterialSliderMetrics.HandleWidth);
        float offset = MaterialSliderMetrics.HandleWidth / 2;
        float thickness = metrics.TrackHeight;
        float cross = (ownThickness - thickness) / 2;
        bool mirrored = !vertical && IsRightToLeft;
        float corner = metrics.TrackCorner;
        float gap = (MaterialSliderMetrics.HandleWidth / 2) + MaterialSliderMetrics.ThumbTrackGap;
        var region = new Segment(offset, cross, length, thickness, vertical);

        // A glide animates a fraction, so it is applied before the axis mapping.
        float lowAlong = Position(Shown(ref _glideFirst, (float)low), steps, length, corner, vertical, topToBottom, mirrored);
        float highAlong = range
            ? Position(Shown(ref _glideSecond, (float)high), steps, length, corner, vertical, topToBottom, mirrored)
            : lowAlong;
        float first = MathF.Min(lowAlong, highAlong);
        float second = MathF.Max(lowAlong, highAlong);
        float origin = Position(0, steps, length, corner, vertical, topToBottom, mirrored);
        float far = Position(1, steps, length, corner, vertical, topToBottom, mirrored);

        Color active = context.Theme.Get(context.IsDisabled ? MaterialSliderTokens.DisabledActive : MaterialSliderTokens.Active);
        Color inactive = context.Theme.Get(context.IsDisabled ? MaterialSliderTokens.DisabledInactive : MaterialSliderTokens.Inactive);

        // The active part runs from the end the range starts at to the handle, and stops 8 dp short of it.
        float activeStart;
        float activeEnd;
        if (range)
        {
            activeStart = first + gap;
            activeEnd = second - gap;
        }
        else if (_centered())
        {
            float middle = Position(0.5, steps, length, corner, vertical, topToBottom, mirrored);
            activeStart = MathF.Min(middle, first) + (middle <= first ? 0 : gap);
            activeEnd = MathF.Max(middle, first) - (middle <= first ? gap : 0);
        }
        else if (origin <= first)
        {
            activeStart = 0;
            activeEnd = first - gap;
        }
        else
        {
            activeStart = first + gap;
            activeEnd = length;
        }

        PaintSegment(context, activeStart, activeEnd, active, region, metrics);
        if (range)
        {
            PaintSegment(context, 0, first - gap, inactive, region, metrics);
            PaintSegment(context, second + gap, length, inactive, region, metrics);
        }
        else if (_centered())
        {
            PaintSegment(context, 0, activeStart, inactive, region, metrics);
            PaintSegment(context, activeEnd, length, inactive, region, metrics);
        }
        else if (origin <= first)
        {
            PaintSegment(context, first + gap, length, inactive, region, metrics);
        }
        else
        {
            PaintSegment(context, 0, first - gap, inactive, region, metrics);
        }

        // A stop mark belongs to an end of the *value* range, and is drawn only while that end is long enough to hold it:
        // Slider.kt draws each stop indicator inside the branch that paints the inactive segment it marks, so a handle at
        // an end takes the mark away. The two ends are the fractions 0 and 1, which right-to-left layout swaps in the
        // drawing, so both the space in front of an end and the mark's own place are taken from the drawing position of
        // that fraction rather than from the track's left or right side.
        float rangeStart = origin;
        float rangeEnd = far;
        float middleOfTrack = (rangeStart + rangeEnd) / 2;
        float startSpace = MathF.Abs(rangeStart - first) - gap;
        float endSpace = MathF.Abs(rangeEnd - second) - gap;
        if ((range || _centered()) && startSpace > corner)
            PaintDot(context, rangeStart + (MathF.Sign(middleOfTrack - rangeStart) * corner), active, region);
        if (endSpace > corner)
            PaintDot(context, rangeEnd + (MathF.Sign(middleOfTrack - rangeEnd) * corner), active, region);

        // Ticks: the discrete grid inset by the corner, skipping the ends the stops stand at and the gaps beside a handle.
        if (steps > 0)
        {
            Color activeTick = context.Theme.Get(context.IsDisabled ? MaterialSliderTokens.DisabledInactive : MaterialSliderTokens.Inactive);
            Color inactiveTick = context.Theme.Get(context.IsDisabled ? MaterialSliderTokens.DisabledActive : MaterialSliderTokens.Active);
            for (int i = 0; i <= steps + 1; i++)
            {
                if (i == steps + 1 || (range && i == 0))
                    continue;
                float tick = TickPosition(i / (double)(steps + 1), length, corner, vertical, topToBottom, mirrored);
                if (MathF.Abs(tick - first) <= gap || (range && MathF.Abs(tick - second) <= gap))
                    continue;
                bool selected = activeEnd - activeStart > 0.01f && tick > activeStart - 0.01f && tick < activeEnd + 0.01f;
                PaintDot(context, tick, selected ? activeTick : inactiveTick, region);
            }
        }

        Color handle = context.Theme.Get(context.IsDisabled ? MaterialSliderTokens.DisabledHandle : MaterialSliderTokens.Active);
        // Each handle follows its own value, whichever side of the track right-to-left layout puts it on; a glide under
        // way moves the handle over to the value a click asked for.
        if (PaintsFirst)
            PaintHandle(context, lowAlong, FirstNarrowed(), handle, region, metrics);
        if (PaintsSecond)
            PaintHandle(context, highAlong, SecondNarrowed(), handle, region, metrics);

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
                ColorToken ink = context.IsDisabled
                    ? MaterialSliderTokens.DisabledActive
                    : underFill || underHandle ? MaterialColors.OnPrimary : MaterialColors.OnSecondaryContainer;
                context.FillPath(inset, vertical ? new Point(across, left) : new Point(left, across),
                    size / style.Size, context.Theme.Get(ink));
            }
        }
    }

    /// <summary>Where a tick sits along the axis in drawing order, mirrored for right-to-left layout.</summary>
    private static float TickPosition(double fraction, float length, float corner, bool vertical, bool topToBottom,
        bool mirrored)
    {
        float along = MaterialSliderGeometry.Tick((float)Math.Clamp(fraction, 0, 1), length, corner);
        if (vertical && !topToBottom)
            along = length - along;
        return mirrored ? length - along : along;
    }

    /// <summary>Where a fraction sits along the axis in drawing order, mirrored for right-to-left layout.</summary>
    private static float Position(double fraction, int steps, float length, float corner, bool vertical,
        bool topToBottom, bool mirrored)
    {
        float along = MaterialSliderGeometry.Along((float)Math.Clamp(fraction, 0, 1), steps, length, corner);
        if (vertical && !topToBottom)
            along = length - along;
        return mirrored ? length - along : along;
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

    private static void PaintSegment(PaintContext context, float start, float end, Color color, in Segment region,
        MaterialSliderMetrics metrics)
    {
        if (end - start <= 0.01f)
            return;
        Rect rect = region.Vertical
            ? new Rect(region.Cross, region.Offset + start, region.Thickness, end - start)
            : new Rect(region.Offset + start, region.Cross, end - start, region.Thickness);
        context.FillQuad(rect, color, default, default, MaterialSliderGeometry.Radii(
            start <= 0.01f, end >= region.Length - 0.01f, rect.Width, rect.Height, region.Vertical,
            metrics.TrackCorner, MaterialSliderMetrics.InsideCorner));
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

    private static void PaintDot(PaintContext context, float along, Color color, in Segment region)
    {
        const float Size = MaterialSliderMetrics.StopSize;
        Rect rect = region.Vertical
            ? new Rect(region.Cross + ((region.Thickness - Size) / 2), region.Offset + along - (Size / 2), Size, Size)
            : new Rect(region.Offset + along - (Size / 2), region.Cross + ((region.Thickness - Size) / 2), Size, Size);
        context.FillQuad(rect, color, default, default, new CornerRadii(Size / 2));
    }
}
