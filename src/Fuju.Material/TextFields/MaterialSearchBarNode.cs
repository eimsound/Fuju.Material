using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;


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
    private MaterialSearchResultsViewport? _resultsViewport;
    private Node? _activeResult;
    private bool _pushing;

    internal MaterialSearchBarNode(Func<string> query, Action<string> onQueryChanged, string name, Action<string> onSubmit,
        Func<Node> results, MaterialSearchBarState? state = null)
    {
        _state = state;
        _onQueryChanged = onQueryChanged;
        _onSubmit = onSubmit;
        _results = results;
        // SearchBarDefaults.InputField leads with the search glyph inside its own surface: the bar draws the pill and the
        // field lies flat in it, so the glyph and the text share one surface rather than the glyph floating beside a pill.
        Field = MaterialSearchField.CreateFlat(query, OnFieldChanged, name);
        Field.OnFocusChanged(OnFocusChanged);
        Field.OnControlKeyDown(OnKeyDown, first: true);
        Positional = new MaterialSearchPill(MaterialSearchPill.CreateLead(), Field).TestId("material-search-field");
        AddChild(Positional);
        _boundQuery = new Signal<string>(query() ?? string.Empty);
        Binding<string>.Start(this, query, static (node, value) => ((MaterialSearchBarNode)node).SetBoundQuery(value));

        Popup = ShowPopup(() => _expanded.Value, () =>
        {
            _resultsViewport = new MaterialSearchResultsViewport(this,
                ScrollView(Column(_results())
                    .Padding(MaterialSearchBarDefaults.ResultsInset)
                    .AlignItems(Align.Stretch))
                .ScrollBars(true)
                .Focusable(false)
                .Background(MaterialColors.SurfaceContainerHigh)
                .Foreground(MaterialColors.OnSurface)
                .CornerRadius(MaterialSearchBarDefaults.DropdownCorner)
                .Elevation(MaterialSearchBarDefaults.ContainerElevation));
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
            Gap = MaterialSearchBarDefaults.DropdownGap,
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
