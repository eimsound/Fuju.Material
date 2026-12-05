using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>A non-modal, caller-controlled standard drawer. Compose 1.5.0 uses a 360dp maximum drawer width.</summary>
public sealed class MaterialDismissibleNavigationDrawerNode : Layout
{
    private readonly Func<bool> _open;
    private readonly Action<bool> _change;
    private readonly Func<int> _selected;
    private readonly Node _sheet;
    private readonly List<Node> _destinations = new();
    private Animated<float>? _progress;
    private Effect? _effect;
    private float _frame;
    private Node? _opener;
    private bool _isOpen;

    internal MaterialDismissibleNavigationDrawerNode(Func<bool> open, Action<bool> change, Func<int> selected,
        Action<int> select, MaterialNavigationEntry[] entries, Node content, Node? header, string name)
    {
        ArgumentNullException.ThrowIfNull(open);
        ArgumentNullException.ThrowIfNull(change);
        ArgumentNullException.ThrowIfNull(content);
        _open = open;
        _change = change;
        _selected = selected;
        AddChild(Stack(content).AlignItems(Align.Stretch));
        _sheet = MaterialNavigationDrawer.Sheet(selected, select, entries, header, false, name, _destinations);
        AddChild(_sheet);
        _isOpen = open();
        ApplyInteractivity();
        Binding<bool>.Start(this, open, static (n, _) => ((MaterialDismissibleNavigationDrawerNode)n).Update());
        this.OnControlKeyDown(e =>
        {
            if (e.Kind != KeyEventKind.Down || e.Handled || !_isOpen || e.Key.Named != NamedKey.Escape)
            {
                return;
            }
            _change(false);
            e.Handled = true;
        }, first: true);
        this.Clip();
    }

    /// <inheritdoc/>
    protected override void OnMount()
    {
        WindowHost host = WindowHost!;
        _isOpen = _open();
        Animated<float> progress = Animated.Create(_isOpen ? 1f : 0f, host.Clock);
        _progress = progress;
        _frame = progress.Value;
        ApplyInteractivity();
        _effect = Effect.Start(() =>
        {
            _frame = Math.Clamp(progress.Value, 0, 1);
            _sheet.Visible(_isOpen || _frame > 0.001f);
            InvalidateLayout();
        });
        if (!_isOpen)
        {
            return;
        }
        _opener = host.FocusedNode;
        FocusDestination();
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        _effect?.Dispose();
        _effect = null;
        _progress?.Stop();
        _progress = null;
        _opener = null;
    }

    private void Update()
    {
        if (_progress is null)
        {
            return;
        }
        bool opening = _open();
        if (opening == _isOpen)
        {
            return;
        }
        bool focusWasInDrawer = FocusIsInDrawer();
        _isOpen = opening;
        if (opening)
        {
            _opener = WindowHost?.FocusedNode;
        }
        ApplyInteractivity();
        if (opening)
            FocusDestination();
        else if (focusWasInDrawer && _opener is { IsMounted: true, IsFocusable: true } opener)
            opener.Focus();

        float target = opening ? 1 : 0;
        if (WindowHost!.Clock.ReducesMotion)
            _progress.SnapTo(target);
        else
            _ = _progress.AnimateTo(target, opening ? MaterialMotion.SpatialDefault : MaterialMotion.EffectsFast);
    }

    private void ApplyInteractivity()
    {
        _sheet.Visible(_isOpen || _frame > 0.001f).Enabled(_isOpen).AccessibilityHidden(!_isOpen);
    }

    private bool FocusIsInDrawer()
    {
        for (Node? node = WindowHost?.FocusedNode; node is not null; node = node.Parent)
            if (node == _sheet)
            {
                return true;
            }
        return false;
    }

    private void FocusDestination()
    {
        int index = _selected();
        if ((uint)index < (uint)_destinations.Count && _destinations[index].Focus())
        {
            return;
        }
        foreach (Node destination in _destinations)
            if (destination.Focus())
            {
                return;
            }
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float minWidth = constraints.HasBoundedWidth ? constraints.MaxWidth : constraints.MinWidth;
        float minHeight = constraints.HasBoundedHeight ? constraints.MaxHeight : constraints.MinHeight;
        LayoutChild page = children[0];
        Size size = page.Measure(new Constraints(minWidth, constraints.MaxWidth, minHeight, constraints.MaxHeight));
        float width = Math.Min(MaterialNavigationDrawer.ContainerWidth, size.Width);
        page.Place(_frame * width, 0);
        if (children.Count > 1)
        {
            LayoutChild sheet = children[1];
            sheet.Measure(Constraints.Tight(new Size(width, size.Height)));
            sheet.Place((_frame - 1) * width, 0);
        }
        return size;
    }
}
