using Fuju.Accessibility;
using Fuju.Input;
using Fuju.Platform;
using static Fuju.UI;

namespace Fuju.Material;


/// <summary>Controls a shown full-screen search overlay.</summary>
public sealed class MaterialFullScreenSearchSession : IDisposable
{
    private readonly WindowHost _host;
    private readonly MaterialSearchPresentation _presentation;
    private readonly Node _overlay;
    private readonly Node? _returnFocus;
    private bool _closed;
    private bool _closing;
    private int _generation;
    private Node? _activeResult;

    internal MaterialFullScreenSearchSession(WindowHost host, Func<string> query, Action<string> onQueryChanged,
        Func<Node> results, MaterialFullScreenSearch.Expansion expansion = MaterialFullScreenSearch.Expansion.FullScreen)
    {
        _host = host;
        _returnFocus = host.FocusedNode ?? host.LastFocused;
        // The search view is one surface, so its field is the flat form — no pill of its own and no outline — which is the
        // same field a bar in the page draws inside its pill.
        Field = MaterialSearchField.CreateFlat(query, onQueryChanged, "Search");
        Field.OnControlKeyDown(e =>
        {
            if (e.Kind != KeyEventKind.Down || e.Handled)
            {
                return;
            }
            if (e.Key.Named == NamedKey.ArrowDown && FocusResult(1))
            {
                e.Handled = true;
            }
            else if (e.Key.Named == NamedKey.ArrowUp && FocusResult(-1)) e.Handled = true;
        }, first: true);
        var resultContent = new MaterialSearchResults(query, results);
        Results = ScrollView(Column(resultContent).Padding(8).AlignItems(Align.Stretch))
            .Focusable(false).Background(MaterialSearchBarDefaults.ContainerColor).Foreground(MaterialSearchBarDefaults.InputTextColor)
            .TestId("material-full-screen-search-results");
        // The same header the docked bar draws, always open here: Back leading, the field growing beside it.
        Node header = MaterialSearchHeader.Create(Field, static () => true, Close).Height(MaterialFullScreenSearch.HeaderHeight);
        Node content = Column(header, Results.Grow())
            .Background(MaterialSearchBarDefaults.ContainerColor).Foreground(MaterialSearchBarDefaults.InputTextColor)
            .Elevation(MaterialSearchBarDefaults.ContainerElevation)
            .Role(SemanticRole.Dialog).Semantics(s => s.Name("Search").Modal(true));
        // A contained search keeps the window's margins and grows into a rounded container over the dimmed page, where the
        // full-screen one reaches every edge and stands on its own surface.
        if (expansion == MaterialFullScreenSearch.Expansion.Contained)
        {
            // Containment: SearchViewTokens puts CornerExtraLarge on a contained search and CornerNone on a full-screen one.
            Node card = Stack(content.CornerRadius(new RelativeCornerRadii(MaterialFullScreenSearch.ContainedCorner)))
                .AlignItems(Align.Stretch).TestId("material-contained-search");
            content = Stack(card)
                .Padding(new Insets(MaterialFullScreenSearch.ContainedMargin))
                .AlignItems(Align.Stretch);
        }
        _presentation = new MaterialSearchPresentation(content, host.Clock);
        Node blocker = Stack().Cell(0, 0).AlignSelf(Align.Stretch).Focusable(false).TabStop(false).AccessibilityHidden();
        _overlay = Grid([Star], [Star], blocker, _presentation.Cell(0, 0).AlignSelf(Align.Stretch))
            .FocusScope(contain: true).TestId("material-full-screen-search");
        _overlay.OnControlKeyDown(e =>
        {
            if (e.Kind != KeyEventKind.Down || e.Handled)
            {
                return;
            }
            if (e.Key.Named == NamedKey.Escape) { Close(); e.Handled = true; return; }
            if (e.Key.Named is NamedKey.ArrowDown or NamedKey.ArrowUp && IsFocusedResult(_host.FocusedNode) && FocusResult(e.Key.Named == NamedKey.ArrowDown ? 1 : -1))
                e.Handled = true;
        }, first: true);
        host.ShowOverlay(_overlay, modal: true);
        Field.Focus();
        _ = _presentation.Progress.AnimateTo(1, MaterialMotion.SpatialDefault);
    }

    /// <summary>The search editor.</summary>
    public TextEditorNode Field { get; }
    /// <summary>The bounded scrolling results viewport.</summary>
    public ScrollViewNode Results { get; }
    /// <summary>Whether the overlay remains open.</summary>
    public bool IsOpen => !_closed && !_closing;
    /// <summary>Moves the arrow keys through the results, stopping at either end rather than wrapping.</summary>
    private bool FocusResult(int step)
    {
        Node? focused = _host.FocusedNode;
        if (focused is not null && !ReferenceEquals(focused, Field) && !MaterialSearchField.IsDescendantOf(focused, Results))
            return false;

        List<Node> candidates = [];
        MaterialSearchField.Collect(Results, candidates);
        if (candidates.Count == 0)
            return false;

        int index = focused is null || ReferenceEquals(focused, Field) ? -1 : candidates.IndexOf(focused);
        int next = index < 0
            ? (step > 0 ? 0 : candidates.Count - 1)
            : Math.Clamp(index + step, 0, candidates.Count - 1);
        _activeResult = candidates[next];
        _activeResult.Focus();
        Scroller.BringIntoView(_activeResult);
        return true;
    }

    private bool IsFocusedResult(Node? node) => node is not null && MaterialSearchField.IsDescendantOf(node, Results);
    /// <summary>Closes the overlay and restores focus to the node focused before opening.</summary>
    public void Close()
    {
        if (_closed || _closing)
        {
            return;
        }
        _closing = true;
        int generation = ++_generation;
        _ = FinishClose(generation);
    }
    /// <summary>Reverses a closing transition while retaining the same mounted editor and overlay.</summary>
    public void Reopen()
    {
        if (_closed)
        {
            throw new InvalidOperationException(
                "A completed search session cannot be reopened; open a new session from its trigger.");
        }
        if (!_closing)
        {
            return;
        }
        _closing = false;
        _generation++;
        _ = _presentation.Progress.AnimateTo(1, MaterialMotion.SpatialDefault);
        Field.Focus();
    }
    private async Task FinishClose(int generation)
    {
        bool finished = _host.Clock.ReducesMotion || await _presentation.Progress.AnimateTo(0, MaterialMotion.SpatialDefault);
        if (!finished || generation != _generation || !_closing)
        {
            return;
        }
        _closed = true;
        _closing = false;
        _host.RemoveOverlay(_overlay);
        if (_returnFocus is { IsMounted: true, IsFocusable: true })
        {
            _returnFocus.Focus();
        }
    }
    /// <inheritdoc/>
    public void Dispose()
    {
        if (_closed)
        {
            return;
        }
        _closed = true;
        _closing = false;
        _generation++;
        _presentation.Stop();
        _host.RemoveOverlay(_overlay);
        if (_returnFocus is { IsMounted: true, IsFocusable: true })
        {
            _returnFocus.Focus();
        }
    }
}
