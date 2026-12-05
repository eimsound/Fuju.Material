using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// A docked search bar in one surface: the field, a divider and a bounded results table inside the same container, which
/// is SearchBar.kt's <c>DockedSearchBar</c>.
/// </summary>
/// <remarks>
/// <para>
/// The container takes <c>SearchViewTokens.DockedContainerShape</c> (a 28 dp corner) on the surface container role, and is
/// between <c>SearchBarMinWidth</c> 360 and <c>SearchBarMaxWidth</c> 720 wide. While it is expanded a divider in
/// <c>Outline</c> separates the field from the table, and the table takes between
/// <c>DockedExpandedTableMinHeight</c> 240 dp (coerced to the cap) and two thirds of the window.
/// </para>
/// <para>
/// The other docked form, a dropdown beside the field, is <see cref="MaterialSearchBar.Create"/>; this one shares its field,
/// its query binding, its keyboard navigation and the result builders.
/// </para>
/// </remarks>
public sealed class MaterialDockedSearchBarNode : Layout, IAnimator
{
    private const int HeaderIndex = 0, DividerIndex = 1, ResultsIndex = 2;

    private readonly Action<string> _onQueryChanged;
    private readonly Action<string> _onSubmit;
    private readonly Signal<bool> _expanded = new(false);
    private readonly Signal<string> _boundQuery;
    private readonly MaterialSearchBarState? _state;
    private Animated<float>? _progress;
    private Effect? _effect;
    private float _shown;
    private float _target;
    private long _startsAt = -1;
    private Node? _activeResult;
    private bool _pushing;

    internal MaterialDockedSearchBarNode(Func<string> query, Action<string> onQueryChanged, string name,
        Action<string> onSubmit, Func<Node> results, MaterialSearchBarState? state = null)
    {
        _state = state;
        _onQueryChanged = onQueryChanged;
        _onSubmit = onSubmit;
        // One surface: the bar's container draws the tone and the corner, so the field inside it is flat — no pill of its
        // own and no focus border, which is what the reference's docked bar shows.
        Field = MaterialSearchField.Create(query, OnFieldChanged, name)
            .Background(Color.Transparent)
            .Border(0, Color.Transparent)
            .CornerRadius(0)
            .Padding(new Insets(16, 0, 8, 0));
        Field.OnFocusChanged(focused =>
        {
            if (focused)
                Expand();
        });
        Field.OnControlKeyDown(OnKeyDown, first: true);
        // The same header an expanded search view draws: the search glyph while the bar is closed, Back while it is open.
        Node header = MaterialSearchHeader.Create(Field, () => IsExpanded, Collapse);
        AddChild(header);

        Divider = Stack().Height(1).Background(MaterialSearchBarDefaults.DividerColor).TestId("material-docked-search-divider")
            .AccessibilityHidden();
        AddChild(Divider);

        Results = ScrollView(Column(results())
                .Padding(MaterialSearchBarDefaults.ResultsInset)
                .AlignItems(Align.Stretch))
            .ScrollBars(true)
            .Focusable(false)
            // Source: SearchBar.kt, DockedEnterTransition/DockedExitTransition are fadeIn + expandVertically on one tween,
            // so the table's opacity is the same curve and the same progress as its height.
            .Opacity(() => Math.Clamp(_shown, 0, 1))
            .TestId("material-docked-search-results");
        AddChild(Results);

        // Clipped, so the table can keep its full height for focus and scrolling while the bar shows only what the
        // expansion has uncovered.
        this.Background(MaterialSearchBarDefaults.ContainerColor)
            .CornerRadius(new RelativeCornerRadii(MaterialSearchBarDefaults.DockedCorner))
            .Elevation(MaterialSearchBarDefaults.ContainerElevation)
            .Clip();

        _boundQuery = new Signal<string>(query() ?? string.Empty);
        Binding<string>.Start(this, query, static (node, value) => ((MaterialDockedSearchBarNode)node).SetBoundQuery(value));
        // The state pushes its target: a plain property is not a signal, so a binding over it would never fire.
        if (state is not null)
            state.TargetChanged += SetExpanded;
    }

    /// <summary>The search editor.</summary>
    public TextEditorNode Field { get; }

    /// <summary>The divider between the field and the table.</summary>
    public Node Divider { get; }

    /// <summary>The results table beneath the field.</summary>
    public ScrollViewNode Results { get; }

    /// <summary>Whether the table is expanded.</summary>
    public bool IsExpanded => _expanded.Value;

    /// <summary>Expands the table.</summary>
    public void Expand()
    {
        if (IsEffectivelyEnabled && IsMounted)
            SetExpanded(true);
    }

    /// <summary>Collapses the table without changing the query.</summary>
    public void Collapse()
    {
        _activeResult = null;
        SetExpanded(false);
    }

    /// <summary>Clears the query and notifies the caller that owns it.</summary>
    public void ClearQuery()
    {
        _boundQuery.Value = string.Empty;
        _onQueryChanged(string.Empty);
        _pushing = true;
        Field.Text = string.Empty;
        _pushing = false;
    }

    private void SetExpanded(bool expanded)
    {
        _expanded.Value = expanded;
        if (_state is { } driven)
            driven.SnapTo(expanded ? MaterialSearchBarValue.Expanded : MaterialSearchBarValue.Collapsed);
        if (_progress is null || WindowHost is not { } host)
        {
            InvalidateLayout();
            return;
        }

        _target = expanded ? 1 : 0;
        if (host.Clock.ReducesMotion)
        {
            _progress.SnapTo(_target);
            _shown = _target;
            InvalidateLayout();
            return;
        }

        // Source: SearchBar.kt, DockedEnterTransition/DockedExitTransition: both wait AnimationDelayMillis
        // (MotionTokens.DurationShort2) and then run one tween — 600 ms EmphasizedDecelerate in, 350 ms
        // CubicBezier(0, 1, 0, 1) out — so the height and the fade move together.
        _startsAt = host.Clock.Now.Ticks + MaterialMotion.Short2.Ticks;
        host.WakeAt(this, TimeSpan.FromTicks(_startsAt));
    }

    /// <summary>Starts the docked tween once its delay has passed.</summary>
    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        if (_startsAt < 0 || now.Ticks < _startsAt || _progress is null)
            return false;
        _startsAt = -1;
        _ = _progress.AnimateTo(_target, reduceMotion
            ? new Motion(TimeSpan.Zero)
            : _target > 0
                ? new Motion(MaterialMotion.Long4, MaterialMotion.EmphasizedDecelerate)
                : new Motion(MaterialMotion.Medium3, Easing.CubicBezier(0f, 1f, 0f, 1f))); // Source: SearchBar.kt, AnimationExitEasing.
        return false;
    }

    /// <inheritdoc/>
    protected override void OnMount()
    {
        _shown = _expanded.Value ? 1 : 0;
        _progress = Animated.Create(_shown, WindowHost?.Clock);
        _effect = Effect.Start(() =>
        {
            _shown = _progress!.Value;
            _state?.Advance(_shown);
            InvalidateLayout();
        });
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        if (_state is { } driven)
            driven.TargetChanged -= SetExpanded;
        _effect?.Dispose();
        _effect = null;
        _progress?.Stop();
        _progress = null;
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        // SearchBarMinWidth to SearchBarMaxWidth, and the table from DockedExpandedTableMinHeight (coerced to the cap) to
        // two thirds of the window.
        float width = constraints.HasBoundedWidth
            ? Math.Clamp(constraints.MaxWidth, MaterialSearchBarDefaults.MinWidth, MaterialSearchBarDefaults.MaxWidth)
            : MaterialSearchBarDefaults.MinWidth;
        // The header is the field's height while the bar is closed and FullScreenHeaderContainerHeight once it opens: the
        // reference animates between the two with the expansion.
        float field = MaterialSearchBarDefaults.InputFieldHeight +
            ((MaterialSearchBarDefaults.HeaderHeight - MaterialSearchBarDefaults.InputFieldHeight) * Math.Clamp(_shown, 0, 1));
        float windowHeight = WindowHost?.Size.Height ?? MaterialSearchBarDefaults.ResultsMinHeight;
        float cap = windowHeight * MaterialSearchBarDefaults.DockedResultsMaxRatio;
        float floor = MathF.Min(MaterialSearchBarDefaults.ResultsMinHeight, cap);
        Size natural = children[ResultsIndex].Measure(new Constraints(width, width, 0, MathF.Max(0, cap)));
        float target = _expanded.Value ? Math.Clamp(natural.Height, floor, MathF.Max(floor, cap)) : 0;
        float shown = Math.Clamp(_shown, 0, 1);

        children[HeaderIndex].Measure(Constraints.Tight(new Size(width, field)));
        children[HeaderIndex].Place(0, 0);
        float height = field;
        float divider = shown > 0.5f ? 1 : 0;
        children[DividerIndex].Measure(Constraints.Tight(new Size(width, divider)));
        children[DividerIndex].Place(0, height);
        height += divider;
        children[ResultsIndex].Measure(Constraints.Tight(new Size(width, MathF.Max(1, target))));
        children[ResultsIndex].Place(0, height);
        height += target * shown;

        return constraints.Constrain(new Size(width, height));
    }

    private void OnFieldChanged(string value)
    {
        if (_pushing)
            return;
        _boundQuery.Value = value;
        _onQueryChanged(value);
        if (Field.IsFocused)
            Expand();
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
        _pushing = true;
        Field.Text = next;
        _pushing = false;
    }

    private void OnKeyDown(KeyEventArgs e)
    {
        if (e.Kind != KeyEventKind.Down || e.Handled || Field.IsComposing)
            return;
        if (e.Key.Named == NamedKey.Escape && _expanded.Value)
        {
            Collapse();
            e.Handled = true;
        }
        else if (_expanded.Value && e.Key.Named is NamedKey.ArrowDown or NamedKey.ArrowUp)
        {
            _activeResult = MaterialSearchField.Move(_activeResult,
                e.Key.Named == NamedKey.ArrowDown ? 1 : -1, Results, node => Scroller.BringIntoView(node));
            e.Handled = true;
        }
        else if (e.Key.Named == NamedKey.Enter)
        {
            Node? active = MaterialSearchField.Contains(_activeResult, Results) ? _activeResult : null;
            if (active?.InvokeClick() != true)
            {
                _onSubmit(Field.Text);
                Collapse();
            }

            e.Handled = true;
        }
    }
}
