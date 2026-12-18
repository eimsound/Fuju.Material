using System.Numerics;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Controls;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using static Fuju.UI;

namespace Fuju.Material;

internal sealed class MaterialSwitchTrack : Layout, IAnimator
{
    private readonly Func<bool> _checked;
    private readonly Node _interactionSource;
    private readonly bool _withIcon;
    private Track _handle;
    private Vector4 _handleTarget;
    private AnimationClock? _animationClock;
    private readonly CanvasNode _thumbCanvas;
    private readonly MaterialRipple _thumbRipple;
    private readonly Node _thumbRippleSurface;
    private bool _thumbRippleActive;

    public MaterialSwitchTrack(Func<bool> isChecked, Node interactionSource, bool withIcon)
    {
        _checked = isChecked;
        _interactionSource = interactionSource;
        _withIcon = withIcon;
        bool on = isChecked();
        _handleTarget = new Vector4(on ? MaterialSwitch.CheckedOffset : MaterialSwitch.UncheckedOffset,
            on ? MaterialSwitch.SelectedHandleSize : MaterialSwitch.UnselectedHandleSize, 0, 0);
        _handle.SnapTo(_handleTarget);

        CanvasNode trackCanvas = Canvas(context => PaintTrack(context, _checked))
            .Width(MaterialSwitch.TrackWidth).Height(MaterialSwitch.TrackHeight)
            .TestId("material-switch-track");
        _thumbCanvas = Canvas(PaintThumb).Width(MaterialSwitch.StateLayerSize).Height(MaterialSwitch.StateLayerSize)
            .TestId("material-switch-thumb-canvas");
        // Source: Switch.kt, SwitchImpl: the thumb's ripple(bounded = false, radius = StateLayerSize / 2,
        // enableFocusIndication = !useInsetRing) takes the switch's interactions and no colour of its own, and is
        // attached to the thumb, which is PressedHandleWidth wide while a press's ripple starts.
        _thumbRipple = SelectionIndication.Create(MaterialSwitch.StateLayerSize, MaterialSwitch.PressedHandleSize,
            followsFocus: MaterialRipple.DefaultFocusIndicator != MaterialFocusIndicator.InsetRing);
        _thumbRippleSurface = _thumbRipple.Wrap(_thumbCanvas, interactionSource).TestId("material-switch-thumb");
        AddChild(trackCanvas);
        AddChild(_thumbRippleSurface);
        this.InteractionStateFrom(interactionSource);
        Binding<bool>.Start(this, isChecked, static (node, value) => ((MaterialSwitchTrack)node).Retarget(value));
        Retarget(on);
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = constraints.Constrain(new Size(MaterialSwitch.TrackWidth, MaterialSwitch.TrackHeight));
        children[0].Measure(Constraints.Tight(size));
        children[0].Place(0, 0);
        float d = _handle.Value.Y;
        children[1].Measure(Constraints.Tight(new Size(MaterialSwitch.StateLayerSize, MaterialSwitch.StateLayerSize)));
        children[1].Place(_handle.Value.X + d / 2 - (MaterialSwitch.StateLayerSize / 2), (size.Height - MaterialSwitch.StateLayerSize) / 2);
        return size;
    }

    protected override void OnStateSourceChanged()
    {
        base.OnStateSourceChanged();
        Retarget(_checked());
        UpdateThumbRipple();
    }

    private void UpdateThumbRipple()
    {
        bool pressed = _interactionSource.GetInteraction() is { IsPressed: true } or { IsKeyPressed: true };
        if (pressed == _thumbRippleActive)
            return;
        _thumbRippleActive = pressed;
        if (pressed)
            _thumbRipple.Press(default); // An unbounded ripple starts at its centre.
        else
            _thumbRipple.Release();
    }

    private void Retarget(bool on)
    {
        bool pressed = _interactionSource.GetInteraction() is { IsPressed: true } or { IsKeyPressed: true };
        float targetSize = pressed ? MaterialSwitch.PressedHandleSize : on ? MaterialSwitch.SelectedHandleSize : MaterialSwitch.UnselectedHandleSize;
        float targetOffset = pressed
            ? on ? MaterialSwitch.PressedCheckedOffset : MaterialSwitch.PressedUncheckedOffset
            : on ? MaterialSwitch.CheckedOffset : MaterialSwitch.UncheckedOffset;
        Vector4 target = new(targetOffset, targetSize, 0, 0);
        AnimationClock? clock = WindowHost is { IsShowing: true } host ? host.Clock : null;
        if (_handleTarget == target)
            return;
        _handleTarget = target;
        if (clock is null || clock.ReducesMotion || pressed)
        {
            _animationClock?.Remove(this);
            _animationClock = null;
            _handle.SnapTo(target);
        }
        else
        {
            _handle.StartSpring(_handle.Value, target, MaterialMotionTokens.SpatialFast.At(this));
            _animationClock = clock;
            clock.Add(this);
        }
        InvalidateLayout();
        InvalidatePaint();
    }

    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        bool running = _handle.Advance(now, reduceMotion);
        InvalidateLayout();
        if (!running)
            _animationClock = null;
        return running;
    }

    protected override void OnUnmount()
    {
        _animationClock?.Remove(this);
        _animationClock = null;
        _handle.SnapTo(_handleTarget);
        if (_thumbRippleActive)
        {
            _thumbRipple.Cancel();
            _thumbRippleActive = false;
        }
        base.OnUnmount();
    }

    private void PaintThumb(CanvasContext context)
    {
        float diameter = _handle.Value.Y;
        float left = (context.Size.Width - diameter) / 2;
        float top = (context.Size.Height - diameter) / 2;
        bool on = _checked();
        bool disabled = context.IsDisabled;
        // Source: Switch.kt, SwitchColors.thumbColor(enabled, checked): the handle's colour answers the state and
        // nothing else, so a hover, a focus or a press does not change it.
        Color fill = context.Resolve(on ? MaterialColors.OnPrimary : MaterialColors.Outline);
        // Source: Switch.kt, SwitchDefaults.defaultSwitchColors: every disabled colour is composited over the surface,
        // so the handle is opaque over its track.
        Color surface = context.Resolve(MaterialColors.Surface);
        if (disabled)
            fill = on ? surface : Disabled(context.Resolve(MaterialColors.OnSurface), 0.38f, surface);
        context.FillRoundedRect(new Rect(left, top, diameter, diameter), new CornerRadii(diameter / 2), fill);
        if (_withIcon && on)
        {
            Color icon = context.Resolve(disabled ? MaterialColors.OnSurface : MaterialColors.OnPrimaryContainer);
            if (disabled)
                icon = Disabled(icon, 0.38f, surface);
            float cx = context.Size.Width / 2;
            float cy = context.Size.Height / 2;
            context.DrawLine(new Point(cx - 4, cy), new Point(cx - 1, cy + 3), icon, 2, StrokeCap.Square);
            context.DrawLine(new Point(cx - 1, cy + 3), new Point(cx + 5, cy - 3), icon, 2, StrokeCap.Square);
        }
    }

    private static Color Disabled(Color color, float opacity, Color surface) =>
        SelectionIndication.Over(color.WithAlpha(color.A * opacity), surface);

    private static void PaintTrack(CanvasContext context, Func<bool> isChecked)
    {
        bool on = isChecked();
        bool disabled = context.IsDisabled;
        Color fill = context.Resolve(on ? MaterialColors.Primary : MaterialColors.SurfaceContainerHighest);
        Color border = on ? Color.Transparent : context.Resolve(MaterialColors.Outline);
        if (disabled)
        {
            // Source: Switch.kt, SwitchDefaults.defaultSwitchColors.
            Color surface = context.Resolve(MaterialColors.Surface);
            fill = Disabled(context.Resolve(on ? MaterialColors.OnSurface : MaterialColors.SurfaceContainerHighest),
                MaterialSwitch.DisabledTrackOpacity, surface);
            border = on
                ? Color.Transparent
                : Disabled(context.Resolve(MaterialColors.OnSurface), MaterialSwitch.DisabledTrackOpacity, surface);
        }
        context.DrawRect(new Rect(0, 0, context.Size.Width, context.Size.Height), fill, border,
            on ? 0 : MaterialSwitch.TrackOutlineWidth,
            new CornerRadii(context.Size.Height / 2));
    }
}
