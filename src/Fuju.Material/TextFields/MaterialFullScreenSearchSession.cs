using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Controls a search shown over the window on its own, without a bar in the page.</summary>
/// <remarks>
/// Ours: the reference has no search without a collapsed bar; every expanded surface there grows from one. This one is
/// laid out, coloured and animated as SearchBar.kt's <c>ExpandedFullScreenSearchBar</c> or
/// <c>ExpandedFullScreenContainedSearchBar</c> is, growing from where a bar across the top of the window would stand, and
/// closing gives the focus back to whatever had it.
/// </remarks>
public sealed class MaterialFullScreenSearchSession : IDisposable
{
    // Ours: the session owns the field's bindings. In particular they must not follow a
    // long-lived query after the user has dismissed this search.
    private readonly Scope _lifetime = new();
    private readonly MaterialSearchExpansion _search;
    private bool _closed;

    internal MaterialFullScreenSearchSession(WindowHost host, MaterialSearchInput input, Func<Node> results,
        MaterialSearchForm form)
    {
        _search = _lifetime.Run(() => new MaterialSearchExpansion(form, input, results, state: null, hasBar: false,
            "material-full-screen-search-results") { Hidden = OnHidden });
        _search.Overlay.TestId(form == MaterialSearchForm.Contained
            ? "material-contained-search"
            : "material-full-screen-search");
        _search.Attach(host);
        _search.Expand();
    }

    /// <summary>The search editor.</summary>
    public TextEditorNode Field => _search.Field;

    /// <summary>The scrolling results viewport.</summary>
    public ScrollViewNode Results => _search.Results;

    /// <summary>Whether the search is up and not on its way out.</summary>
    public bool IsOpen => !_closed && _search.IsExpanded;

    /// <summary>Collapses the search, which removes it once it has gone, and restores focus to what had it before.</summary>
    public void Close()
    {
        if (!_closed)
            _search.Collapse();
    }

    /// <summary>Turns a search that is on its way out back, keeping the same editor.</summary>
    public void Reopen()
    {
        if (_closed)
        {
            throw new InvalidOperationException(
                "A completed search session cannot be reopened; open a new session from its trigger.");
        }

        if (!_search.IsExpanded)
            _search.Expand();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_closed)
            return;
        _search.Collapse();
        // Collapsing may already have taken it down, where motion is reduced.
        if (!_closed)
        {
            _closed = true;
            _search.Hidden = null;
            _search.Detach(restoreFocus: true);
            _lifetime.Dispose();
        }
    }

    private void OnHidden()
    {
        _closed = true;
        _search.Hidden = null;
        _search.Detach(restoreFocus: false);
        _lifetime.Dispose();
    }
}
