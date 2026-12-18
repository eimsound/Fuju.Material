using System.Numerics;
using Fuju.Animation;

namespace Fuju.Material;

/// <summary>
/// The content of a floating toolbar without a FAB, between its leading and trailing content: FloatingToolbar.kt's inner
/// Row (Column) with <c>minimumInteractiveBalancedPadding</c>. It also shows and hides the leading and trailing content
/// as the toolbar expands and collapses.
/// </summary>
internal sealed class MaterialFloatingToolbarContent : Layout, IAnimator
{
    private readonly Func<bool> _readExpanded;
    private readonly Reveal? _leading, _trailing;
    private readonly Scope _scope;
    private bool _expanded;
    private Track _reveal, _padding;
    private AnimationClock? _clock;

    internal MaterialFloatingToolbarContent(Node content, Node? leading, Node? trailing, bool vertical, Func<bool> expanded)
    {
        _readExpanded = expanded;
        _expanded = expanded();
        // Source: FloatingToolbar.kt, HorizontalFloatingToolbarLayout: the leading content enters with
        // `horizontalEnterTransition(expandFrom = Alignment.Start)` and leaves with
        // `horizontalExitTransition(shrinkTowards = Alignment.End)`, the trailing content with End and Start.
        // VerticalFloatingToolbarLayout: the leading content uses Alignment.Bottom for both, the trailing content
        // Alignment.Top for both.
        _leading = leading is null ? null : new Reveal(leading, vertical, enterAtEnd: vertical, exitAtEnd: true);
        _trailing = trailing is null ? null : new Reveal(trailing, vertical, enterAtEnd: !vertical, exitAtEnd: false);
        AddChild(content);
        _reveal.SnapTo(new Vector4(_expanded ? 1 : 0, 0, 0, 0));
        // Source: FloatingToolbar.kt, MinimumInteractiveBalancedPaddingNode: `Animatable(if (hasVisibleLeadingContent ||
        // hasVisibleTrailingContent) 0f else 1f)`.
        _padding.SnapTo(new Vector4(PaddingTarget, 0, 0, 0));
        _leading?.Show(_expanded, _expanded ? 1 : 0, settled: true);
        _trailing?.Show(_expanded, _expanded ? 1 : 0, settled: true);
        _scope = new Scope(Scope.Current, this);
        _scope.Run(() => Effect.Start(() =>
        {
            bool value = _readExpanded();
            if (value != _expanded)
                Apply(value);
        }));
    }

    /// <summary>The leading content's slot, or <see langword="null"/>.</summary>
    internal Node? Leading => _leading;

    /// <summary>The trailing content's slot, or <see langword="null"/>.</summary>
    internal Node? Trailing => _trailing;

    // Source: FloatingToolbar.kt, HorizontalFloatingToolbarLayout: `hasVisibleLeadingContent = expanded &&
    // leadingContent != null`, and the same for the trailing content.
    private bool HasVisibleLeading => _expanded && _leading is not null;

    private bool HasVisibleTrailing => _expanded && _trailing is not null;

    private float PaddingTarget => HasVisibleLeading || HasVisibleTrailing ? 0 : 1;

    private void Apply(bool expanded)
    {
        _expanded = expanded;
        float reveal = expanded ? 1 : 0, padding = PaddingTarget;
        if (_clock is not { ReducesMotion: false } clock)
        {
            _reveal.SnapTo(new Vector4(reveal, 0, 0, 0));
            _padding.SnapTo(new Vector4(padding, 0, 0, 0));
            Push(settled: true);
            return;
        }

        bool running = _reveal.IsActive;
        if (_leading is not null || _trailing is not null)
        {
            // Source: FloatingToolbar.kt, FloatingToolbarDefaults.horizontalEnterTransition and its three siblings:
            // expandHorizontally and shrinkHorizontally (expandVertically, shrinkVertically) with
            // FloatingToolbarDefaults.animationSpec, MotionSchemeKeyTokens.FastSpatial.
            _reveal.StartSpring(_reveal.Value, new Vector4(reveal, 0, 0, 0), MaterialMotionTokens.SpatialFast.At(this));
        }

        if (_padding.Target.X != padding || _padding.Value.X != padding)
        {
            // Source: FloatingToolbar.kt, MinimumInteractiveBalancedPaddingNode.updateAnimation, with
            // `animationSpec = MaterialTheme.motionScheme.defaultEffectsSpec()`.
            _padding.StartSpring(_padding.Value, new Vector4(padding, 0, 0, 0), MaterialMotionTokens.EffectsDefault.At(this));
        }

        Push(settled: false, keepAlignment: running);
        clock.Add(this);
    }

    private void Push(bool settled, bool keepAlignment = false)
    {
        float reveal = _reveal.Value.X;
        _leading?.Show(_expanded, reveal, settled, keepAlignment);
        _trailing?.Show(_expanded, reveal, settled, keepAlignment);
        InvalidateLayout();
    }

    /// <inheritdoc/>
    protected override void OnMount()
    {
        _clock = WindowHost?.Clock;
        if (_reveal.IsActive || _padding.IsActive)
            _clock?.Add(this);
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        _clock?.Remove(this);
        _clock = null;
        _reveal.SnapTo(new Vector4(_expanded ? 1 : 0, 0, 0, 0));
        _padding.SnapTo(new Vector4(PaddingTarget, 0, 0, 0));
        Push(settled: true);
    }

    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        bool reveal = _reveal.IsActive && _reveal.Advance(now, reduceMotion);
        bool padding = _padding.IsActive && _padding.Advance(now, reduceMotion);
        Push(settled: !reveal, keepAlignment: true);
        return reveal || padding;
    }

    // Source: FloatingToolbar.kt, MinimumInteractiveBalancedPaddingNode.measure.
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        if (children.Count == 0)
            return default;
        LayoutChild content = children[0];
        Size size = content.Measure(constraints);
        float vertical = 0, horizontal = 0;
        // "Resolve the top and left paddings from the alignment lines whenever either of the leading or trailing
        // content is missing."
        if ((!HasVisibleLeading || !HasVisibleTrailing) && MinimumInteractiveLines.TryGet(content.Node, out float left, out float top))
        {
            float progress = _padding.Value.X;
            vertical = top * progress;
            horizontal = left * progress;
        }

        // "In case the vertical alignment offset is greater than the horizontal alignment offset, we add additional
        // horizontal padding to balance the paddings", and the other way round for the height.
        float width = size.Width + MathF.Round(MathF.Max(0, (vertical - horizontal) * 2));
        float height = size.Height + MathF.Round(MathF.Max(0, (horizontal - vertical) * 2));
        content.Place((width - size.Width) / 2, (height - size.Height) / 2);
        return new Size(width, height);
    }

    /// <summary>
    /// The leading or the trailing content: Compose's AnimatedVisibility with an expand and a shrink transition, which
    /// clips the content to a box that grows from nothing to the content's size and back.
    /// </summary>
    private sealed class Reveal : Layout
    {
        private readonly Node _content;
        private readonly bool _vertical, _enterAtEnd, _exitAtEnd;
        private float _progress;
        private bool _atEnd, _settled = true;

        internal Reveal(Node content, bool vertical, bool enterAtEnd, bool exitAtEnd)
        {
            _content = content;
            _vertical = vertical;
            _enterAtEnd = enterAtEnd;
            _exitAtEnd = exitAtEnd;
            AddChild(content);
            ClipsContent = true;
        }

        internal void Show(bool expanded, float progress, bool settled, bool keepAlignment = false)
        {
            // Source: animation EnterExitTransition.kt, ExpandShrinkModifierNode.measure: the alignment is taken when
            // the transition starts and kept until it has settled.
            if (!keepAlignment)
                _atEnd = expanded ? _enterAtEnd : _exitAtEnd;
            _settled = settled;
            _progress = progress;
            // Compose's AnimatedVisibility takes content that has left out of the composition.
            bool present = expanded || !settled;
            if (_content.IsVisible != present)
                _content.Visible(present);
            InvalidateLayout();
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            if (children.Count == 0)
                return default; // The content has left: a hidden child is not laid out.
            Size full = children[0].Measure(new Constraints(0, constraints.MaxWidth, 0, constraints.MaxHeight));
            if (_settled)
            {
                children[0].Place(0, 0);
                return full;
            }

            // Source: the same measure: `currentSize = constraints.constrain(animSize)`, and the content is placed at
            // `currentAlignment.align(target, currentSize, LayoutDirection.Ltr)`: at the box's left or top for Start
            // and Top, with its far edge on the box's far edge for End and Bottom. The alignment is resolved as in a
            // left-to-right layout whatever the layout's direction, so Start is the left.
            float length = _vertical ? full.Height : full.Width;
            float max = _vertical ? constraints.MaxHeight : constraints.MaxWidth;
            float current = MathF.Min(MathF.Max(0, MathF.Round(length * _progress)), max);
            bool atEnd = _atEnd;
            // A Fuju layout's x runs from the logical start, so the left is the end in a right-to-left layout.
            if (!_vertical && IsRightToLeft)
                atEnd = !atEnd;
            float at = atEnd ? current - length : 0;
            if (_vertical)
            {
                children[0].Place(0, at);
                return new Size(full.Width, current);
            }

            children[0].Place(at, 0);
            return new Size(current, full.Height);
        }
    }
}
