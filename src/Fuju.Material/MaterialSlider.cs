using Fuju.Accessibility;
using Fuju.Input;
using Fuju.Graphics;
using Fuju.Platform;
using Fuju.Styling;

namespace Fuju.Material;

/// <summary>Material 3 Expressive horizontal continuous, discrete and range sliders.</summary>
public static class MaterialSlider
{
    /// <summary>Creates a horizontal slider. <paramref name="steps"/> counts permitted interior values; zero is continuous.</summary>
    /// <param name="value">Reads the current value.</param><param name="setValue">Writes a value from pointer, keyboard or accessibility input.</param>
    /// <param name="minimum">Inclusive lower bound.</param><param name="maximum">Inclusive upper bound.</param><param name="steps">Number of evenly spaced interior stops.</param>
    /// <param name="name">Accessible name.</param>
    public static MaterialSliderNode Create(Func<double> value, Action<double> setValue, double minimum = 0, double maximum = 1, int steps = 0, string? name = null) =>
        new(value, setValue, minimum, maximum, steps, name);

    /// <summary>Creates a horizontal range slider with two ordered thumbs and a non-crossing minimum separation.</summary>
    public static MaterialRangeSliderNode Range(Func<double> start, Action<double> setStart, Func<double> end, Action<double> setEnd,
        double minimum = 0, double maximum = 1, int steps = 0, string? startName = "Start", string? endName = "End") =>
        new(start, setStart, end, setEnd, minimum, maximum, steps, startName, endName);
}

/// <summary>A Material horizontal slider node. The track uses the 16 dp expressive track, 4 by 44 dp pill thumb and 6 dp track gap.</summary>
public sealed class MaterialSliderNode : Layout
{
    private readonly Func<double> _value;
    private readonly Action<double> _set;
    private readonly double _minimum, _maximum;
    private readonly int _steps;
    private readonly StackLayout _track, _active;
    private readonly Node _thumb;
    private readonly SliderStops _stops;
    private float _travel;
    private double _dragFraction;
    private double _intermediate = double.NaN;

    internal MaterialSliderNode(Func<double> value, Action<double> setValue, double minimum, double maximum, int steps, string? name)
    {
        ArgumentNullException.ThrowIfNull(value); ArgumentNullException.ThrowIfNull(setValue);
        Validate(minimum, maximum, steps);
        _value = value; _set = setValue; _minimum = minimum; _maximum = maximum; _steps = steps;
        this.Adjustable(value, v => setValue(Snap(v)), minimum, maximum, Change, Change, Orientation.Horizontal);
        if (name is not null) this.AccessibleName(name);
        _track = new StackLayout().Style(MaterialSliderStyles.Track);
        _active = new StackLayout().Style(MaterialSliderStyles.ActiveTrack);
        _thumb = CreateThumb(this);
        _stops = new SliderStops(() => CurrentFraction, () => _steps, false, () => IsRightToLeft);
        _track.InteractionStateFrom(this); _active.InteractionStateFrom(this);
        AddChild(_track); AddChild(_active); AddChild(_stops); AddChild(_thumb);
        this.Style(MaterialSliderStyles.Root).Draggable(OnDrag);
        Binding<double>.Start(this, value, static (n, _) => ((MaterialSliderNode)n).Changed());
    }

    /// <summary>The adjustable range behaviour.</summary>
    public RangeBehaviour Range => (RangeBehaviour)SemanticBehaviour!;
    /// <summary>The thumb node.</summary>
    public Node Thumb => _thumb;
    private double Change => _steps == 0 ? (_maximum - _minimum) / 100 : (_maximum - _minimum) / (_steps + 1);
    private double CurrentValue => Math.Clamp(double.IsNaN(_intermediate) ? Reactive.Untracked(_value) : _intermediate, _minimum, _maximum);
    private double CurrentFraction => (_maximum > _minimum) ? (CurrentValue - _minimum) / (_maximum - _minimum) : 0;

    private void Changed() { if (IsMounted) InvalidateOwnLayout(); }
    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size own = constraints.Constrain(new Size(constraints.HasBoundedWidth ? constraints.MaxWidth : MaterialSliderStyles.DefaultWidth, MaterialSliderStyles.TargetHeight));
        float width = MathF.Max(own.Width - MaterialSliderStyles.HandleWidth, 0);
        _travel = width;
        float center = MaterialSliderStyles.HandleWidth / 2 + (float)CurrentFraction * width;
        for (int i = 0; i < children.Count; i++)
        {
            LayoutChild child = children[i];
            Node n = child.Node;
            if (n == _track) Place(child, MaterialSliderStyles.HandleWidth / 2, (own.Height - MaterialSliderStyles.TrackHeight) / 2, width, MaterialSliderStyles.TrackHeight);
            else if (n == _active)
            {
                float activeWidth = MathF.Max(0, center - MaterialSliderStyles.HandleWidth / 2 - MaterialSliderStyles.ThumbTrackGap - MaterialSliderStyles.HandleWidth / 2);
                float activeX = MaterialSliderStyles.HandleWidth / 2;
                Place(child, activeX, (own.Height - MaterialSliderStyles.TrackHeight) / 2, activeWidth, MaterialSliderStyles.TrackHeight);
            }
            else if (n == _thumb) Place(child, center - MaterialSliderStyles.HandleWidth / 2, (own.Height - MaterialSliderStyles.HandleHeight) / 2, MaterialSliderStyles.HandleWidth, MaterialSliderStyles.HandleHeight);
            else Place(child, 0, 0, own.Width, own.Height);
        }
        return own;
    }
    private void OnDrag(DragEventArgs e)
    {
        if (e.Phase == DragPhase.Started) { _dragFraction = CurrentFraction; Move(PointFraction(e.StartPosition)); }
        else if (e.Phase == DragPhase.Moved) Move(_dragFraction + (IsRightToLeft ? -e.Total.X : e.Total.X) / Math.Max(_travel, 1));
        else { _intermediate = double.NaN; InvalidateOwnLayout(); }
    }
    private double PointFraction(Point p)
    {
        double fraction = Math.Clamp((p.X - MaterialSliderStyles.HandleWidth / 2) / Math.Max(_travel, 1), 0, 1);
        return IsRightToLeft ? 1 - fraction : fraction;
    }
    private void Move(double f) { _intermediate = _minimum + Math.Clamp(f, 0, 1) * (_maximum - _minimum); _set(Snap(_intermediate)); InvalidateOwnLayout(); }
    private double Snap(double value) => SliderMath.Snap(value, _minimum, _maximum, _steps);
    private static Node CreateThumb(Node owner) => new MaterialSliderThumb(owner).Style(MaterialSliderStyles.Thumb);
    private static void Place(LayoutChild c, float x, float y, float w, float h) { c.Measure(Constraints.Tight(new Size(MathF.Max(0, w), MathF.Max(0, h)))); c.Place(x, y); }
    internal static void Validate(double min, double max, int steps) { if (!double.IsFinite(min) || !double.IsFinite(max) || max <= min) throw new ArgumentOutOfRangeException(nameof(max)); ArgumentOutOfRangeException.ThrowIfNegative(steps); }
}

/// <summary>A Material range slider with independently adjustable start and end thumb semantics.</summary>
public sealed class MaterialRangeSliderNode : Layout
{
    private readonly Func<double> _start, _end; private readonly Action<double> _setStart, _setEnd;
    private readonly double _minimum, _maximum; private readonly int _steps;
    private readonly StackLayout _track, _active;
    private readonly Node _startThumb, _endThumb; private readonly SliderStops _stops;
    private float _travel; private bool _dragStart; private double _dragFraction;
    internal MaterialRangeSliderNode(Func<double> start, Action<double> setStart, Func<double> end, Action<double> setEnd, double minimum, double maximum, int steps, string? startName, string? endName)
    {
        ArgumentNullException.ThrowIfNull(start); ArgumentNullException.ThrowIfNull(setStart); ArgumentNullException.ThrowIfNull(end); ArgumentNullException.ThrowIfNull(setEnd);
        MaterialSliderNode.Validate(minimum, maximum, steps);
        _start = start; _end = end; _setStart = setStart; _setEnd = setEnd; _minimum = minimum; _maximum = maximum; _steps = steps;
        double separation = steps == 0 ? 0 : (maximum - minimum) / (steps + 1);
        _startThumb = CreateThumb(this).Adjustable(start, v => SetStart(SliderMath.Snap(v, minimum, maximum, steps)), minimum, maximum, Math.Max(separation, (maximum-minimum)/100), Math.Max(separation, (maximum-minimum)/10)).AccessibleName(startName ?? "Start");
        _endThumb = CreateThumb(this).Adjustable(end, v => SetEnd(SliderMath.Snap(v, minimum, maximum, steps)), minimum, maximum, Math.Max(separation, (maximum-minimum)/100), Math.Max(separation, (maximum-minimum)/10)).AccessibleName(endName ?? "End");
        _track = new StackLayout().Style(MaterialSliderStyles.Track); _active = new StackLayout().Style(MaterialSliderStyles.ActiveTrack);
        _stops = new SliderStops(() => LowFraction, () => _steps, true, () => IsRightToLeft, () => HighFraction);
        _track.InteractionStateFrom(this); _active.InteractionStateFrom(this);
        AddChild(_track); AddChild(_active); AddChild(_stops); AddChild(_startThumb); AddChild(_endThumb);
        this.Draggable(OnDrag);
        Binding<double>.Start(this, start, static (n, _) => ((MaterialRangeSliderNode)n).Changed());
        Binding<double>.Start(this, end, static (n, _) => ((MaterialRangeSliderNode)n).Changed());
    }
    /// <summary>The start thumb node and its slider semantics.</summary>
    public Node StartThumb => _startThumb;
    /// <summary>The end thumb node and its slider semantics.</summary>
    public Node EndThumb => _endThumb;
    private double Low => Math.Clamp(Reactive.Untracked(_start), _minimum, _maximum);
    private double High => Math.Clamp(Reactive.Untracked(_end), _minimum, _maximum);
    private double LowFraction => (_maximum > _minimum) ? (Low-_minimum)/(_maximum-_minimum) : 0;
    private double HighFraction => (_maximum > _minimum) ? (High-_minimum)/(_maximum-_minimum) : 0;
    private double Separation => _steps == 0 ? 0 : (_maximum-_minimum)/(_steps+1);
    private void SetStart(double value) { _setStart(Math.Clamp(value, _minimum, Math.Max(_minimum, High-Separation))); }
    private void SetEnd(double value) { _setEnd(Math.Clamp(value, Math.Min(_maximum, Low+Separation), _maximum)); }
    private void Changed() { if (IsMounted) InvalidateOwnLayout(); }
    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size own = constraints.Constrain(new Size(constraints.HasBoundedWidth ? constraints.MaxWidth : MaterialSliderStyles.DefaultWidth, MaterialSliderStyles.TargetHeight));
        _travel = MathF.Max(own.Width-MaterialSliderStyles.HandleWidth, 0);
        double lo = Math.Min(LowFraction, HighFraction), hi = Math.Max(LowFraction, HighFraction);
        float left = MaterialSliderStyles.HandleWidth/2 + (float)lo*_travel, right = MaterialSliderStyles.HandleWidth/2 + (float)hi*_travel;
        for (int i = 0; i < children.Count; i++)
        {
            LayoutChild child = children[i];
            Node n=child.Node;
            if(n==_track) Place(child,MaterialSliderStyles.HandleWidth/2,(own.Height-MaterialSliderStyles.TrackHeight)/2,_travel,MaterialSliderStyles.TrackHeight);
            else if(n==_active)
            {
                float gap = MaterialSliderStyles.ThumbTrackGap + MaterialSliderStyles.HandleWidth / 2;
                Place(child,left+gap,(own.Height-MaterialSliderStyles.TrackHeight)/2,MathF.Max(0,right-left-2*gap),MaterialSliderStyles.TrackHeight);
            }
            else if(n==_startThumb) Place(child,left-MaterialSliderStyles.HandleWidth/2,(own.Height-MaterialSliderStyles.HandleHeight)/2,MaterialSliderStyles.HandleWidth,MaterialSliderStyles.HandleHeight);
            else if(n==_endThumb) Place(child,right-MaterialSliderStyles.HandleWidth/2,(own.Height-MaterialSliderStyles.HandleHeight)/2,MaterialSliderStyles.HandleWidth,MaterialSliderStyles.HandleHeight);
            else Place(child,0,0,own.Width,own.Height);
        }
        return own;
    }
    private void OnDrag(DragEventArgs e)
    {
        if(e.Phase==DragPhase.Started)
        {
            float x=e.StartPosition.X; float a=MaterialSliderStyles.HandleWidth/2+(float)LowFraction*_travel, b=MaterialSliderStyles.HandleWidth/2+(float)HighFraction*_travel;
            if (IsRightToLeft) { a = Bounds.Size.Width - a; b = Bounds.Size.Width - b; }
            _dragStart=MathF.Abs(x-a)<=MathF.Abs(x-b); _dragFraction=_dragStart?LowFraction:HighFraction; Move(PointFraction(x));
        }
        else if(e.Phase==DragPhase.Moved) Move(_dragFraction+(IsRightToLeft?-e.Total.X:e.Total.X)/Math.Max(_travel,1));
        else { InvalidateOwnLayout(); }
    }
    private double PointFraction(float x) { double f=Math.Clamp((x-MaterialSliderStyles.HandleWidth/2)/Math.Max(_travel,1),0,1); return IsRightToLeft?1-f:f; }
    private void Move(double f) { double v=_minimum+Math.Clamp(f,0,1)*(_maximum-_minimum); if(_dragStart) SetStart(SliderMath.Snap(v,_minimum,_maximum,_steps)); else SetEnd(SliderMath.Snap(v,_minimum,_maximum,_steps)); InvalidateOwnLayout(); }
    private static Node CreateThumb(Node owner) => new MaterialSliderThumb(owner).Style(MaterialSliderStyles.Thumb);
    private static void Place(LayoutChild c,float x,float y,float w,float h){c.Measure(Constraints.Tight(new Size(MathF.Max(0,w),MathF.Max(0,h))));c.Place(x,y);}
}

internal static class SliderMath
{
    public static double Snap(double value,double min,double max,int steps)
    {
        value=Math.Clamp(value,min,max); if(steps<=0)return value;
        double interval=(max-min)/(steps+1); return Math.Clamp(min+Math.Round((value-min)/interval,MidpointRounding.AwayFromZero)*interval,min,max);
    }
}

internal sealed class SliderStops : Node
{
    private readonly Func<double> _fraction;
    private readonly Func<int> _stepCount;
    private readonly bool _range;
    private readonly Func<bool> _rtl;
    private readonly Func<double>? _otherFraction;
    public SliderStops(Func<double> fraction, Func<int> steps, bool range, Func<bool> rtl, Func<double>? otherFraction = null)
    { _fraction = fraction; _stepCount = steps; _range = range; _rtl = rtl; _otherFraction = otherFraction; }
    protected override Size MeasureContent(LayoutPass pass,in Constraints constraints,in Edges padding)=>constraints.Min;
    protected override void PaintContent(PaintContext context)
    {
        int count = _stepCount();
        if (count == 0 && !_range)
        {
            if (Math.Abs(1 - _fraction()) > 0.0001)
                PaintStop(context, 1, _fraction(), _rtl(), false);
            return;
        }

        double start = _fraction();
        double end = _range ? _otherFraction!() : start;
        for (int i = 0; i <= count + 1; i++)
        {
            if (!_range && i == 0)
                continue; // A single slider has the terminal stop only; its active start is open.
            double tick = i / (double)(count + 1);
            if (!_range && Math.Abs(tick - start) < 0.0001)
                continue; // The thumb covers the selected stop.
            PaintStop(context, tick, start, _rtl(), _range, end);
        }
    }

    private void PaintStop(PaintContext context, double fraction, double start, bool rtl, bool range, double end = 1)
    {
        float width = Bounds.Size.Width;
        float x = MaterialSliderStyles.HandleWidth / 2 + (float)fraction * MathF.Max(0, width - MaterialSliderStyles.HandleWidth);
        if (rtl)
            x = width - x;
        bool selected = range ? fraction >= Math.Min(start, end) && fraction <= Math.Max(start, end) : fraction < start;
        Color color = context.IsDisabled
            ? context.Theme.Get(MaterialSliderTokens.DisabledInactive)
            : context.Theme.Get(selected ? MaterialSliderTokens.Inactive : MaterialSliderTokens.Active);
        float y = Bounds.Size.Height / 2;
        context.FillQuad(new Rect(x - MaterialSliderStyles.StopSize / 2, y - MaterialSliderStyles.StopSize / 2,
            MaterialSliderStyles.StopSize, MaterialSliderStyles.StopSize), color, default, default,
            new CornerRadii(MaterialSliderStyles.StopSize / 2));
    }
}

/// <summary>The pill handle, narrowed while pressed or keyboard-focused as SliderTokens specifies.</summary>
internal sealed class MaterialSliderThumb(Node owner) : Node
{
    protected override Size MeasureContent(LayoutPass pass, in Constraints constraints, in Edges padding) =>
        constraints.Constrain(new Size(MaterialSliderStyles.HandleWidth, MaterialSliderStyles.HandleHeight));

    protected override void PaintContent(PaintContext context)
    {
        NodeInteraction interaction = GetInteraction();
        NodeInteraction ownerInteraction = owner.GetInteraction();
        float width = interaction.IsPressed || interaction.IsKeyPressed || interaction.IsFocusVisible ||
            ownerInteraction.IsPressed || ownerInteraction.IsKeyPressed || ownerInteraction.IsFocusVisible
            ? MaterialSliderStyles.FocusHandleWidth
            : MaterialSliderStyles.HandleWidth;
        Color color = context.Theme.Get(context.IsDisabled ? MaterialSliderTokens.DisabledHandle : MaterialSliderTokens.Active);
        context.FillQuad(new Rect((Bounds.Size.Width - width) / 2, 0, width, Bounds.Size.Height),
            color, default, default, new CornerRadii(width / 2));
    }
}
