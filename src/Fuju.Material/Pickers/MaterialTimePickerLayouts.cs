using System.Globalization;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.Material.MaterialStyle;
using static Fuju.UI;

namespace Fuju.Material;

internal sealed class MaterialTimePickerClockHeaderLayout : Layout
{
    private readonly Node _hour, _minute, _period;
    private readonly bool _hasPeriod;

    public MaterialTimePickerClockHeaderLayout(Node hour, Node minute, Node? period)
    {
        _hour = hour;
        _minute = minute;
        _hasPeriod = period is not null;
        _period = period ?? Spacer();
        AddChild(hour);
        AddChild(minute);
        AddChild(_period);
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float maxWidth = constraints.HasBoundedWidth ? constraints.MaxWidth : 400;
        LayoutChild hour = children[0], minute = children[1], period = children[2];
        hour.Measure(Constraints.Loose(new Size(MaterialTimePickerTokens.TimeSegmentWidth, MaterialTimePickerTokens.TimeSegmentHeight)));
        minute.Measure(Constraints.Loose(new Size(MaterialTimePickerTokens.TimeSegmentWidth, MaterialTimePickerTokens.TimeSegmentHeight)));
        period.Measure(Constraints.Loose(new Size(MaterialTimePickerTokens.PeriodWidth, MaterialTimePickerTokens.PeriodHeight)));
        const float gap = 8;
        float fieldsWidth = hour.Size.Width + gap + minute.Size.Width;
        float horizontalWidth = fieldsWidth + (_hasPeriod ? gap + period.Size.Width : 0);
        bool horizontal = maxWidth >= horizontalWidth;
        if (horizontal)
        {
            float height = MathF.Max(MathF.Max(hour.Size.Height, minute.Size.Height), period.Size.Height);
            Size size = constraints.Constrain(new Size(horizontalWidth, height));
            float yHour = (size.Height - hour.Size.Height) / 2;
            float yMinute = (size.Height - minute.Size.Height) / 2;
            if (IsRightToLeft)
            {
                period.Place(0, (size.Height - period.Size.Height) / 2);
                minute.Place(period.Size.Width + gap, yMinute);
                hour.Place(period.Size.Width + gap + minute.Size.Width + gap, yHour);
            }
            else
            {
                hour.Place(0, yHour);
                minute.Place(hour.Size.Width + gap, yMinute);
                period.Place(fieldsWidth + gap, (size.Height - period.Size.Height) / 2);
            }
            return size;
        }

        float heightStacked = MathF.Max(hour.Size.Height, minute.Size.Height) + gap + period.Size.Height;
        Size stacked = constraints.Constrain(new Size(MathF.Max(fieldsWidth, period.Size.Width), heightStacked));
        float fieldStart = (stacked.Width - fieldsWidth) / 2;
        float fieldY = 0;
        float periodX = (stacked.Width - period.Size.Width) / 2;
        if (IsRightToLeft)
        {
            minute.Place(fieldStart, fieldY);
            hour.Place(fieldStart + minute.Size.Width + gap, fieldY);
        }
        else
        {
            hour.Place(fieldStart, fieldY);
            minute.Place(fieldStart + hour.Size.Width + gap, fieldY);
        }
        period.Place(periodX, MathF.Max(hour.Size.Height, minute.Size.Height) + gap);
        return stacked;
    }
}

internal sealed class MaterialTimePickerAdaptiveLayout : Layout
{
    private readonly Node _header, _dial, _toggle;

    public MaterialTimePickerAdaptiveLayout(Node header, Node dial, Node toggle)
    {
        _header = header;
        _dial = dial;
        _toggle = toggle;
        AddChild(header);
        AddChild(dial);
        AddChild(toggle);
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float maxWidth = constraints.HasBoundedWidth ? constraints.MaxWidth : 640;
        float maxHeight = constraints.HasBoundedHeight ? constraints.MaxHeight : 416;
        LayoutChild header = children[0];
        LayoutChild dial = children[1];
        LayoutChild toggle = children[2];
        header.Measure(Constraints.Loose(new Size(maxWidth, 220)));
        toggle.Measure(Constraints.Loose(new Size(maxWidth, 48)));
        dial.Measure(Constraints.Loose(new Size(MaterialTimePickerTokens.DialSize, MaterialTimePickerTokens.DialSize)));

        float verticalHeight = header.Size.Height + toggle.Size.Height + dial.Size.Height + 32;
        bool horizontal = maxWidth >= header.Size.Width + dial.Size.Width + 16 && maxHeight < verticalHeight;
        if (horizontal)
        {
            float width = header.Size.Width + 16 + dial.Size.Width;
            float height = MathF.Max(dial.Size.Height, header.Size.Height + 8 + toggle.Size.Height);
            Size size = constraints.Constrain(new Size(width, height));
            float headerX = 0;
            float dialX = size.Width - dial.Size.Width;
            float headerY = MathF.Max(0, (size.Height - header.Size.Height - toggle.Size.Height - 8) / 2);
            header.Place(headerX, headerY);
            toggle.Place(headerX, headerY + header.Size.Height + 8);
            dial.Place(dialX, MathF.Max(0, (size.Height - dial.Size.Height) / 2));
            return size;
        }

        float availableDial = MathF.Max(0, maxHeight - header.Size.Height - toggle.Size.Height - 32);
        float dialSide = MathF.Min(MaterialTimePickerTokens.DialSize, MathF.Min(maxWidth, availableDial));
        dial.Measure(Constraints.Loose(new Size(dialSide, dialSide)));
        float contentWidth = MathF.Max(header.Size.Width, MathF.Max(dial.Size.Width, toggle.Size.Width));
        float contentHeight = header.Size.Height + dial.Size.Height + toggle.Size.Height + 32;
        Size verticalSize = constraints.Constrain(new Size(contentWidth, contentHeight));
        float x = MathF.Max(0, (verticalSize.Width - contentWidth) / 2);
        header.Place(x + MathF.Max(0, (contentWidth - header.Size.Width) / 2), 0);
        dial.Place(x + MathF.Max(0, (contentWidth - dial.Size.Width) / 2), header.Size.Height + 16);
        toggle.Place(x + MathF.Max(0, (contentWidth - toggle.Size.Width) / 2), header.Size.Height + dial.Size.Height + 32);
        return verticalSize;
    }
}

internal sealed class MaterialTimePickerCenteredEditor : Layout
{
    private readonly Signal<float> _textWidth;

    public MaterialTimePickerCenteredEditor(TextEditorNode editor, TextNode metric, Signal<float> textWidth)
    {
        AddChild(metric);
        _textWidth = textWidth;
        AddChild(editor);
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = constraints.Constrain(new Size(MaterialTimePickerTokens.TimeSegmentWidth, MaterialTimePickerTokens.TimeInputFieldHeight));
        LayoutChild metric = children[0], editor = children[1];
        metric.Measure(Constraints.Loose(size));
        _textWidth.Value = metric.Size.Width;
        metric.Place(0, 0);
        editor.Measure(Constraints.Tight(size));
        editor.Place(0, 0);
        return size;
    }
}

internal sealed class MaterialTimePickerInputLayout : Layout
{
    private readonly Node _hour, _separator, _minute, _period, _toggle;

    public MaterialTimePickerInputLayout(Node hour, Node separator, Node minute, Node? period, Node toggle)
    {
        _hour = hour;
        _separator = separator;
        _minute = minute;
        _period = period ?? Spacer();
        _toggle = toggle;
        AddChild(hour);
        AddChild(separator);
        AddChild(minute);
        AddChild(_period);
        AddChild(toggle);
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float maxWidth = constraints.HasBoundedWidth ? constraints.MaxWidth : 400;
        float maxHeight = constraints.HasBoundedHeight ? constraints.MaxHeight : 200;
        LayoutChild hour = children[0], separator = children[1], minute = children[2], period = children[3], toggle = children[4];
        hour.Measure(Constraints.Loose(new Size(MaterialTimePickerTokens.TimeSegmentWidth, MaterialTimePickerTokens.TimeInputFieldHeight)));
        separator.Measure(Constraints.Loose(new Size(MaterialTimePickerTokens.DisplaySeparatorWidth, MaterialTimePickerTokens.TimeInputFieldHeight)));
        minute.Measure(Constraints.Loose(new Size(MaterialTimePickerTokens.TimeSegmentWidth, MaterialTimePickerTokens.TimeInputFieldHeight)));
        period.Measure(Constraints.Loose(new Size(MaterialTimePickerTokens.PeriodWidth, MaterialTimePickerTokens.PeriodInputHeight)));
        // Keep the icon button's 40px visual while allowing its 48px minimum interactive target.
        toggle.Measure(Constraints.Loose(new Size(maxWidth, 48)));
        bool horizontal = maxWidth >= 96 + separator.Size.Width + 96 + period.Size.Width + 32;
        float rowWidth = hour.Size.Width + separator.Size.Width + minute.Size.Width + (horizontal ? period.Size.Width : 0) + 32;
        float rowHeight = horizontal
            ? MathF.Max(MaterialTimePickerTokens.TimeInputFieldHeight, period.Size.Height)
            : MathF.Max(MaterialTimePickerTokens.TimeInputFieldHeight, MathF.Max(hour.Size.Height, separator.Size.Height));
        float height = rowHeight + (horizontal ? 48 : period.Size.Height + 8) + toggle.Size.Height;
        Size size = constraints.Constrain(new Size(MathF.Min(maxWidth, MathF.Max(rowWidth, toggle.Size.Width)), MathF.Min(maxHeight, height)));
        float x = MathF.Max(0, (size.Width - rowWidth) / 2);
        float hourX = x;
        float separatorX = x + hour.Size.Width + 8;
        float minuteX = x + hour.Size.Width + separator.Size.Width + 16;
        float fieldY = MathF.Max(0, (rowHeight - hour.Size.Height) / 2);
        if (horizontal)
        {
            float periodX = x + hour.Size.Width + separator.Size.Width + minute.Size.Width + 24;
            period.Place(periodX, 0);
            toggle.Place(0, rowHeight + 8);
        }
        else
        {
            period.Place(MathF.Max(0, (size.Width - period.Size.Width) / 2), rowHeight + 8);
            toggle.Place(0, rowHeight + period.Size.Height + 16);
        }
        hour.Place(hourX, fieldY);
        separator.Place(separatorX, fieldY);
        minute.Place(minuteX, fieldY);
        return size;
    }
}

internal sealed class MaterialTimePickerDial : Layout, IAnimator
{
    private readonly Node _selector; private readonly TextNode[] _labels; private readonly int[] _values;
    private readonly Func<bool> _use24; private readonly Func<TimeOnly> _time; private readonly Func<int> _segment; private readonly Action<int> _select;
    private Track _hand; private AnimationClock? _clock; private bool _registered;
    public MaterialTimePickerDial(Node selector,TextNode[] labels,int[] values,Func<bool> use24,Func<TimeOnly> time,Func<int> segment,Action<int> select)
    { _selector=selector;_labels=labels;_values=values;_use24=use24;_time=time;_segment=segment;_select=select;AddChild(selector);foreach(var label in labels)AddChild(label);_hand.SnapTo(new System.Numerics.Vector4(TargetIndex,TargetRadius,0,0));this.Draggable(OnDrag); }
    public float HandIndex=>_hand.Value.X;
    public float HandRadius=>_hand.Value.Y;
    public float HandTargetRadius=>_hand.Target.Y;
    protected override void OnMount(){_clock=WindowHost?.Clock;Retarget();}
    protected override void OnUnmount(){if(_registered)_clock?.Remove(this);_registered=false;_clock=null;base.OnUnmount();}
    public void Retarget()
    {
        float target=TargetIndex;float current=_hand.Value.X;float radius=TargetRadius;
        while(target-current>6)target-=12;
        while(target-current< -6)target+=12;
        if(MathF.Abs(_hand.Target.X-target)<0.001f&&MathF.Abs(_hand.Target.Y-radius)<0.001f)return;
        if(_clock?.ReducesMotion==true||_clock is null){_hand.SnapTo(new System.Numerics.Vector4(target,radius,0,0));InvalidatePaint();return;}
        _hand.StartSpring(_hand.Value,new System.Numerics.Vector4(target,radius,0,0),MaterialMotion.SpatialFast);
        if(!_registered){_registered=true;_clock.Add(this);}
    }
    private float TargetIndex=>_segment()==(int)MaterialTimePickerPart.Minute?_time().Minute/5:_time().Hour%12;
    private float TargetRadius=>_segment()==(int)MaterialTimePickerPart.Hour&&_use24()&&_time().Hour>=12
        ?MaterialTimePickerTokens.DialInnerRadius:MaterialTimePickerTokens.DialLabelRadius;
    bool IAnimator.Tick(TimeSpan now,bool reduceMotion){bool running=_hand.Advance(now,reduceMotion);_selector.InvalidatePaint();if(!running)_registered=false;return running;}
    private void OnDrag(DragEventArgs e)
    {
        if (!IsEffectivelyEnabled)
            return;
        if(e.Phase is not (DragPhase.Started or DragPhase.Moved))return;
        const float center=MaterialTimePickerTokens.DialSize/2;Point p=e.Phase==DragPhase.Started?e.StartPosition:new Point(e.StartPosition.X+e.Total.X,e.StartPosition.Y+e.Total.Y);
        float dx=p.X-center,dy=p.Y-center;double degrees=Math.Atan2(dy,dx)*180/Math.PI+90;if(degrees<0)degrees+=360;
        int tick=(int)Math.Round(degrees/30,MidpointRounding.AwayFromZero)%12;
        if(_segment()==(int)MaterialTimePickerPart.Minute)_select(tick);
        else if(_use24()&&Math.Sqrt(dx*dx+dy*dy)<(MaterialTimePickerTokens.DialInnerRadius+MaterialTimePickerTokens.DialLabelRadius)/2)_select(tick+12);
        else _select(tick);
    }
    protected override Size Arrange(LayoutChildren children,Constraints constraints)
    {
        float side = MathF.Min(MaterialTimePickerTokens.DialSize,
            MathF.Min(constraints.HasBoundedWidth ? constraints.MaxWidth : MaterialTimePickerTokens.DialSize,
                constraints.HasBoundedHeight ? constraints.MaxHeight : MaterialTimePickerTokens.DialSize));
        float c = side / 2;
        float scale = side / MaterialTimePickerTokens.DialSize;
        LayoutChild selector=children[0];selector.Measure(Constraints.Tight(new Size(side,side)));selector.Place(0,0);
        int childIndex = 1;
        for(int i=0;i<_labels.Length;i++)
        {
            bool inner=_use24()&&i>=12;int value=i%12;double angle=value*Math.PI/6-Math.PI/2;float radius=(inner?MaterialTimePickerTokens.DialInnerRadius:MaterialTimePickerTokens.DialLabelRadius)*scale;
            if (i >= 12 && (!_use24() || _segment() != (int)MaterialTimePickerPart.Hour))
                continue;
            LayoutChild label=children[childIndex++];
            Size s=label.Measure(Constraints.Loose(new Size(36 * scale,32 * scale)));float x=c+(float)Math.Cos(angle)*radius-s.Width/2;float y=c+(float)Math.Sin(angle)*radius-s.Height/2;label.Place(x,y);
        }
        return constraints.Constrain(new Size(side,side));
    }
}
