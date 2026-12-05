using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// The reference's <c>TopSearchBar</c>: a search field in an app bar row, with the bar's navigation and actions beside it.
/// It is an app bar, not a dropdown — pressing the field opens the search view over the window and closing it returns the
/// page, which is what <c>TopSearchBar</c> does in SearchBar.kt.
/// </summary>
/// <remarks>
/// Ours: the pinned source's <c>TopSearchBar</c> is an app bar whose expanded state is the full-screen search view; this
/// class keeps the row and opens that same view, so the field never carries a table of its own inside the bar.
/// </remarks>
public sealed class MaterialTopSearchBarNode : Layout
{
    private readonly Func<string> _query;
    private readonly Action<string> _onQueryChanged;
    private readonly Func<Node> _results;
    private readonly Node _row;
    private MaterialFullScreenSearchSession? _session;

    internal MaterialTopSearchBarNode(Func<string> query, Action<string> onQueryChanged, string accessibleName,
        Func<Node> results, Node? navigation, Node? actions)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(onQueryChanged);
        ArgumentException.ThrowIfNullOrWhiteSpace(accessibleName);
        ArgumentNullException.ThrowIfNull(results);
        _query = query;
        _onQueryChanged = onQueryChanged;
        _results = results;
        Field = MaterialSearchField.CreateFlat(query, onQueryChanged, accessibleName);
        // Opening on the release, not the press: the press is what focuses the field, and taking the focus into the search
        // view while it is still being handed to the field would leave Escape reaching the page instead of the view.
        Field.OnPointerReleased(_ => Open());
        // The same pill a closed search bar draws, in the app bar's own search slot.
        _row = MaterialAppBar.Search(new MaterialSearchPill(MaterialSearchPill.CreateLead(), Field),
            navigation, actions, accessibleName + " app bar");
        AddChild(_row);
    }

    /// <summary>The search editor in the app bar's row.</summary>
    public TextEditorNode Field { get; }

    /// <summary>Whether the search view it opened is up.</summary>
    public bool IsExpanded => _session is { IsOpen: true };

    /// <summary>Opens the search view this bar shows its results in.</summary>
    public void Expand() => Open();

    /// <summary>Closes it, returning the page.</summary>
    public void Collapse() => _session?.Close();

    private void Open()
    {
        if (_session is { IsOpen: true } || WindowHost is not { } host)
            return;
        _session = MaterialFullScreenSearch.Show(host, _query, _onQueryChanged, _results);
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        _session?.Close();
        _session = null;
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = children[0].Measure(constraints);
        children[0].Place(0, 0);
        return constraints.Constrain(size);
    }
}
