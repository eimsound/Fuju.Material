using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// The collapsed search bar: the container, a 48 dp leading slot with the search glyph, and the field beside it. A bar in
/// the page and an app bar's search slot draw the same one, so a collapsed search looks the same wherever it stands.
/// </summary>
/// <remarks>
/// Source: SearchBar.kt, SearchBar and SearchBarDefaults.InputField: a Surface in SearchBarTokens.ContainerShape and
/// ContainerColor around the input field, with no elevation. It stays where it is while the search is expanded, as the
/// reference's collapsed bar does. Ours: its one field goes up into the expanded surface meanwhile, where the reference
/// composes a second input field on the same text state, so text, caret and input-method state need no copying.
/// </remarks>
internal sealed class MaterialSearchPill : Layout
{
    internal static readonly ContextKey<MaterialAppBarScrollBehavior?> AppBarScroll = new(null);
    private Effect? _scroll;
    private bool _scrolled;

    internal MaterialSearchPill(Node lead, Node field)
    {
        this.Background(MaterialSearchBarDefaults.ContainerColor).CornerRadius(MaterialSearchBarDefaults.DockedCorner);
        Lead = lead;
        Field = field;
        AddChild(lead);
        AddChild(field);
    }

    /// <summary>The leading slot, which holds the search glyph.</summary>
    internal Node Lead { get; }

    /// <summary>The field in the pill.</summary>
    internal Node Field { get; }

    /// <summary>Runs after each layout of the pill, which is when its place in the window may have changed.</summary>
    internal Action? Arranged { get; set; }

    /// <summary>The search glyph in a 48 dp slot, which the pill places before its field.</summary>
    internal static Node CreateLead() => Stack(Icon(Glyphs.Search).Width(24).Height(24))
        .Width(MaterialSearchBarDefaults.IconSlot).AlignItems(Align.Center)
        // Source: SearchBar.kt, SearchBarDefaults.inputFieldColors: SearchBarTokens.LeadingIconColor, OnSurface.
        .Foreground(MaterialSearchBarDefaults.LeadingIconColor)
        .AccessibilityHidden().TestId("material-search-glyph");

    /// <summary>Takes the field out, leaving the slot behind so the pill keeps its shape.</summary>
    internal void ReleaseField()
    {
        if (Field.Parent == this)
            Detach(Field);
        ReplaceChildren([Lead]);
    }

    /// <summary>Puts the field back in the pill.</summary>
    internal void RestoreField()
    {
        if (Field.Parent == this)
            return;
        AddChild(Field);
        InvalidateLayout();
    }

    /// <inheritdoc/>
    protected override void OnMount()
    {
        if (AppBarScroll.Get(this) is { } behavior)
            _scroll = Effect.Start(() => SetScrolled(behavior.IsOverlapped));
        else
            SetScrolled(false);
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        _scroll?.Dispose();
        _scroll = null;
    }

    // Source: SearchBar.kt, AppBarWithSearchImpl. The pill changes tokens immediately. Only the
    // surrounding app bar animates its container with DefaultEffects.
    private void SetScrolled(bool scrolled)
    {
        if (_scrolled == scrolled)
            return;
        _scrolled = scrolled;
        this.Background(scrolled ? MaterialSearchBarDefaults.ScrolledContainerColor : MaterialSearchBarDefaults.ContainerColor);
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        // Source: SearchBar.kt, SearchBarDefaults.InputField, sizeIn(minWidth = SearchBarMinWidth, maxWidth =
        // SearchBarMaxWidth, minHeight = InputFieldHeight): a bar nobody sizes is 360 dp wide, and one given a width or
        // stretched takes that. Ours: it does not widen with a long query up to SearchBarMaxWidth, which would take
        // measuring the text before choosing the width.
        float width = constraints.HasBoundedWidth
            ? Math.Min(constraints.MaxWidth, MaterialSearchBarDefaults.MinWidth)
            : MaterialSearchBarDefaults.MinWidth;
        Size size = constraints.Constrain(new Size(width, MaterialSearchBarDefaults.InputFieldHeight));
        MaterialSearchLayout.Place(children, size, Lead);
        Arranged?.Invoke();
        return size;
    }
}
