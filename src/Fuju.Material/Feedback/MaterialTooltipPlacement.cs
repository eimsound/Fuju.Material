namespace Fuju.Material;

/// <summary>The preferred side of an anchor for its tooltip.</summary>
// Source: Tooltip.kt, TooltipAnchorPosition.
public enum MaterialTooltipAnchorPosition
{
    /// <summary>Above the anchor.</summary>
    Above,
    /// <summary>Below the anchor.</summary>
    Below,
    /// <summary>To the left in either reading direction.</summary>
    Left,
    /// <summary>To the right in either reading direction.</summary>
    Right,
    /// <summary>To the left in left-to-right text, to the right in right-to-left text.</summary>
    Start,
    /// <summary>To the right in left-to-right text, to the left in right-to-left text.</summary>
    End,
}

/// <summary>Places a tooltip inside its declaring window, even on a desktop with a larger screen work area.</summary>
internal sealed class MaterialTooltipPlacement(Node anchor, MaterialTooltipAnchorPosition position, float gap,
    MaterialTooltipState state)
{
    private static readonly WindowExtensionSlot<ActiveTooltips> Open = new();
    private readonly Signal<bool> _alternate = new(false);
    private readonly Signal<Point> _offset = new(default);
    private WindowHost? _owner;
    private Size _size;
    private Signal<float>? _centre;
    internal float Centre => (_centre ??= new Signal<float>(0)).Value;
    private Action? _resize;
    internal Size Area { get; private set; }
    private bool Vertical => position is MaterialTooltipAnchorPosition.Above or MaterialTooltipAnchorPosition.Below;

    internal PopupDirection First => Vertical ? PopupDirection.Above : PopupDirection.Start;
    internal PopupDirection Second => Vertical ? PopupDirection.Below : PopupDirection.End;
    internal bool Alternate() => _alternate.Value;
    internal Point Offset() => _offset.Value;

    // Ours: a tooltip can stay open while its page scrolls or changes direction.
    // Follow the laid-out anchor only for the lifetime of the open popup.
    private sealed class ActiveTooltips : WindowExtension
    {
        internal readonly List<MaterialTooltipPlacement> Items = [];
        internal MaterialTooltipState? Current;

        public override void OnAfterLayout()
        {
            foreach (MaterialTooltipPlacement item in Items)
                item.Update();
        }
    }

    internal void Attach(Action resize)
    {
        _resize = resize;
        _owner = anchor.WindowHost;
        Area = _owner?.Size ?? default;
        _owner?.GetOrCreateExtension(Open, static () => new ActiveTooltips()).Items.Add(this);
    }

    // Source: Tooltip.kt, TooltipStateImpl.show and BasicTooltipDefaults.GlobalMutatorMutex.
    // Ours: each Fuju window has its own keyboard and popup stack. A replacement in the same
    // window releases the previous tooltip without restoring focus over the new one.
    internal void Claim()
    {
        if (_owner?.GetExtension(Open) is not { } active || ReferenceEquals(active.Current, state))
            return;
        var previous = active.Current;
        active.Current = state;
        previous?.CloseWithoutRestoringFocus();
    }

    internal void Detach()
    {
        if (_owner?.GetExtension(Open) is { } active)
        {
            if (ReferenceEquals(active.Current, state))
                active.Current = null;
            active.Items.Remove(this);
            if (active.Items.Count == 0)
                _owner.SetExtension(Open, null);
        }
        _owner = null;
        _resize = null;
        _centre = null;
    }

    internal void Measured(Size size)
    {
        _size = size;
        Update();
    }

    private void Update()
    {
        if (_owner is null || !anchor.IsMounted)
            return;
        // Source: Tooltip.kt, TooltipPositionProviderImpl. Centre on the other axis, flip to
        // the opposite side at the window edge and clamp both coordinates to the window.
        Size area = _owner.Size;
        if (area != Area)
        {
            Area = area;
            _resize?.Invoke();
        }
        Rect box = anchor.SettledBoundsInWindow;
        if (_centre is not null)
            _centre.Value = Vertical ? box.Left + box.Width / 2 : box.Top + box.Height / 2;
        float x = box.Left + (box.Width - _size.Width) / 2;
        float y = box.Top + (box.Height - _size.Height) / 2;
        if (Vertical)
        {
            bool below = position == MaterialTooltipAnchorPosition.Below;
            if (below ? box.Bottom + gap + _size.Height > area.Height : box.Top < _size.Height + gap)
                below = !below;
            y = below ? box.Bottom + gap : box.Top - _size.Height - gap;
            _alternate.Value = below;
        }
        else
        {
            bool rtl = anchor.IsRightToLeft;
            bool right = position switch
            {
                MaterialTooltipAnchorPosition.Start => rtl,
                MaterialTooltipAnchorPosition.End => !rtl,
                _ => position == MaterialTooltipAnchorPosition.Right,
            };
            if (right ? box.Right + gap + _size.Width > area.Width : box.Left < _size.Width + gap)
                right = !right;
            x = right ? box.Right + gap : box.Left - _size.Width - gap;
            _alternate.Value = right != rtl;
        }
        _offset.Value = new Point(Math.Clamp(x, 0, Math.Max(0, area.Width - _size.Width)) - x,
            Math.Clamp(y, 0, Math.Max(0, area.Height - _size.Height)) - y);
    }
}
