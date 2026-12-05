using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Creates Material 3's docked search field and its anchored expanded results surface.</summary>
public static class MaterialSearchBar
{
    /// <summary>Creates a search bar whose query is owned by the caller.</summary>
    /// <param name="query">The current query.</param>
    /// <param name="onQueryChanged">Receives each edited query.</param>
    /// <param name="accessibleName">The field's accessible name.</param>
    /// <param name="onSubmit">Receives the query when Enter is pressed.</param>
    /// <param name="results">Builds expanded results. Arrow keys move among tab stops, and Enter invokes the active result's click action.</param>
    /// <param name="state">
    /// The bar's expansion, if the caller drives it; without one the bar expands when its field is focused, as it always
    /// has.
    /// </param>
    public static MaterialSearchBarNode Create(
        Func<string> query,
        Action<string> onQueryChanged,
        string accessibleName,
        Action<string> onSubmit,
        Func<Node> results,
        MaterialSearchBarState? state = null)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(onQueryChanged);
        ArgumentException.ThrowIfNullOrWhiteSpace(accessibleName);
        ArgumentNullException.ThrowIfNull(onSubmit);
        ArgumentNullException.ThrowIfNull(results);
        return new MaterialSearchBarNode(query, onQueryChanged, accessibleName, onSubmit, results, state);
    }

    /// <summary>
    /// The height of a docked bar while it is collapsed, from SearchBarTokens.ContainerHeight: only its field.
    /// </summary>
    public const float DockedHeight = MaterialSearchHeader.CollapsedHeight;

    /// <summary>
    /// The height of a search's header while it is open, from SearchViewTokens.FullScreenHeaderContainerHeight: a docked
    /// bar's grows to it as it opens, and an expanded search keeps it.
    /// </summary>
    public const float HeaderHeight = MaterialSearchHeader.Height;

    /// <summary>The shortest a search bar's results table gets, from SearchBar.kt's DockedExpandedTableMinHeight.</summary>
    public const float ResultsMinHeight = MaterialSearchBarTokens.ResultsMinHeight;

    /// <summary>
    /// Creates the reference's <c>SearchBar</c>: a field in the page that grows into a search view filling the window, one
    /// field node throughout, and shrinks back to itself when it closes.
    /// </summary>
    /// <param name="query">The current query.</param>
    /// <param name="onQueryChanged">Receives each edited query.</param>
    /// <param name="accessibleName">The field's accessible name.</param>
    /// <param name="onSubmit">Receives the query when Enter is pressed.</param>
    /// <param name="results">Builds the results the search view shows.</param>
    /// <param name="state">The search's expansion, if the caller drives it.</param>
    public static MaterialSearchBarMorphNode SearchBar(
        Func<string> query,
        Action<string> onQueryChanged,
        string accessibleName,
        Action<string> onSubmit,
        Func<Node> results,
        MaterialSearchBarState? state = null) =>
        new(query, onQueryChanged, accessibleName, onSubmit, results, state);

    /// <summary>
    /// Creates the reference's <c>DockedSearchBar</c>: the field, a divider and a bounded results table in one container.
    /// </summary>
    /// <param name="query">The current query.</param>
    /// <param name="onQueryChanged">Receives each edited query.</param>
    /// <param name="accessibleName">The field's accessible name.</param>
    /// <param name="onSubmit">Receives the query when Enter is pressed.</param>
    /// <param name="results">Builds the table's rows; the arrow keys move through their tab stops.</param>
    /// <param name="state">The bar's expansion, if the caller drives it.</param>
    public static MaterialDockedSearchBarNode DockedSearchBar(
        Func<string> query,
        Action<string> onQueryChanged,
        string accessibleName,
        Action<string> onSubmit,
        Func<Node> results,
        MaterialSearchBarState? state = null) =>
        Docked(query, onQueryChanged, accessibleName, onSubmit, results, state);

    /// <summary>
    /// Creates the reference's docked dropdown, <c>ExpandedDockedSearchBarWithGap</c>: the field with its own surface and a
    /// table hanging <see cref="MaterialSearchBarDefaults.DropdownGap"/> below it.
    /// </summary>
    /// <param name="query">The current query.</param>
    /// <param name="onQueryChanged">Receives each edited query.</param>
    /// <param name="accessibleName">The field's accessible name.</param>
    /// <param name="onSubmit">Receives the query when Enter is pressed.</param>
    /// <param name="results">Builds the dropdown's rows.</param>
    /// <param name="state">The bar's expansion, if the caller drives it.</param>
    public static MaterialSearchBarNode DockedSearchBarWithGap(
        Func<string> query,
        Action<string> onQueryChanged,
        string accessibleName,
        Action<string> onSubmit,
        Func<Node> results,
        MaterialSearchBarState? state = null) =>
        Create(query, onQueryChanged, accessibleName, onSubmit, results, state);

    /// <summary>
    /// Creates the reference's <c>TopSearchBar</c>: a search field in an app bar row, with the bar's navigation and actions
    /// beside it.
    /// </summary>
    /// <param name="query">The current query.</param>
    /// <param name="onQueryChanged">Receives each edited query.</param>
    /// <param name="accessibleName">The field's accessible name.</param>
    /// <param name="onSubmit">Receives the query when Enter is pressed.</param>
    /// <param name="results">Builds the table the bar shows while the field has focus.</param>
    /// <param name="navigation">The app bar's leading slot, or <see langword="null"/>.</param>
    /// <param name="actions">The app bar's trailing slot, or <see langword="null"/>.</param>
    public static Node TopSearchBar(
        Func<string> query,
        Action<string> onQueryChanged,
        string accessibleName,
        Action<string> onSubmit,
        Func<Node> results,
        Node? navigation = null,
        Node? actions = null)
    {
        Node bar = Docked(query, onQueryChanged, accessibleName, onSubmit, results);
        return MaterialAppBar.Search(bar, navigation, actions, accessibleName + " app bar");
    }

    /// <summary>
    /// Creates the single-surface docked search bar: the field, a divider and a bounded results table in one container,
    /// which is SearchBar.kt's <c>DockedSearchBar</c>.
    /// </summary>
    /// <param name="query">The current query.</param>
    /// <param name="onQueryChanged">Receives each edited query.</param>
    /// <param name="accessibleName">The field's accessible name.</param>
    /// <param name="onSubmit">Receives the query when Enter is pressed.</param>
    /// <param name="results">Builds the table's rows; the arrow keys move through their tab stops.</param>
    /// <param name="state">The bar's expansion, if the caller drives it.</param>
    public static MaterialDockedSearchBarNode Docked(
        Func<string> query,
        Action<string> onQueryChanged,
        string accessibleName,
        Action<string> onSubmit,
        Func<Node> results,
        MaterialSearchBarState? state = null)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(onQueryChanged);
        ArgumentException.ThrowIfNullOrWhiteSpace(accessibleName);
        ArgumentNullException.ThrowIfNull(onSubmit);
        ArgumentNullException.ThrowIfNull(results);
        return new MaterialDockedSearchBarNode(query, onQueryChanged, accessibleName, onSubmit, results, state);
    }
}

/// <summary>A docked Material search field with a bounded, light-dismiss results popup.</summary>
/// <remarks>
/// Arrow keys keep editing focus in the field while moving an active focus indication through eligible results.
/// When the results are open, the first press on the clear button dismisses the popup. A second press clears the query.
/// </remarks>
public sealed class MaterialSearchBarNode : Layout
{
    private static readonly Motion ResultsFadeIn = new(MaterialMotion.Long4, MaterialMotion.EmphasizedDecelerate);
    private static readonly Motion ResultsFadeOut = new(MaterialMotion.Medium3, Easing.CubicBezier(0, 1, 0, 1)); // Source: SearchBar.kt, AnimationExitEasing.
    private static readonly WindowExtensionSlot<SearchWindowResizeExtension> s_resizeExtension = new();

    private readonly Action<string> _onQueryChanged;
    private readonly Action<string> _onSubmit;
    private readonly Func<Node> _results;
    private readonly Signal<bool> _expanded = new(false);
    private readonly MaterialSearchBarState? _state;
    private readonly Signal<string> _boundQuery;
    private SearchResultsViewport? _resultsViewport;
    private Node? _activeResult;
    private bool _pushing;

    internal MaterialSearchBarNode(Func<string> query, Action<string> onQueryChanged, string name, Action<string> onSubmit,
        Func<Node> results, MaterialSearchBarState? state = null)
    {
        _state = state;
        _onQueryChanged = onQueryChanged;
        _onSubmit = onSubmit;
        _results = results;
        Field = MaterialSearchField.Create(query, OnFieldChanged, name);
        Field.OnFocusChanged(OnFocusChanged);
        Field.OnControlKeyDown(OnKeyDown, first: true);
        // SearchBarDefaults.InputField leads with the search glyph inside its own surface: the bar draws the pill and the
        // field lies flat in it, so the glyph and the text share one surface rather than the glyph floating beside a pill.
        Field.Background(Color.Transparent).Border(0, Color.Transparent).CornerRadius(0).Padding(new Insets(0, 0, 8, 0));
        RowLayout box = Row(Stack(Icon(Glyphs.Search).Width(24).Height(24)).Width(48).Height(56)
                .AlignItems(Align.Center).AccessibilityHidden(),
            Field.Grow()).AlignItems(Align.Center).Padding(start: MaterialSearchBarTokens.IconOffset)
            .Background(MaterialColors.SurfaceContainerHigh).CornerRadius(MaterialShapes.Full).Clip()
            .TestId("material-search-field");
        Positional = box;
        AddChild(Positional);
        _boundQuery = new Signal<string>(query() ?? string.Empty);
        Binding<string>.Start(this, query, static (node, value) => ((MaterialSearchBarNode)node).SetBoundQuery(value));

        Popup = ShowPopup(() => _expanded.Value, () =>
        {
            _resultsViewport = new SearchResultsViewport(this,
                ScrollView(Column(_results())
                    .Padding(MaterialSearchBarTokens.ResultsPadding)
                    .AlignItems(Align.Stretch))
                .ScrollBars(true)
                .Focusable(false)
                .Background(MaterialColors.SurfaceContainerHigh)
                .Foreground(MaterialColors.OnSurface)
                .CornerRadius(MaterialSearchBarTokens.ResultsRadius)
                .Elevation(MaterialSearchBarTokens.ResultsElevation));
            return _resultsViewport
            // Source: SearchBar.kt, DockedEnterTransition and DockedExitTransition. The viewport animates size;
            // the popup's own style supplies the paired fade while preserving native placement/light-dismiss.
            .Enter(static style => style.Opacity(0))
            .EnterTiming(StyleProperties.Opacity, ResultsFadeIn, MaterialMotion.Short2)
            .Exit(static style => style.Opacity(0))
            .ExitTiming(StyleProperties.Opacity, ResultsFadeOut, MaterialMotion.Short2);
        }, new PopupOptions
        {
            Anchor = Positional,
            Direction = PopupDirection.Below,
            Align = PopupAlign.Start,
            Gap = MaterialSearchBarTokens.ResultsGap,
            MatchesAnchorWidth = true,
            // The results viewport applies the pinned screen-height ratio against its owning window.
            MaxSize = new Size(float.PositiveInfinity, float.PositiveInfinity),
            Adjustments = PopupAdjustments.All,
            LightDismiss = true,
            TakesKeyboard = false,
            Dismissed = Collapse,
        });
        AttachFragment(Popup);
    }

    /// <summary>The Fuju single-line text editor used for query input.</summary>
    public TextEditorNode Field { get; }

    /// <summary>The surface the field sits in: the pill a dropdown anchors to.</summary>
    public Node Positional { get; }

    /// <summary>The anchored expanded results popup.</summary>
    public PopupNode Popup { get; }

    /// <summary>Whether the results popup is expanded.</summary>
    public bool IsExpanded => _expanded.Value;

    /// <inheritdoc/>
    protected override void OnMount()
    {
        WindowHost?.GetOrCreateExtension(s_resizeExtension, static () => new SearchWindowResizeExtension()).Add(this);
        if (_state is { } driven)
        {
            driven.TargetChanged += OnTargetChanged;
            _expanded.Value = driven.TargetValue == MaterialSearchBarValue.Expanded;
            _resultsViewport?.SetExpanded(_expanded.Value);
        }
    }

    /// <summary>Follows the state the caller drives the bar with.</summary>
    private void OnTargetChanged(bool expanded)
    {
        _expanded.Value = expanded;
        _resultsViewport?.SetExpanded(expanded);
    }

    /// <summary>Expands the results surface when the field is focused.</summary>
    public void Expand()
    {
        if (IsEffectivelyEnabled && IsMounted)
        {
            _expanded.Value = true;
            _resultsViewport?.SetExpanded(true);
        }
    }

    /// <summary>Collapses the results surface without changing the query.</summary>
    public void Collapse()
    {
        _activeResult = null;
        _expanded.Value = false;
        _resultsViewport?.SetExpanded(false);
    }

    /// <summary>Clears the query and notifies the caller that owns it.</summary>
    public void ClearQuery()
    {
        _boundQuery.Value = string.Empty;
        _onQueryChanged(string.Empty);
        _pushing = true;
        Field.Text = string.Empty;
        _pushing = false;
        _expanded.Value = IsEffectivelyEnabled && IsFieldFocused;
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = children[0].Measure(constraints);
        children[0].Place(0, 0);
        return constraints.Constrain(size);
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        if (_state is { } driven)
            driven.TargetChanged -= OnTargetChanged;
        Collapse();
        WindowHost?.GetExtension(s_resizeExtension)?.Remove(this);
    }

    private void OwnerResized(Size size) => _resultsViewport?.RetargetOwnerHeight(size.Height);

    /// <summary>Tells a caller-driven state how far the bar has drawn itself.</summary>
    internal void ReportProgress(float progress) => _state?.Advance(progress);

    private void OnFieldChanged(string value)
    {
        if (_pushing)
            return;
        _boundQuery.Value = value;
        _onQueryChanged(value);
        _expanded.Value = IsEffectivelyEnabled && IsFieldFocused;
        _resultsViewport?.SetExpanded(_expanded.Value);
    }

    private bool IsFieldFocused => Field.IsFocused;

    private void OnFocusChanged(bool focused)
    {
        if (focused)
        {
            if (_state is { } driven)
            {
                driven.Expand();
                return;
            }

            Expand();
        }
        // Moving keyboard focus into a result control must leave the anchored surface open. The popup itself
        // light-dismisses when focus leaves its owning window or the user presses Escape.
    }

    private void SetBoundQuery(string? value)
    {
        string next = value ?? string.Empty;
        if (string.Equals(next, _boundQuery.Peek(), StringComparison.Ordinal) && string.Equals(next, Field.Text, StringComparison.Ordinal))
            return;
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
            if (_state is { } driven)
                driven.Collapse();
            else
                Collapse();
            e.Handled = true;
        }
        else if (_expanded.Value && e.Key.Named is NamedKey.ArrowDown or NamedKey.ArrowUp)
        {
            MoveActiveResult(e.Key.Named == NamedKey.ArrowDown ? 1 : -1);
            e.Handled = true;
        }
        else if (e.Key.Named == NamedKey.Enter)
        {
            if (CurrentActiveResult()?.InvokeClick() != true)
            {
                _onSubmit(Field.Text);
                Collapse();
            }
            e.Handled = true;
        }
    }

    private void MoveActiveResult(int step)
    {
        List<Node> candidates = new();
        if (Popup.Popup?.Root is { } root)
            CollectFocusableResults(root, candidates);
        Node? active = CurrentActiveResult();
        int index = active is null ? -1 : candidates.IndexOf(active);
        int next = index < 0
            ? (step > 0 ? 0 : candidates.Count - 1)
            : (index + step + candidates.Count) % candidates.Count;
        _activeResult = candidates.Count == 0 ? null : candidates[next];
        if (_activeResult is { } result)
        {
            result.Focus();
            Scroller.BringIntoView(result);
        }
    }

    private Node? CurrentActiveResult()
    {
        if (!_expanded.Value)
            return null;
        Node? active = _activeResult;
        if (active is null || !active.IsMounted || !active.IsTabStop || !active.IsEffectivelyEnabled ||
            Popup.Popup?.Root is not { } root || !IsDescendantOf(active, root))
        {
            _activeResult = null;
            return null;
        }
        return active;
    }

    private static void CollectFocusableResults(Node node, List<Node> candidates)
    {
        if (node.IsMounted && node.IsEffectivelyEnabled && node.IsTabStop)
            candidates.Add(node);
        foreach (Node child in node.Children)
            CollectFocusableResults(child, candidates);
    }

    private static bool IsDescendantOf(Node node, Node ancestor)
    {
        for (Node? current = node; current is not null; current = current.Parent)
            if (current == ancestor)
                return true;
        return false;
    }

    private sealed class SearchWindowResizeExtension : WindowExtension
    {
        private readonly List<MaterialSearchBarNode> _searchBars = [];

        internal void Add(MaterialSearchBarNode searchBar)
        {
            if (!_searchBars.Contains(searchBar))
                _searchBars.Add(searchBar);
        }

        internal void Remove(MaterialSearchBarNode searchBar) => _searchBars.Remove(searchBar);

        public override void OnResized(Size size)
        {
            foreach (MaterialSearchBarNode searchBar in _searchBars)
                searchBar.OwnerResized(size);
        }
    }
}

/// <summary>The parts both search bar presentations build the same way.</summary>
internal static class MaterialSearchField
{
    /// <summary>
    /// The editable field of a search bar: a full-round surface on the container role, the search input role, a clear
    /// button, and the "Search" placeholder.
    /// </summary>
    internal static TextEditorNode Create(Func<string> query, Action<string> onChanged, string name) =>
        Create(query, onChanged, name, flat: false);

    /// <summary>
    /// The same field with no surface of its own, for a search view whose container is already the surface. It is the one
    /// field every search in this package uses: a bar in the page draws the pill, the search view draws the container, and
    /// the field between them is identical — same type, role, clear button and 56 dp height, 16 dp in at the start.
    /// </summary>
    internal static TextEditorNode CreateFlat(Func<string> query, Action<string> onChanged, string name) =>
        Create(query, onChanged, name, flat: true);

    /// <summary>The insets a flat search field sits with: 16 dp in at the start, where its text begins after the slot.</summary>
    internal static readonly Insets FlatPadding = new(16, 0, 8, 0);

    private static TextEditorNode Create(Func<string> query, Action<string> onChanged, string name, bool flat)
    {
        TextEditorNode field = TextField(query, onChanged)
            .Role(SemanticRole.SearchInput)
            .AccessibleName(name)
            .ClearButton(true)
            .TextStyle(MaterialTypography.BodyLarge)
            .Foreground(MaterialColors.OnSurface)
            // A search field has no outline: its surface is its shape, where the core field's frame draws one.
            .Border(0, Color.Transparent)
            .MinHeight(MaterialSearchBarTokens.FieldHeight);
        field = flat
            ? field.Background(Color.Transparent).CornerRadius(0).Padding(FlatPadding)
            : field.Background(MaterialColors.SurfaceContainerHigh).CornerRadius(MaterialShapes.Full).Padding(new Insets(16));
        field.PlaceholderText = "Search";
        return field;
    }

    /// <summary>Moves keyboard focus to a result, brings it into view, and wraps around the list.</summary>
    internal static Node? Move(Node? active, int step, Node resultsRoot, Action<Node> bring)
    {
        var candidates = new List<Node>();
        Collect(resultsRoot, candidates);
        if (candidates.Count == 0)
            return null;
        int index = active is null ? -1 : candidates.IndexOf(active);
        int next = index < 0
            ? (step > 0 ? 0 : candidates.Count - 1)
            : (index + step + candidates.Count) % candidates.Count;
        Node result = candidates[next];
        result.Focus();
        bring(result);
        return result;
    }

    /// <summary>Whether a node is still a mounted, usable result under the given root.</summary>
    internal static bool Contains(Node? node, Node root) =>
        node is { IsMounted: true, IsTabStop: true, IsEffectivelyEnabled: true } &&
        (ReferenceEquals(node, root) || IsDescendantOf(node, root));

    internal static void Collect(Node node, List<Node> candidates)
    {
        if (node.IsMounted && node.IsEffectivelyEnabled && node.IsTabStop)
            candidates.Add(node);
        foreach (Node child in node.Children)
            Collect(child, candidates);
    }

    internal static bool IsDescendantOf(Node node, Node ancestor)
    {
        for (Node? current = node; current is not null; current = current.Parent)
            if (ReferenceEquals(current, ancestor))
                return true;
        return false;
    }
}



/// <summary>Anchored results viewport whose height follows the docked SearchBar size transition.</summary>
internal sealed class SearchResultsViewport : Layout, IAnimator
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

    internal SearchResultsViewport(MaterialSearchBarNode owner, Node content)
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
        float maxHeight = (ownerHeight ?? _owner.WindowHost?.Size.Height ?? MaterialSearchBarTokens.ResultsMinHeight) *
            MaterialSearchBarTokens.ResultsMaxHeightScreenRatio;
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
            ? ownerHost.Size.Height * MaterialSearchBarTokens.ResultsMaxHeightScreenRatio
            : MaterialSearchBarTokens.ResultsMinHeight;
        float heightLimit = Math.Clamp(_height, 0, MathF.Min(constraints.MaxHeight, screenLimit));
        float minHeight = MathF.Min(MaterialSearchBarTokens.ResultsMinHeight, heightLimit);
        Size size = children[0].Measure(new Constraints(constraints.MinWidth, constraints.MaxWidth, minHeight, heightLimit));
        children[0].Place(0, 0);
        return constraints.Constrain(new Size(size.Width, size.Height));
    }
}
