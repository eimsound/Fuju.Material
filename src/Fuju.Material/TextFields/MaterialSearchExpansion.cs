using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Input;
using Fuju.Platform;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// What every search in this package is built from: the one field, the collapsed bar it sits in, the window-wide layer
/// its expanded surface is shown in, and the input and motion that take it from one to the other.
/// </summary>
/// <remarks>
/// <para>
/// Source: SearchBar.kt's state-driven API: <c>SearchBar</c> for the collapsed bar, <c>SearchBarDefaults.InputField</c>
/// for what expands and collapses it, and <c>ExpandedFullScreenSearchBar</c>,
/// <c>ExpandedFullScreenContainedSearchBar</c>, <c>ExpandedDockedSearchBar</c> and
/// <c>ExpandedDockedSearchBarWithGap</c> for the expanded surface, which is in its own window-wide layer (a dialog or a
/// popup there, a modal overlay here) while <see cref="MaterialSearchBarState.CurrentValue"/> is expanded.
/// </para>
/// <para>
/// Ours: one field node moves between the bar and the expanded surface, where the reference composes two input fields on
/// one text state.
/// </para>
/// </remarks>
internal sealed class MaterialSearchExpansion : IAnimator
{
    // Source: SearchBar.kt, AnimationForContentFadeInSpec: tween(DurationShort2, delay DurationShort1,
    // EasingStandardAccelerate); AnimationForContentFadeOutSpec: tween(DurationShort2, EasingStandardDecelerate).
    private static readonly TimeSpan ContentFadeInTotal = MaterialMotion.Short1 + MaterialMotion.Short2;
    private static readonly Motion ContentFadeOut = new(MaterialMotion.Short2, MaterialMotion.StandardDecelerate);

    private readonly MaterialSearchForm _form;
    private readonly MaterialSearchField _input;
    private readonly MaterialSearchInput _options;
    private readonly Signal<string> _boundQuery;
    private readonly Signal<bool> _open;
    private readonly MaterialSearchHeader _header;
    private readonly MaterialSearchOverlay _overlay;
    private WindowHost? _host;
    private Animated<float>? _progress;
    private Animated<float>? _content;
    private Animated<float>? _slide;
    private Effect? _effect;
    private Node? _returnFocus;
    private bool _shown;
    private bool _slidIn;
    private bool _pressed;
    private bool _focusing;
    private bool _focusPending;
    private bool _showPending;
    private bool _typedPending;
    private bool _releasePending;
    private int _lengthAtPress;
    private bool _anchorPending;

    /// <summary>Creates a search.</summary>
    /// <param name="form">Which expanded surface it has.</param>
    /// <param name="input">The query, actions and slots of the field.</param>
    /// <param name="results">What the expanded surface shows.</param>
    /// <param name="state">The expansion, if the caller drives it.</param>
    /// <param name="hasBar">Whether there is a collapsed bar in the page for it to grow from.</param>
    /// <param name="resultsTestId">The results viewport's test identifier.</param>
    internal MaterialSearchExpansion(MaterialSearchForm form, MaterialSearchInput input, Func<Node> results,
        MaterialSearchBarState? state, bool hasBar, string resultsTestId)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(results);
        _form = form;
        _options = input;
        State = state ?? new MaterialSearchBarState();
        _open = new Signal<bool>(State.TargetsExpanded);
        _boundQuery = new Signal<string>(input.Query() ?? string.Empty);
        _input = new MaterialSearchField(input, OnFieldChanged);
        Field = _input.Editor;
        Field.OnControlKeyDown(OnFieldKey, first: true);
        Field.OnFocusChanged(OnFieldFocusChanged);
        // Source: SearchBar.kt, SearchBarDefaults.InputField, semantics: stateDescription is
        // Strings.SuggestionsAvailable while the search bar is expanded; its English text is m3c_suggestions_available in
        // material3's res/values/strings.xml.
        Field.Semantics(semantics =>
        {
            if (State.CurrentValue == MaterialSearchBarValue.Expanded)
                semantics.StateDescription(MaterialText.SuggestionsAvailable);
        });

        Results = ScrollView(Column(new Suggestions(_boundQuery, results))
                .Padding(MaterialSearchBarDefaults.ResultsInset)
                .AlignItems(Align.Stretch))
            .ScrollBars(true)
            .Focusable(false)
            .TestId(resultsTestId);
        // On the viewport itself and ahead of its own handling, which would scroll with the arrows instead.
        Results.OnControlKeyDown(OnResultsKey, first: true);

        // Source: SearchBar.kt: ExpandedFullScreenSearchBar and ExpandedDockedSearchBar put a HorizontalDivider in
        // colors.dividerColor above the content; the contained and the dropdown forms have none.
        Divider = form is MaterialSearchForm.FullScreen or MaterialSearchForm.Docked
            ? Stack().Background(MaterialSearchBarDefaults.DividerColor).AccessibilityHidden().TestId("material-search-divider")
            : null;

        if (hasBar)
        {
            Pill = new MaterialSearchPill(input.LeadingIcon, _input) { Arranged = OnBarArranged };
            if (form is MaterialSearchForm.FullScreen or MaterialSearchForm.Contained)
            {
                // Source: SearchBar.kt, AppBarWithSearchImpl. Hide the collapsed copy on
                // the way back. Ours: a page bar also leaves a glyph behind when the editor moves.
                Pill.Opacity(() => State.CurrentValue == MaterialSearchBarValue.Expanded &&
                    State.TargetValue == MaterialSearchBarValue.Collapsed ? 0f : 1f);
            }
            // Source: SearchBar.kt, DetectClickFromInteractionSource: the bar expands on PressInteraction.Release, the
            // text field's own press; a trailing icon's click is not one. Ours: Fuju does not say whether a press landed
            // on the field's built-in clear button, so the release is acted on a tick later, once a click has done what
            // it does, and one that emptied the query is taken to be that button's and expands nothing.
            Pill.OnPointerPressed(e =>
            {
                // A caller's icon button has its own action, independent of the editor.
                _pressed = e.Target is not { } target || ReferenceEquals(target, Pill)
                    || MaterialSearchField.IsDescendantOf(target, Field)
                    || (input.LeadingIcon is null && MaterialSearchField.IsDescendantOf(target, Pill.Lead));
                _lengthAtPress = _boundQuery.Peek().Length;
            });
            Pill.OnPointerCanceled(_ => _pressed = false);
            Pill.OnPointerReleased(_ =>
            {
                if (!_pressed || _host is not { } host)
                    return;
                _pressed = false;
                _releasePending = true;
                Wake(host);
            });
        }

        _header = new MaterialSearchHeader(input.ExpandedLeadingIcon, () => _open.Value, Collapse,
            paintsContainer: form is MaterialSearchForm.Contained or MaterialSearchForm.DockedWithGap);
        if (!hasBar)
            _header.Take(_input);
        _overlay = new MaterialSearchOverlay(form, () => Pill is { IsMounted: true } bar ? bar.BoundsInWindow : null,
            _header, new MaterialSearchContent(Divider, Results), Collapse);
        _overlay.FocusScope(contain: true).OnControlKeyDown(OnOverlayKey, first: true);
        if (form is MaterialSearchForm.FullScreen or MaterialSearchForm.Contained)
        {
            // The reference shows these two in a dialog (BasicEdgeToEdgeDialog), the docked two in a popup.
            _overlay.Role(SemanticRole.Dialog).Semantics(static s => s.Name(MaterialText.SearchBarSearch).Modal(true));
        }

        // Ours: the Fuju editor already follows the external binding and protects composition.
        // Mirror only the accepted query for the suggestions, never write a draft back into it.
        Binding<string>.Start(_boundQuery, input.Query, static (signal, value) =>
            ((Signal<string>)signal).Value = value ?? string.Empty);
    }

    // Source: SearchBar.kt, ExpandedFullScreenSearchBarImpl and ExpandedDockedSearchBarImpl
    // compose the content only while expanded. The component scope drops all subscriptions
    // on unmount, and Dynamic releases a replaced result's bindings on the next query.
    private sealed class Suggestions(Signal<string> query, Func<Node> results) : Component
    {
        protected override Node Build() => Dynamic(() =>
        {
            _ = query.Value; // Follow edits even if results reads the query from a plain variable.
            return results();
        });
    }

    /// <summary>The search editor, the same node whether the search is collapsed or expanded.</summary>
    internal TextEditorNode Field { get; }

    /// <summary>The collapsed bar, or <see langword="null"/> for a search shown on its own.</summary>
    internal MaterialSearchPill? Pill { get; }

    /// <summary>The scrolling viewport the results are in.</summary>
    internal ScrollViewNode Results { get; }

    /// <summary>The line between the field and the results, in the forms that have one.</summary>
    internal Node? Divider { get; }

    /// <summary>The window-wide layer the expanded surface is shown in.</summary>
    internal Node Overlay => _overlay;

    /// <summary>The expansion.</summary>
    internal MaterialSearchBarState State { get; }

    /// <summary>Whether the search is expanded or heading there.</summary>
    internal bool IsExpanded => State.TargetsExpanded;

    /// <summary>Whether the expanded surface is on screen.</summary>
    internal bool IsShown => _shown;

    /// <summary>Runs when the expanded surface has gone.</summary>
    internal Action? Hidden { get; set; }

    // Source: SearchBar.kt, rememberSearchBarState (SlowSpatial, DefaultSpatial), rememberSearchBarWithGapState
    // (DefaultSpatial, FastSpatial) and rememberContainedSearchBarState (FastSpatial both ways).
    private Spring ExpandSpring => (_form switch
    {
        MaterialSearchForm.Contained => MaterialMotionTokens.SpatialFast,
        MaterialSearchForm.DockedWithGap => MaterialMotionTokens.SpatialDefault,
        _ => MaterialMotionTokens.SpatialSlow,
    }).At(_overlay);

    private Spring CollapseSpring => (_form switch
    {
        MaterialSearchForm.Contained or MaterialSearchForm.DockedWithGap => MaterialMotionTokens.SpatialFast,
        _ => MaterialMotionTokens.SpatialDefault,
    }).At(_overlay);

    // The two states with content fade specs; rememberSearchBarState's content snaps.
    private bool FadesContent => _form is MaterialSearchForm.Contained or MaterialSearchForm.DockedWithGap;

    /// <summary>Starts following the state in a window.</summary>
    internal void Attach(WindowHost host)
    {
        if (_host is not null)
            return;
        _host = host;
        State.Animate = OnAnimate;
        State.Snap = OnSnap;
        float start = State.RawProgress;
        float rest = Math.Clamp(start, 0, 1) > MaterialSearchBarState.ExpandedThreshold ? 1 : 0;
        _open.Value = State.TargetsExpanded;
        _progress = Animated.Create(start, host.Clock);
        _content = Animated.Create(rest, host.Clock);
        _slide = Animated.Create(rest, host.Clock);
        _slidIn = rest > 0;
        _effect = Effect.Start(() =>
        {
            _ = _progress.Value;
            _ = _content.Value;
            _ = _slide.Value;
            Sync();
        });
        if (rest > 0)
        {
            // A bar that starts expanded has no place in the window before its first layout; the surface is shown after it.
            _showPending = true;
            Wake(host);
        }
    }

    /// <summary>Takes the expanded surface down at once and stops following the state.</summary>
    /// <param name="restoreFocus">Whether the focus goes back to where it was before the surface took it.</param>
    internal void Detach(bool restoreFocus = false)
    {
        if (_host is null)
            return;
        Hide(restoreFocus);
        _effect?.Dispose();
        _effect = null;
        _progress?.Stop();
        _content?.Stop();
        _slide?.Stop();
        _progress = _content = _slide = null;
        _host.Clock.Remove(this);
        State.Detach();
        _host = null;
        _showPending = _focusPending = _anchorPending = _typedPending = _releasePending = _pressed = false;
    }

    /// <summary>Expands the search, if it is enabled and in a window.</summary>
    internal void Expand()
    {
        // Ours: another composition can begin after a commit but before its scheduled
        // expansion. Reparenting a focused editor would end that new draft.
        if (_host is null || !Field.IsEffectivelyEnabled || Field.IsComposing || Pill is { IsMounted: false })
            return;
        State.Expand();
    }

    /// <summary>Collapses the search.</summary>
    internal void Collapse() => State.Collapse();

    /// <summary>Empties the query, telling the caller.</summary>
    internal void ClearQuery()
    {
        _options.OnQueryChanged(string.Empty);
        Field.Text = _boundQuery.Value = Reactive.Untracked(_options.Query) ?? string.Empty;
    }

    private void OnAnimate(bool expanded)
    {
        _open.Value = expanded;
        if (_host is not { } host || _progress is null || _content is null || _slide is null)
            return;
        if (expanded)
            Show();

        float target = expanded ? 1 : 0;
        if (host.Clock.ReducesMotion)
        {
            _progress.SnapTo(target);
            _content.SnapTo(target);
            _slide.SnapTo(target);
            _slidIn = expanded;
        }
        else
        {
            _ = _progress.AnimateTo(target, expanded ? ExpandSpring : CollapseSpring);
            if (!FadesContent)
            {
                _content.SnapTo(target);
            }
            else if (expanded)
            {
                // The tween's delay holds the value it starts from, then the fade runs.
                float from = _content.Value;
                var frames = new Keyframes<float>(ContentFadeInTotal);
                frames.At(0, from, Easing.Linear);
                frames.At((float)(MaterialMotion.Short1 / ContentFadeInTotal), from, Easing.Linear);
                frames.At(1, 1, MaterialMotion.StandardAccelerate);
                _ = _content.Play(frames);
            }
            else
            {
                _ = _content.AnimateTo(0, ContentFadeOut);
            }

            if (!expanded && _slidIn)
            {
                // Source: SearchBar.kt, DockedSearchBarLayout: slideOut on the state's collapse spec as soon as the
                // target is collapsed.
                _slidIn = false;
                _ = _slide.AnimateTo(0, CollapseSpring);
            }
        }

        Sync();
    }

    private void OnSnap(float fraction)
    {
        _open.Value = State.TargetsExpanded;
        if (_progress is null || _content is null || _slide is null)
            return;
        bool shown = fraction > MaterialSearchBarState.ExpandedThreshold;
        _progress.SnapTo(fraction);
        _content.SnapTo(shown ? 1 : 0);
        _slide.SnapTo(shown ? 1 : 0);
        _slidIn = shown;
        if (shown)
            Show();
        Sync();
    }

    /// <summary>Hands the springs' values to the state and the layer, and takes the layer down once it has collapsed.</summary>
    private void Sync()
    {
        if (_progress is null || _content is null || _slide is null)
            return;
        float raw = _progress.Value;
        float progress = Math.Clamp(raw, 0, 1);
        State.Advance(raw);

        bool expanding = State.TargetsExpanded;
        // Source: SearchBar.kt, DockedSearchBarLayout: the dropdown is visible while progress > 0.1 and the target is
        // expanded, sliding in on the state's expand spec.
        if (_form == MaterialSearchForm.DockedWithGap && expanding && !_slidIn && progress > 0.1f)
        {
            _slidIn = true;
            if (_host is { Clock.ReducesMotion: false })
                _ = _slide.AnimateTo(1, ExpandSpring);
            else
                _slide.SnapTo(1);
        }

        float slide = _form == MaterialSearchForm.DockedWithGap ? _slide.Value : 1;
        _overlay.Update(raw, _content.Value, slide,
            contentShown: _form != MaterialSearchForm.DockedWithGap || _slidIn || slide > 0.001f);

        // Source: SearchBar.kt, ExpandedFullScreenSearchBarImpl and ExpandedDockedSearchBarImpl: nothing is composed
        // unless state.isExpanded. Ours: the layer is put up as soon as the expansion starts rather than once it passes
        // the tolerance, since the one field has to be in it to be typed in.
        if (_shown && !expanding && progress <= MaterialSearchBarState.ExpandedThreshold)
            Hide(restoreFocus: true);
    }

    /// <summary>Puts the layer up and moves the field into it.</summary>
    private void Show()
    {
        if (_shown || _host is not { } host)
            return;
        _shown = true;
        if (Pill is { } bar)
        {
            bar.Release();
            _header.Take(_input);
        }
        else
        {
            _returnFocus = host.FocusedNode ?? host.LastFocused;
        }

        // Source: SearchBar.kt, ExpandedFullScreenSearchBarImpl, LaunchedEffect(Unit) { focusRequester.requestFocus() }:
        // the field is focused when the expanded surface first appears. Here that is the first layout after it moved.
        _overlay.FirstLayout = FocusField;
        MaterialOverlay.Show(host, _overlay, Pill);
    }

    /// <summary>Takes the layer down and gives the field back to the bar.</summary>
    private void Hide(bool restoreFocus)
    {
        if (!_shown || _host is not { } host)
            return;
        _shown = false;
        bool held = host.FocusedNode is { } focused && MaterialSearchField.IsDescendantOf(focused, _overlay);
        _overlay.FirstLayout = null;
        if (Pill is { } bar)
        {
            _header.Release();
            MaterialOverlay.Remove(host, _overlay);
            bar.Take(_input);
            // Ours: the reference clears the focus after a collapse in touch mode and leaves it on the collapsed field
            // otherwise; Fuju has no public way to clear focus, so the field keeps it whenever the search held it.
            if (restoreFocus && held && bar.IsMounted)
                FocusField();
        }
        else
        {
            MaterialOverlay.Remove(host, _overlay);
            if (restoreFocus && _returnFocus is { IsMounted: true, IsFocusable: true } back)
                back.Focus();
            _returnFocus = null;
        }

        Hidden?.Invoke();
    }

    /// <summary>
    /// Asks for one tick on the next frame. Added to the clock rather than woken at a time, so a frame is asked for even
    /// when nothing else on screen is changing.
    /// </summary>
    private void Wake(WindowHost host) => host.Clock.Add(this);

    private void FocusField()
    {
        // The selection is put back: focus that the code moves selects the whole text, which would have the next key
        // replace what was typed before the field moved.
        var selection = Field.Selection;
        _focusing = true;
        try
        {
            Field.Focus(FocusOrigin.Program, preventScroll: true);
            Field.Select(selection.Anchor, selection.Caret);
        }
        finally
        {
            _focusing = false;
        }
    }

    private void OnBarArranged()
    {
        // The bar's place in the window is known once its ancestors have placed it, which is after this; the layer checks
        // it on the next tick and lays out again if the bar has moved, as onGloballyPositioned keeps collapsedBounds.
        if (!_shown || _anchorPending || _host is not { } host)
            return;
        _anchorPending = true;
        Wake(host);
    }

    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        if (_anchorPending)
        {
            _anchorPending = false;
            if (_shown && Pill is { IsMounted: true } bar && bar.BoundsInWindow != _overlay.LastAnchor)
                _overlay.Relayout();
        }

        if (_showPending)
        {
            _showPending = false;
            if (State.CurrentValue == MaterialSearchBarValue.Expanded || State.TargetsExpanded)
            {
                Show();
                Sync();
            }
        }
        if (_releasePending)
        {
            _releasePending = false;
            if (!_shown && _boundQuery.Peek().Length >= _lengthAtPress)
                Expand();
        }

        if (_typedPending)
        {
            _typedPending = false;
            if (!_shown && Field.IsFocused)
                Expand();
        }

        if (_focusPending)
        {
            _focusPending = false;
            // Source: SearchBar.kt, SearchBarDefaults.InputField, onFocusChanged: focus expands the bar in touch mode
            // only. Fuju's counterpart of "not touch mode" is focus that arrived by keyboard. A press that is still down
            // expands on its release instead.
            if (!_shown && !_pressed && Field.IsFocused && !Field.IsFocusVisible)
                Expand();
        }

        return false;
    }

    private void OnFieldFocusChanged(bool focused)
    {
        if (!focused || _focusing || _shown || Pill is null || _host is not { } host)
            return;
        _focusPending = true;
        Wake(host);
    }

    private void OnFieldChanged(string value)
    {
        // Ours: only a new query is an edit. Synchronising the editor with the owner's query must
        // neither submit another change nor expand a collapsed search.
        if (value == Reactive.Untracked(_options.Query))
            return;
        int previous = _boundQuery.Peek().Length;
        _options.OnQueryChanged(value);
        // Ours: the application may reject or transform the edit, as with Fuju's TextField.
        string accepted = Reactive.Untracked(_options.Query) ?? string.Empty;
        _boundQuery.Value = accepted;
        // Source: SearchBar.kt, SearchBarDefaults.InputField, "Expand search bar if the user starts typing": the text
        // grew while the field was focused and the bar was not expanded. Ours: not in the middle of an input-method
        // composition, which moving the field to the expanded surface would interrupt; the commit expands it.
        if (accepted.Length > previous && !_shown && Field.IsFocused && !Field.IsComposing && _host is { } host)
        {
            // On the next tick: the editor is in the middle of this very edit, and is not moved until it has finished it.
            _typedPending = true;
            Wake(host);
        }
    }

    // Source: SearchBar.kt, SearchBarDefaults.InputField, onPreviewKeyEvent and onKeyboardAction.
    private void OnFieldKey(KeyEventArgs e)
    {
        if (e.Kind != KeyEventKind.Down || e.Handled || Field.IsComposing)
            return;
        if (e.Key.Named == NamedKey.ArrowDown)
        {
            // Down expands a collapsed bar, and moves into the suggestions of an expanded one.
            if (!_shown)
                Expand();
            else
                MoveFocus(1);
            e.Handled = true;
        }
        else if (e.Key.Named == NamedKey.Enter && _options.OnSubmit is { } submit)
        {
            // onSearch only: the reference leaves collapsing to the caller.
            submit(Field.Text);
            e.Handled = true;
        }
    }

    private void OnOverlayKey(KeyEventArgs e)
    {
        if (e.Kind != KeyEventKind.Down || e.Handled || Field.IsComposing)
            return;
        if (e.Key.Named == NamedKey.Escape)
        {
            // Source: SearchBar.kt, onDismissRequest of the dialog and the popup: animateToCollapsed.
            Collapse();
            e.Handled = true;
        }
    }

    private void OnResultsKey(KeyEventArgs e)
    {
        if (e.Kind != KeyEventKind.Down || e.Handled || e.Key.Named is not (NamedKey.ArrowDown or NamedKey.ArrowUp))
            return;
        if (_host?.FocusedNode is { } focused && MaterialSearchField.IsDescendantOf(focused, Results) &&
            MoveFocus(e.Key.Named == NamedKey.ArrowDown ? 1 : -1))
        {
            e.Handled = true;
        }
    }

    /// <summary>
    /// Moves keyboard focus from the field into the results, along them, and from the first of them back to the field:
    /// what the reference's <c>focusManager.moveFocus(FocusDirection.Down)</c> and directional focus do in a column.
    /// </summary>
    private bool MoveFocus(int step)
    {
        List<Node> candidates = [];
        MaterialSearchField.Collect(Results, candidates);
        Node? focused = _host?.FocusedNode;
        int index = focused is null ? -1 : candidates.IndexOf(focused);
        int next = index + step;
        if (index < 0)
            next = step > 0 ? 0 : -1;
        if (next < 0)
        {
            if (index < 0)
                return false;
            FocusField();
            return true;
        }

        if (next >= candidates.Count)
            return false;
        candidates[next].Focus();
        Scroller.BringIntoView(candidates[next]);
        return true;
    }
}
