using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;




/// <summary>Anchored results viewport whose height follows the docked SearchBar size transition.</summary>
internal sealed class MaterialSearchResultsViewport : Layout, IAnimator
{
    private static readonly Easing EnterEasing = MaterialMotion.EmphasizedDecelerate;
    private static readonly Easing ExitEasing = Easing.CubicBezier(0, 1, 0, 1); // Source: SearchBar.kt AnimationExitEasing.
    private readonly MaterialSearchBarNode _owner;
    private AnimationClock? _clock;
    private float _height = 1;
    private float _from = 1;
    private float _to;
    private long _start = -1;
    private long _duration;
    private long _delay;
    private Easing _easing;

    internal MaterialSearchResultsViewport(MaterialSearchBarNode owner, Node content)
    {
        _owner = owner;
        AddChild(content);
    }

    internal float CurrentHeight => _height;

    internal void RetargetOwnerHeight(float ownerHeight) => SetExpanded(_owner.IsExpanded, ownerHeight);

    protected override void OnMount()
    {
        _clock = WindowHost?.Clock;
        SetExpanded(_owner.IsExpanded);
    }

    protected override void OnUnmount()
    {
        _clock?.Remove(this);
        _clock = null;
        _start = -1;
    }

    internal void SetExpanded(bool expanded, float? ownerHeight = null)
    {
        float maxHeight = (ownerHeight ?? _owner.WindowHost?.Size.Height ?? MaterialSearchBarDefaults.ResultsMinHeight) *
            MaterialSearchBarDefaults.DropdownResultsMaxRatio;
        float target = expanded ? maxHeight : 0;
        bool snap = _clock is null || _clock.ReducesMotion;
        if (MathF.Abs(target - _to) < 0.01f && (!snap || MathF.Abs(target - _height) < 0.01f))
            return;
        if (snap)
        {
            _clock?.Remove(this);
            _height = _to = target;
            _start = -1;
            _owner.ReportProgress(target > 0 ? 1 : 0);
            InvalidateLayout();
            return;
        }
        _from = _height;
        _to = target;
        _duration = (expanded ? MaterialMotion.Long4 : MaterialMotion.Medium3).Ticks;
        _delay = MaterialMotion.Short2.Ticks;
        _easing = expanded ? EnterEasing : ExitEasing;
        _start = -1;
        _clock!.Add(this);
    }

    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        if (reduceMotion)
        {
            _height = _to;
            _owner.ReportProgress(_to > 0 ? 1 : 0);
            InvalidateLayout();
            return false;
        }
        if (_start < 0)
            _start = now.Ticks;
        long elapsed = Math.Max(0, now.Ticks - _start - _delay);
        float progress = _duration <= 0 ? 1 : Math.Clamp(elapsed / (float)_duration, 0, 1);
        _height = _from + (_to - _from) * _easing.Evaluate(progress);
        _owner.ReportProgress(progress);
        InvalidateLayout();
        return progress < 1;
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float screenLimit = _owner.WindowHost is { } ownerHost
            ? ownerHost.Size.Height * MaterialSearchBarDefaults.DropdownResultsMaxRatio
            : MaterialSearchBarDefaults.ResultsMinHeight;
        float heightLimit = Math.Clamp(_height, 0, MathF.Min(constraints.MaxHeight, screenLimit));
        float minHeight = MathF.Min(MaterialSearchBarDefaults.ResultsMinHeight, heightLimit);
        Size size = children[0].Measure(new Constraints(constraints.MinWidth, constraints.MaxWidth, minHeight, heightLimit));
        children[0].Place(0, 0);
        return constraints.Constrain(new Size(size.Width, size.Height));
    }
}
