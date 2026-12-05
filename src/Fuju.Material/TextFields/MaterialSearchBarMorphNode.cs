using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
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
    private readonly Node _lead;
    private readonly Signal<float> _growth = new(0);
    private Animated<float>? _progress;
    private Effect? _effect;
    private MorphSurface? _surface;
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
        Field = MaterialSearchField.Create(query, OnFieldChanged, name)
            .Background(Color.Transparent).Border(0, Color.Transparent).CornerRadius(0)
            .Padding(new Insets(0, 0, 0, MaterialSearchBarDefaults.ResultsInset));
        Field.OnControlKeyDown(OnKeyDown, first: true);
        Results = ScrollView(Column(results())
                .Padding(MaterialSearchBarDefaults.ResultsInset)
                .AlignItems(Align.Stretch))
            .ScrollBars(true)
            .Focusable(false)
            .TestId("material-search-results");
        _lead = Stack(Icon(Glyphs.Search).Width(24).Height(24))
            .Width(MaterialSearchBarDefaults.IconSlot).AlignItems(Align.Center)
            .AccessibilityHidden().TestId("material-search-glyph");
        AddChild(_lead);
        AddChild(Field);
        // A press anywhere on the field opens the search, as the reference's bar expands as soon as it takes focus.
        this.OnPointerPressed(_ => State.Expand());
        _boundQuery = new Signal<string>(query() ?? string.Empty);
        Binding<string>.Start(this, query, static (node, value) => ((MaterialSearchBarMorphNode)node).SetBoundQuery(value));
        State.TargetChanged += OnTargetChanged;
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
        // The bar releases the field before the grown surface takes it: Detach clears the parent and ReplaceChildren drops
        // the slot, since a node left in the array but unmounted would be painted without a host. A surface left behind by
        // an earlier search lets go of both its occupants first, so neither still claims a parent.
        if (Field.Parent is { } holder && holder != this)
        {
            holder.Detach(Field);
            if (holder is MorphSurface stale)
                stale.Empty();
            else
                holder.ReplaceChildren(default);
        }

        Detach(Field);
        ReplaceChildren([_lead]);
        // Open, the field sits in the same header the full-screen search uses: Back in a 48 dp slot, then the field 16 dp
        // in, which is where its text starts once the search has grown.
        Field.Padding(new Insets(16, 0, 8, 0));
        if (Results.Parent is { } resultsHolder)
        {
            resultsHolder.Detach(Results);
            if (resultsHolder is MorphSurface stale)
                stale.Empty();
            else
                resultsHolder.ReplaceChildren(default);
        }

        _lead.IsVisible = false;
        Node header = MaterialSearchHeader.Create(Field, () => IsExpanded, Collapse);
        _header = header;
        _surface = new MorphSurface(header, Results, MaterialSearchBarDefaults.DockedCorner, _growth)
        {
            // The field takes focus once the overlay has laid it out, which is the first frame after it moved there.
            FirstLayout = () => Field.Focus(),
        };
        _overlay = new MorphLayout(_surface, _collapsed, host, _growth);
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
        if (_header is { } header)
        {
            header.Detach(Field);
            header.ReplaceChildren(default);
            _header = null;
        }

        surface.Empty();
        Field.Padding(new Insets(0, 0, 0, MaterialSearchBarDefaults.ResultsInset));
        AddChild(Field);
        _lead.IsVisible = true;
        InvalidateLayout();
        host.RemoveOverlay(_overlay);
        _overlay = null;
        _surface = null;
        if (IsMounted)
            Field.Focus();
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
                (_overlay as MorphLayout)?.Relayout();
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
                owner.Detach(Field);
                if (owner is MorphSurface went)
                {
                    went.Empty();
                }
                else
                {
                    owner.ReplaceChildren(default);
                }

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
        float width = constraints.HasBoundedWidth ? constraints.MaxWidth : MaterialSearchBarDefaults.MinWidth;
        Size size = constraints.Constrain(new Size(width, MaterialSearchBarDefaults.InputFieldHeight));
        float height = MaterialSearchBarDefaults.InputFieldHeight;
        float left = MaterialSearchBarDefaults.IconSlot + MaterialSearchBarDefaults.IconOffset;
        for (int i = 0; i < children.Count; i++)
        {
            if (ReferenceEquals(children[i].Node, _lead))
            {
                children[i].Measure(Constraints.Tight(new Size(MaterialSearchBarDefaults.IconSlot, height)));
                children[i].Place(0, 0);
            }
            else
            {
                children[i].Measure(Constraints.Tight(new Size(Math.Max(0, size.Width - left), height)));
                children[i].Place(left, 0);
            }
        }

        // With the search open the field lives in the grown surface, which paints the container the bar handed over.
        return size;
    }

    /// <inheritdoc/>
    protected override void PaintContent(PaintContext context)
    {
        if (Field.Parent != this || Bounds.Width <= 0 || Bounds.Height <= 0)
            return;
        context.FillQuad(new Rect(0, 0, Bounds.Width, Bounds.Height),
            context.Theme.Get(MaterialSearchBarDefaults.ContainerColor), default, default,
            new CornerRadii(MaterialSearchBarDefaults.DockedCorner));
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

/// <summary>Places the growing surface between the field's own bounds and the window.</summary>
internal sealed class MorphLayout : Layout
{
    private readonly Node _scrim;
    private readonly Rect _from;
    private readonly WindowHost _host;
    private readonly MorphSurface _surface;
    private readonly Signal<float> _progress;

    internal MorphLayout(MorphSurface surface, Rect from, WindowHost host, Signal<float> progress)
    {
        _from = from;
        _host = host;
        _surface = surface;
        _progress = progress;
        // The dimming is a layer of its own: hanging its opacity on the root would fade the search with it. Tracked, so it
        // follows the growth — a plain read would freeze at the value it had when it was built.
        _scrim = Stack().Background(MaterialColors.Scrim)
            .Opacity(() => 0.32f * Math.Clamp(_progress.Value, 0, 1));
        AddChild(_scrim);
        AddChild(surface);
    }

    /// <summary>Lays the overlay out again, which is what moves the surface as the search grows.</summary>
    internal void Relayout() => InvalidateLayout();

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = constraints.Constrain(new Size(_host.Size.Width, _host.Size.Height));
        children[0].Measure(Constraints.Tight(size));
        children[0].Place(0, 0);

        float progress = Math.Clamp(_progress.Value, 0, 1);
        float x = Lerp(_from.X, 0, progress);
        float y = Lerp(_from.Y, 0, progress);
        float width = Lerp(_from.Width, size.Width, progress);
        float height = Lerp(_from.Height, size.Height, progress);
        children[1].Measure(Constraints.Tight(new Size(Math.Min(width, size.Width), Math.Min(height, size.Height))));
        children[1].Place(Math.Max(0, Math.Min(x, size.Width - width)), Math.Max(0, Math.Min(y, size.Height - height)));
        return size;
    }

    private static float Lerp(float from, float to, float amount) => from + ((to - from) * amount);
}

/// <summary>
/// The surface a search grows into: the field at the top, the results beneath it, and the container both sit on, its corner
/// closing from 28 dp to square as the search carries it over the window.
/// </summary>
internal sealed class MorphSurface : Layout
{
    private const int HeaderIndex = 0, ResultsIndex = 1;
    private readonly float _collapsedCorner;
    private readonly Signal<float> _progress;

    internal MorphSurface(Node header, Node results, float collapsedCorner, Signal<float> progress)
    {
        _collapsedCorner = collapsedCorner;
        _progress = progress;
        AddChild(header);
        AddChild(results);
    }

    /// <summary>Runs once, on the first layout, which is when the field it holds has bounds to be focused with.</summary>
    internal Action? FirstLayout { get; set; }

    /// <summary>How far the search has grown: 0 at the field's own bounds, 1 filling the window.</summary>
    internal float Progress => Math.Clamp(_progress.Value, 0, 1);

    /// <summary>
    /// How visible the results are. The reference fades them in after the growth has started and out as it closes
    /// (AnimationForContentFadeInSpec and FadeOutSpec); the fade here rides the growth's own timeline, showing from a third
    /// of the way there, since both are driven by the one expansion the caller can also steer.
    /// </summary>
    private float Content => Math.Clamp((Progress - 0.33f) / 0.67f, 0, 1);


    /// <summary>Repaints the surface while the search it belongs to moves.</summary>
    internal void Invalidate()
    {
        InvalidateLayout();
        InvalidatePaint();
    }

    /// <summary>
    /// Lets go of everything it holds: every child is detached, which clears its parent, before the slots are dropped. A
    /// child left in the array unmounted would be painted without a host, and one left with a parent could not be reused.
    /// </summary>
    internal void Empty()
    {
        for (int i = Children.Length - 1; i >= 0; i--)
            Detach(Children[i]);
        ReplaceChildren(default);
    }

    /// <inheritdoc/>
    protected override void PaintContent(PaintContext context)
    {
        Size size = Bounds.Size;
        if (size.Width <= 0 || size.Height <= 0)
            return;
        context.FillQuad(new Rect(0, 0, size.Width, size.Height),
            context.Theme.Get(MaterialSearchBarDefaults.ContainerColor), default, default,
            new CornerRadii(_collapsedCorner * (1 - Progress)));
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = constraints.Constrain(new Size(constraints.MaxWidth, constraints.MaxHeight));
        // The header is the field's own height while the search is closed and FullScreenHeaderContainerHeight once it is
        // open, growing between them with the expansion, as SearchBarLayout's animated top padding does.
        float header = MaterialSearchBarDefaults.InputFieldHeight
            + (2 * MaterialSearchBarDefaults.VerticalPadding * Progress);
        children[HeaderIndex].Measure(Constraints.Tight(new Size(size.Width, header)));
        children[HeaderIndex].Place(0, 0);
        float resultsTop = Math.Min(size.Height, header);
        children[ResultsIndex].Measure(Constraints.Tight(new Size(size.Width, Math.Max(0, size.Height - resultsTop))));
        children[ResultsIndex].Place(0, resultsTop);
        children[ResultsIndex].Node.Opacity(Content);
        if (size.Width > 0 && size.Height > 0 && FirstLayout is { } first)
        {
            FirstLayout = null;
            first();
        }

        return size;
    }
}
