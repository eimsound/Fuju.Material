using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Platform;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>A caller-controlled modal drawer over a page, with a dismissible scrim and Escape handling.</summary>
public sealed class MaterialModalNavigationDrawerNode : Layout
{
    private readonly Func<bool> _isOpen;
    private readonly Action<bool> _onOpenChanged;
    private readonly Func<int> _selected;
    private readonly Action<int> _onSelected;
    private readonly MaterialNavigationEntry[] _entries;
    private readonly Node? _header;
    private readonly string _accessibleName;
    private Node? _content;
    private WindowHost? _host;
    private Node? _returnFocus;
    private Node? _lastPageFocus;
    private MaterialNavigationDrawerOverlay? _overlay;
    private bool _closing;

    internal MaterialModalNavigationDrawerNode(Func<bool> isOpen, Action<bool> onOpenChanged, Func<int> selected, Action<int> select,
        MaterialNavigationEntry[] entries, Node content, Node? header, string name)
    {
        ArgumentNullException.ThrowIfNull(isOpen);
        ArgumentNullException.ThrowIfNull(onOpenChanged);
        ArgumentNullException.ThrowIfNull(selected);
        ArgumentNullException.ThrowIfNull(select);
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(content);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _isOpen = isOpen;
        _onOpenChanged = onOpenChanged;
        _selected = selected;
        _onSelected = select;
        _entries = entries;
        _content = content;
        _header = header;
        _accessibleName = name;
        TrackPageFocus(content);
        Binding<bool>.Start(this, isOpen, static (node, _) => ((MaterialModalNavigationDrawerNode)node).OnOpenStateChanged());
        AddChild(content);
    }

    /// <inheritdoc/>
    protected override void OnMount()
    {
        _host = WindowHost;
        OnOpenStateChanged();
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        if (_overlay is { } overlay)
        {
            overlay.Progress.Stop();
            _host?.RemoveOverlay(overlay);
        }
        _overlay = null;
        _host = null;
    }

    /// <summary>Whether the caller currently reports this drawer as open.</summary>
    public bool IsOpen => _isOpen();
    /// <summary>The current full-window scrim node, or null when no modal overlay is mounted.</summary>
    public Node? DismissLayer => _overlay is { IsMounted: true } overlay ? overlay.Scrim : null;
    /// <summary>The current modal drawer surface, or null when no modal overlay is mounted.</summary>
    public Node? DrawerSurface => _overlay is { IsMounted: true } overlay ? overlay.Sheet : null;
    /// <summary>Requests the parent state owner to open or close the drawer.</summary>
    public void SetOpen(bool open) { if (IsMounted && _isOpen() != open) _onOpenChanged(open); }

    internal void RestoreFocus()
    {
        Node? target = _returnFocus ?? _lastPageFocus;
        if (target is { IsMounted: true, IsFocusable: true } && target.Focus())
            _returnFocus = null;
    }

    private void TrackPageFocus(Node node)
    {
        node.OnFocusChanged(focused => { if (focused) _lastPageFocus = node; });
        foreach (Node child in node.Children)
            TrackPageFocus(child);
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size child = children[0].Measure(constraints);
        Size size = constraints.Constrain(new Size(float.IsFinite(constraints.MaxWidth) ? constraints.MaxWidth : child.Width,
            float.IsFinite(constraints.MaxHeight) ? constraints.MaxHeight : child.Height));
        children[0].Place(0, 0);
        return size;
    }

    private void OnOpenStateChanged()
    {
        InvalidateLayout();
        if (_host is not { } host || !IsMounted)
            return;

        if (_isOpen())
        {
            MaterialNavigationDrawerOverlay overlay;
            if (_overlay is { } previous)
            {
                previous.Progress.Stop();
                if (previous.IsMounted)
                    host.RemoveOverlay(previous);
                overlay = previous;
            }
            else
            {
                var destinations = new List<Node>(_entries.Length);
                overlay = new MaterialNavigationDrawerOverlay(this, host.Clock, _entries, _selected, _onSelected,
                    _header, _accessibleName, destinations);
                _overlay = overlay;
            }
            _closing = false;
            _returnFocus = host.FocusedNode ?? _lastPageFocus;
            host.ShowOverlay(overlay, modal: true);
            overlay.Progress.AnimateTo(1, MaterialMotion.SpatialDefault);
            overlay.FocusSelectedDestination();
        }
        else if (_overlay is { } current && !_closing)
        {
            _closing = true;
            current.OnClosing();
            _ = FinishClose(current);
        }
    }

    private async Task FinishClose(MaterialNavigationDrawerOverlay overlay)
    {
        bool reached = await overlay.Progress.AnimateTo(0, MaterialMotion.SpatialDefault);
        if (reached && _closing && ReferenceEquals(_overlay, overlay))
        {
            _host?.RemoveOverlay(overlay);
            RestoreFocus();
            _closing = false;
        }
    }
}
