namespace Fuju.Material;

/// <summary>
/// The query, actions and slots of a search bar, shared by its collapsed field and expanded view.
/// Supply one input per bar when using nodes in the slots.
/// </summary>
/// <remarks>
/// Source: SearchBar.kt, SearchBarDefaults.InputField. Ours: the leading search glyph, Back and
/// the editor's clear button are provided by default. A supplied icon replaces its default.
/// </remarks>
public sealed class MaterialSearchInput
{
    /// <summary>Describes the single-line field of a search.</summary>
    /// <param name="query">The current query. Reads of a signal follow changes made outside the field.</param>
    /// <param name="onQueryChanged">Receives each edit, including clearing the field.</param>
    /// <param name="accessibleName">What the field searches. Defaults to the localised search label.</param>
    /// <param name="onSubmit">Receives the query on Enter. The caller decides whether to collapse.</param>
    public MaterialSearchInput(Func<string> query, Action<string> onQueryChanged, string? accessibleName = null,
        Action<string>? onSubmit = null)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(onQueryChanged);
        if (accessibleName is not null)
            ArgumentException.ThrowIfNullOrWhiteSpace(accessibleName);
        Query = query;
        OnQueryChanged = onQueryChanged;
        AccessibleName = accessibleName;
        OnSubmit = onSubmit;
    }

    internal Func<string> Query { get; }
    internal Action<string> OnQueryChanged { get; }
    internal string? AccessibleName { get; }
    internal Action<string>? OnSubmit { get; }

    /// <summary>The hint while the query is empty. Tracked. Defaults to the localised search label.</summary>
    public Func<string>? Placeholder { get; init; }

    /// <summary>The collapsed field's leading slot, in place of the search glyph.</summary>
    public Node? LeadingIcon { get; init; }

    /// <summary>The expanded field's leading slot, in place of Back.</summary>
    public Node? ExpandedLeadingIcon { get; init; }

    /// <summary>The slot at the end of both forms of the field, in place of the clear button.</summary>
    public Node? TrailingIcon { get; init; }

    /// <summary>Content before the editable text, outside the query.</summary>
    public Node? Prefix { get; init; }

    /// <summary>Content after the editable text, outside the query.</summary>
    public Node? Suffix { get; init; }

    /// <summary>Whether the user can select and copy the query but cannot edit it.</summary>
    public bool ReadOnly { get; init; }
}
