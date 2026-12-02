using Fuju.Accessibility;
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
    /// <param name="results">Builds the expanded results content. Result controls keep their own keyboard activation.</param>
    public static MaterialSearchBarNode Create(
        Func<string> query,
        Action<string> onQueryChanged,
        string accessibleName,
        Action<string> onSubmit,
        Func<Node> results)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(onQueryChanged);
        ArgumentException.ThrowIfNullOrWhiteSpace(accessibleName);
        ArgumentNullException.ThrowIfNull(onSubmit);
        ArgumentNullException.ThrowIfNull(results);
        return new MaterialSearchBarNode(query, onQueryChanged, accessibleName, onSubmit, results);
    }
}

/// <summary>A docked Material search field with a bounded, light-dismiss results popup.</summary>
/// <remarks>
/// The results popup leaves keyboard events with the owning window so the field keeps receiving text. While expanded,
/// Enter therefore submits the query; result controls can be activated by pointer or assistive technology, but Fuju's
/// public popup API does not transfer keyboard input from the field to controls in the popup's separate focus scope.
/// A press on the owner outside the popup light-dismisses it and is consumed; for example, the clear button can be
/// pressed after the popup has collapsed.
/// </remarks>
public sealed class MaterialSearchBarNode : Layout
{
    private readonly Action<string> _onQueryChanged;
    private readonly Action<string> _onSubmit;
    private readonly Func<Node> _results;
    private readonly Signal<bool> _expanded = new(false);
    private readonly Signal<string> _boundQuery;
    private bool _pushing;

    internal MaterialSearchBarNode(Func<string> query, Action<string> onQueryChanged, string name, Action<string> onSubmit, Func<Node> results)
    {
        _onQueryChanged = onQueryChanged;
        _onSubmit = onSubmit;
        _results = results;
        Field = TextField(query, OnFieldChanged)
            .Role(SemanticRole.SearchInput)
            .AccessibleName(name)
            .ClearButton(true)
            .TextStyle(MaterialTypography.BodyLarge)
            .Foreground(MaterialColors.OnSurface)
            .Background(MaterialColors.SurfaceContainerHigh)
            .CornerRadius(MaterialShapes.Full)
            .Padding(16)
            .MinHeight(MaterialSearchBarTokens.FieldHeight);
        Field.PlaceholderText = "Search";
        Field.OnFocusChanged(OnFocusChanged);
        Field.OnControlKeyDown(OnKeyDown, first: true);
        AddChild(Field);
        _boundQuery = new Signal<string>(query() ?? string.Empty);
        Binding<string>.Start(this, query, static (node, value) => ((MaterialSearchBarNode)node).SetBoundQuery(value));

        Popup = ShowPopup(() => _expanded.Value, () => Column(_results())
            .Background(MaterialColors.SurfaceContainerHigh)
            .Foreground(MaterialColors.OnSurface)
            .CornerRadius(MaterialSearchBarTokens.ResultsRadius)
            .Elevation(MaterialSearchBarTokens.ResultsElevation)
            .Padding(MaterialSearchBarTokens.ResultsPadding), new PopupOptions
        {
            Anchor = Field,
            Direction = PopupDirection.Below,
            Align = PopupAlign.Start,
            Gap = MaterialSearchBarTokens.ResultsGap,
            MatchesAnchorWidth = true,
            MaxSize = new Size(float.PositiveInfinity, MaterialSearchBarTokens.ResultsMaxHeight),
            Adjustments = PopupAdjustments.All,
            LightDismiss = true,
            TakesKeyboard = false,
            Dismissed = () => _expanded.Value = false,
        });
        AttachFragment(Popup);
    }

    /// <summary>The Fuju single-line text editor used for query input.</summary>
    public TextEditorNode Field { get; }

    /// <summary>The anchored expanded results popup.</summary>
    public PopupNode Popup { get; }

    /// <summary>Whether the results popup is expanded.</summary>
    public bool IsExpanded => _expanded.Value;

    /// <summary>Expands the results surface when the field is focused.</summary>
    public void Expand()
    {
        if (IsEffectivelyEnabled && IsMounted)
            _expanded.Value = true;
    }

    /// <summary>Collapses the results surface without changing the query.</summary>
    public void Collapse() => _expanded.Value = false;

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
        Collapse();
    }

    private void OnFieldChanged(string value)
    {
        if (_pushing)
            return;
        _boundQuery.Value = value;
        _onQueryChanged(value);
        _expanded.Value = IsEffectivelyEnabled && IsFieldFocused;
    }

    private bool IsFieldFocused => Field.IsFocused;

    private void OnFocusChanged(bool focused)
    {
        if (focused)
            Expand();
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
            Collapse();
            e.Handled = true;
        }
        else if (e.Key.Named == NamedKey.Enter)
        {
            _onSubmit(Field.Text);
            Collapse();
            e.Handled = true;
        }
    }
}

internal static class MaterialSearchBarTokens
{
    // Source: androidx.compose.material3 1.5.0 SearchBarTokens.ContainerHeight and ContainerShape.
    internal const float FieldHeight = 56;
    // Source: androidx.compose.material3 1.5.0 SearchBarDefaults.dockedDropdownGapSize.
    internal const float ResultsGap = 2;
    // Package choice: bound the dropdown on desktop; PopupOptions applies further shrinking for short windows.
    internal const float ResultsMaxHeight = 360;
    // Source: androidx.compose.material3 1.5.0 SearchBarDefaults.dockedDropdownShape is RoundedCornerShape(12.dp).
    internal const float ResultsRadius = 12;
    // Package choice: keep results content inset from the desktop dropdown edge.
    internal const float ResultsPadding = 8;
    // Source: androidx.compose.material3 1.5.0 SearchViewTokens.ContainerElevation is Level3 (6 dp).
    // Fuju uses its shadow recipe at that depth; it does not model Material tonal elevation overlays.
    internal static readonly ElevationToken ResultsElevation = ElevationToken.Define(
        Elevation.ForDepth(6, dark: false), Elevation.ForDepth(6, dark: true), default);
}
