using Fuju.Animation;
using Fuju.Input;
using Fuju.Platform;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// The reference's <c>SearchBar</c>: a field in the page that grows into a search view filling the window and shrinks back
/// to the field when it closes.
/// </summary>
/// <remarks>
/// <para>
/// One field serves both states, as it does in SearchBar.kt: opening moves the field into the grown surface and closing
/// moves it back, so its text, caret and input-method state carry across.
/// </para>
/// <para>
/// The surface keeps the field's 28 dp corner while it is closed and squares off as it covers the window, painting the
/// corner from the expansion's progress, and the results fade in once that expansion is under way.
/// </para>
/// </remarks>
public sealed class MaterialSearchBarMorphNode : Layout, IAnimator
{
    private readonly Action<string> _onQueryChanged;
    private readonly Action<string> _onSubmit;
    private readonly Signal<string> _boundQuery;
    private readonly MaterialSearchPill _pill;
    private readonly Node _lead;
    private readonly Signal<float> _growth = new(0);
    private Animated<float>? _progress;
    private Effect? _effect;
    private MaterialSearchMorphSurface? _surface;
    private Node? _header;
    private Node? _overlay;
    private Rect _collapsed;
    private float _shown;
    private long _startsAt = -1;
    private bool _closing;

    internal MaterialSearchBarMorphNode(Func<string> query, Action<string> onQueryChanged, string name,
        Action<string> onSubmit, Func<Node> results, MaterialSearchBarState? state)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(onQueryChanged);
        ArgumentNullException.ThrowIfNull(onSubmit);
        ArgumentNullException.ThrowIfNull(results);
        _onQueryChanged = onQueryChanged;
        _onSubmit = onSubmit;
        State = state ?? new MaterialSearchBarState();
        // The bar's own pill is behind the field, so the field is the flat form every search view uses, with the same insets
        // it keeps once the search has grown: its text starts 16 dp after the leading slot in both states.
        Field = MaterialSearchField.CreateFlat(query, OnFieldChanged, name);
        Field.OnControlKeyDown(OnKeyDown, first: true);
        Results = ScrollView(Column(results())
                .Padding(MaterialSearchBarDefaults.ResultsInset)
                .AlignItems(Align.Stretch))
            .ScrollBars(true)
            .Focusable(false)
            .TestId("material-search-results");
        _lead = MaterialSearchPill.CreateLead();
        // One pill, the same one an app bar's search slot draws: the glyph in its 48 dp slot and the field beside it.
        _pill = new MaterialSearchPill(_lead, Field);
        AddChild(_pill);
        // A press anywhere on the field opens the search, as the reference's bar expands as soon as it takes focus.
        this.OnPointerPressed(_ => State.Expand());
        _boundQuery = new Signal<string>(query() ?? string.Empty);
        Binding<string>.Start(this, query, static (node, value) => ((MaterialSearchBarMorphNode)node).SetBoundQuery(value));
    }

    /// <summary>The search editor, the same node whether the search is closed or open.</summary>
    public TextEditorNode Field { get; }

    /// <summary>The results the search shows while it is open.</summary>
    public ScrollViewNode Results { get; }

    /// <summary>The search's expansion, which the caller may drive.</summary>
    public MaterialSearchBarState State { get; }

    /// <summary>Whether the search is open, or opening.</summary>
    public bool IsExpanded => State.TargetValue == MaterialSearchBarValue.Expanded;

    /// <summary>How far the search has grown, from 0 at the field to 1 covering the window.</summary>
    public float Progress => _shown;

    /// <summary>Opens the search into a search view.</summary>
    public void Expand() => State.Expand();

    /// <summary>Closes it, returning the field to the page.</summary>
    public void Collapse() => State.Collapse();

    private void OnTargetChanged(bool expanded)
    {
        if (expanded)
            Open();

        if (WindowHost is not { } host || _progress is null)
        {
            InvalidateLayout();
            return;
        }

        // Source: SearchBar.kt, the bar's expansion: one tween each way, emphasized in and a fast settle out, started after
        // MotionTokens.DurationShort2 as the docked bar's transitions are.
        _closing = !expanded;
        if (host.Clock.ReducesMotion)
        {
            _progress.SnapTo(expanded ? 1 : 0);
            _shown = _progress.Value;
            _growth.Value = _shown;
            FinishIfClosed();
            InvalidateLayout();
            return;
        }

        _startsAt = host.Clock.Now.Ticks + MaterialMotion.Short2.Ticks;
        host.WakeAt(this, TimeSpan.FromTicks(_startsAt));
    }

    /// <summary>Turns the search into a search view over the window, taking its one field with it.</summary>
    private void Open()
    {
        if (_overlay is not null || WindowHost is not { } host || !IsMounted)
            return;

        _collapsed = AbsoluteBounds(this);
        // A search that was interrupted can leave the field or the results claimed by a surface that is gone; both are let
        // go of before this one takes them, and the pill gives its field up so the bar can keep its place without it.
        Release(Field);
        Release(Results);
        _pill.ReleaseField();
        _pill.Opacity(0);

        Node header = MaterialSearchHeader.Create(Field, () => IsExpanded, Collapse);
        _header = header;
        _surface = new MaterialSearchMorphSurface(header, Results, MaterialSearchBarDefaults.DockedCorner, _growth)
        {
            // The field takes focus once the overlay has laid it out, which is the first frame after it moved there.
            FirstLayout = () => Field.Focus(),
        };
        _overlay = new MaterialSearchMorphOverlay(_surface, _collapsed, host, _growth);
        host.ShowOverlay(_overlay, modal: true);
        // The field is focused once its new tree has mounted: a detached field must not hold focus while it is painted.
        host.WakeAt(this, host.Clock.Now);
    }

    /// <summary>Puts the field back in the page once the search has shrunk to it.</summary>
    private void FinishIfClosed()
    {
        if (!_closing || _shown > 0.001f)
            return;
        if (_surface is not { } surface || _overlay is null || WindowHost is not { } host)
            return;

        _closing = false;
        // The field leaves the header first, then the surface drops everything it holds — the header and the results — so
        // neither keeps a parent the next search would trip over.
        Release(Field);
        _header = null;
        surface.Empty();
        _pill.RestoreField(Field);
        _pill.Opacity(1);
        InvalidateLayout();
        host.RemoveOverlay(_overlay);
        _overlay = null;
        _surface = null;
        if (IsMounted)
            Field.Focus();
    }

    /// <summary>
    /// Takes a node out of whatever holds it — the pill, a header, or a surface left over from an earlier search — clearing
    /// its parent and its slot. A node left in a parent's array unmounted would be painted without a host, and one left with
    /// a parent could not be taken by the next search.
    /// </summary>
    private void Release(Node node)
    {
        // The pill gives its field up itself, keeping its leading slot (see MaterialSearchPill.ReleaseField).
        if (node.Parent is not { } holder || holder == this || holder == _pill)
            return;
        holder.Detach(node);
        if (holder is MaterialSearchMorphSurface surface)
            surface.Empty();
        else
            holder.ReplaceChildren(default);
    }

    private void OnFieldChanged(string value)
    {
        _boundQuery.Value = value;
        _onQueryChanged(value);
    }

    private void SetBoundQuery(string? value)
    {
        string next = value ?? string.Empty;
        if (string.Equals(next, _boundQuery.Peek(), StringComparison.Ordinal) &&
            string.Equals(next, Field.Text, StringComparison.Ordinal))
        {
            return;
        }

        _boundQuery.Value = next;
        Field.Text = next;
    }

    private void OnKeyDown(KeyEventArgs e)
    {
        if (e.Kind != KeyEventKind.Down || e.Handled || Field.IsComposing)
            return;
        if (e.Key.Named == NamedKey.Escape && IsExpanded)
        {
            State.Collapse();
            e.Handled = true;
        }
        else if (e.Key.Named == NamedKey.Enter)
        {
            _onSubmit(Field.Text);
            e.Handled = true;
        }
    }

    /// <summary>Starts the growth or the shrink once its delay has passed, and focuses the field once it has moved.</summary>
    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        if (_startsAt < 0 || now.Ticks < _startsAt || _progress is null)
            return false;
        _startsAt = -1;
        _ = _progress.AnimateTo(IsExpanded ? 1 : 0, reduceMotion
            ? new Motion(TimeSpan.Zero)
            : IsExpanded
                ? new Motion(MaterialMotion.Long4, MaterialMotion.EmphasizedDecelerate)
                : new Motion(MaterialMotion.Medium3, Easing.CubicBezier(0f, 1f, 0f, 1f))); // Source: SearchBar.kt, AnimationExitEasing.
        return false;
    }

    /// <inheritdoc/>
    protected override void OnMount()
    {
        State.TargetChanged += OnTargetChanged;
        _shown = State.Progress;
        _growth.Value = _shown;
        _progress = Animated.Create(_shown, WindowHost?.Clock);
        _effect = Effect.Start(() =>
        {
            if (_progress is null)
                return;
            bool moved = Math.Abs(_progress.Value - _shown) > 0.0001f;
            _shown = _progress.Value;
            _growth.Value = _shown;
            State.Advance(_shown);
            if (moved)
            {
                // The grown surface is not a descendant of the bar: its own place is lerped between the bar's bounds and the
                // window by the overlay's layout, so that layout has to run again on every frame the growth moves.
                (_overlay as MaterialSearchMorphOverlay)?.Relayout();
                _surface?.Invalidate();
                InvalidateLayout();
            }

            FinishIfClosed();
        });
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        State.TargetChanged -= OnTargetChanged;
        _effect?.Dispose();
        _effect = null;
        _progress?.Stop();
        _progress = null;
        if (_overlay is not null && WindowHost is { } host)
        {
            if (Field.Parent is { } owner && owner != this)
            {
                Release(Field);
                AddChild(Field);
            }

            host.RemoveOverlay(_overlay);
            _overlay = null;
            _surface = null;
        }
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = children[0].Measure(constraints);
        children[0].Place(0, 0);
        return constraints.Constrain(size);
    }

    private static Rect AbsoluteBounds(Node node)
    {
        float x = 0, y = 0;
        for (Node? current = node; current is not null; current = current.Parent)
        {
            x += current.Bounds.X;
            y += current.Bounds.Y;
        }

        return new Rect(x, y, node.Bounds.Width, node.Bounds.Height);
    }
}
