using System.Globalization;
using Fuju;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

public static partial class MaterialUI
{
    /// <summary>A filled field holding its own text, starting with <paramref name="text"/>.</summary>
    /// <param name="text">The initial text.</param>
    /// <param name="multiline">Whether the field takes several lines; a multi-line field wraps and grows with its text.</param>
    public static MaterialTextFieldNode FilledTextField(string text = "", bool multiline = false) => MaterialTextField.Filled(text, multiline);

    /// <summary>A filled field bound two ways to a value, as <c>UI.TextField(Func&lt;string&gt;, Action&lt;string&gt;)</c> is.</summary>
    /// <param name="text">The tracked value shown.</param>
    /// <param name="onChanged">Called with the new text after each change the user makes.</param>
    /// <param name="multiline">Whether the field takes several lines; a multi-line field wraps and grows with its text.</param>
    public static MaterialTextFieldNode FilledTextField(
        Func<string> text,
        Action<string> onChanged,
        bool multiline = false) =>
        MaterialTextField.Filled(text, onChanged, multiline);

    /// <summary>A filled field that edits text with tokens, such as the recipients of a message, as <c>UI.TextField</c> and <c>UI.TextArea</c> do.</summary>
    /// <param name="document">The document edited. It decides whether the field takes one line or several, and several fields can share it.</param>
    /// <param name="render">Creates a fresh node for each occurrence of a token in this field.</param>
    public static MaterialTextFieldNode FilledTextField(InlineDocument document, Func<InlineTokenContext, Node> render) =>
        MaterialTextField.Filled(document, render);

    /// <summary>An outlined field holding its own text, starting with <paramref name="text"/>.</summary>
    /// <param name="text">The initial text.</param>
    /// <param name="multiline">Whether the field takes several lines; a multi-line field wraps and grows with its text.</param>
    public static MaterialTextFieldNode OutlinedTextField(string text = "", bool multiline = false) => MaterialTextField.Outlined(text, multiline);

    /// <summary>An outlined field bound two ways to a value, as <c>UI.TextField(Func&lt;string&gt;, Action&lt;string&gt;)</c> is.</summary>
    /// <param name="text">The tracked value shown.</param>
    /// <param name="onChanged">Called with the new text after each change the user makes.</param>
    /// <param name="multiline">Whether the field takes several lines; a multi-line field wraps and grows with its text.</param>
    public static MaterialTextFieldNode OutlinedTextField(
        Func<string> text,
        Action<string> onChanged,
        bool multiline = false) =>
        MaterialTextField.Outlined(text, onChanged, multiline);

    /// <summary>An outlined field that edits text with tokens, such as the recipients of a message, as <c>UI.TextField</c> and <c>UI.TextArea</c> do.</summary>
    /// <param name="document">The document edited. It decides whether the field takes one line or several, and several fields can share it.</param>
    /// <param name="render">Creates a fresh node for each occurrence of a token in this field.</param>
    public static MaterialTextFieldNode OutlinedTextField(InlineDocument document, Func<InlineTokenContext, Node> render) =>
        MaterialTextField.Outlined(document, render);

    /// <summary>A filled secure field: its text is drawn as bullets and copied nowhere.</summary>
    /// <param name="password">The tracked password.</param>
    /// <param name="onChanged">Called with the new password after each change the user makes.</param>
    public static MaterialTextFieldNode FilledPasswordTextField(Func<string> password, Action<string> onChanged) => MaterialTextField.FilledPassword(password, onChanged);

    /// <summary>An outlined secure field: its text is drawn as bullets and copied nowhere.</summary>
    /// <param name="password">The tracked password.</param>
    /// <param name="onChanged">Called with the new password after each change the user makes.</param>
    public static MaterialTextFieldNode OutlinedPasswordTextField(Func<string> password, Action<string> onChanged) => MaterialTextField.OutlinedPassword(password, onChanged);

    /// <summary>Creates a filled exposed dropdown.</summary>
    /// <param name="selectedIndex">Reads the selected option's index; tracked.</param>
    /// <param name="onSelected">Called with the chosen index when an option is activated.</param>
    /// <param name="options">The option labels, in display order.</param>
    /// <param name="label">The field's label, shown in the floating position like any text field's.</param>
    /// <param name="name">The accessible name; the label when omitted.</param>
    /// <param name="testId">A test identifier for the field; the chevron takes it with a <c>-chevron</c> suffix.</param>
    public static Node FilledExposedDropdownMenu(
        Func<int> selectedIndex,
        Action<int> onSelected,
        IReadOnlyList<string> options,
        string? label = null,
        string? name = null,
        string? testId = null) =>
        MaterialExposedDropdownMenu.Filled(selectedIndex, onSelected, options, label, name, testId);

    /// <summary>Creates a read-only dropdown with selectable Material 3 Expressive items.</summary>
    /// <param name="menuVariant">The colours of the menu and its selected option.</param>
    /// <param name="selectedIndex">Reads the selected option's index; tracked.</param>
    /// <param name="onSelected">Called with the chosen index when an option is activated.</param>
    /// <param name="options">The option labels, in display order.</param>
    /// <param name="label">The field's label, shown in the floating position like any text field's.</param>
    /// <param name="name">The accessible name; the label when omitted.</param>
    /// <param name="testId">A test identifier for the field; the chevron takes it with a <c>-chevron</c> suffix.</param>
    public static Node FilledExposedDropdownMenu(
        MaterialMenus.Variant menuVariant,
        Func<int> selectedIndex,
        Action<int> onSelected,
        IReadOnlyList<string> options,
        string? label = null,
        string? name = null,
        string? testId = null) =>
        ExposedDropdownMenu(MaterialTextFieldVariant.Filled, menuVariant, selectedIndex, onSelected, options, label, name, testId);

    /// <summary>Creates an outlined exposed dropdown, the default treatment.</summary>
    /// <param name="selectedIndex">Reads the selected option's index; tracked.</param>
    /// <param name="onSelected">Called with the chosen index when an option is activated.</param>
    /// <param name="options">The option labels, in display order.</param>
    /// <param name="label">The field's label, shown in the floating position like any text field's.</param>
    /// <param name="name">The accessible name; the label when omitted.</param>
    /// <param name="testId">A test identifier for the field; the chevron takes it with a <c>-chevron</c> suffix.</param>
    public static Node OutlinedExposedDropdownMenu(
        Func<int> selectedIndex,
        Action<int> onSelected,
        IReadOnlyList<string> options,
        string? label = null,
        string? name = null,
        string? testId = null) =>
        MaterialExposedDropdownMenu.Outlined(selectedIndex, onSelected, options, label, name, testId);

    /// <summary>Creates a read-only dropdown with selectable Material 3 Expressive items.</summary>
    /// <param name="menuVariant">The colours of the menu and its selected option.</param>
    /// <param name="selectedIndex">Reads the selected option's index; tracked.</param>
    /// <param name="onSelected">Called with the chosen index when an option is activated.</param>
    /// <param name="options">The option labels, in display order.</param>
    /// <param name="label">The field's label, shown in the floating position like any text field's.</param>
    /// <param name="name">The accessible name; the label when omitted.</param>
    /// <param name="testId">A test identifier for the field; the chevron takes it with a <c>-chevron</c> suffix.</param>
    public static Node OutlinedExposedDropdownMenu(
        MaterialMenus.Variant menuVariant,
        Func<int> selectedIndex,
        Action<int> onSelected,
        IReadOnlyList<string> options,
        string? label = null,
        string? name = null,
        string? testId = null) =>
        ExposedDropdownMenu(MaterialTextFieldVariant.Outlined, menuVariant, selectedIndex, onSelected, options, label, name, testId);

    /// <summary>Creates an exposed dropdown in the treatment named.</summary>
    /// <param name="variant">The text-field treatment.</param>
    /// <param name="selectedIndex">Reads the selected option's index; tracked.</param>
    /// <param name="onSelected">Called with the chosen index when an option is activated.</param>
    /// <param name="options">The option labels, in display order.</param>
    /// <param name="label">The field's label, shown in the floating position like any text field's.</param>
    /// <param name="name">The accessible name; the label when omitted.</param>
    /// <param name="testId">A test identifier for the field; the chevron takes it with a <c>-chevron</c> suffix.</param>
    public static Node ExposedDropdownMenu(
        MaterialTextFieldVariant variant,
        Func<int> selectedIndex,
        Action<int> onSelected,
        IReadOnlyList<string> options,
        string? label = null,
        string? name = null,
        string? testId = null) =>
        MaterialExposedDropdownMenu.Create(variant, selectedIndex, onSelected, options, label, name, testId);

    /// <summary>Creates a read-only dropdown with selectable Material 3 Expressive items.</summary>
    /// <param name="variant">The text-field treatment.</param>
    /// <param name="menuVariant">The colours of the menu and its selected option.</param>
    /// <param name="selectedIndex">Reads the selected option's index; tracked.</param>
    /// <param name="onSelected">Called with the chosen index when an option is activated.</param>
    /// <param name="options">The option labels, in display order.</param>
    /// <param name="label">The field's label, shown in the floating position like any text field's.</param>
    /// <param name="name">The accessible name; the label when omitted.</param>
    /// <param name="testId">A test identifier for the field; the chevron takes it with a <c>-chevron</c> suffix.</param>
    public static Node ExposedDropdownMenu(
        MaterialTextFieldVariant variant,
        MaterialMenus.Variant menuVariant,
        Func<int> selectedIndex,
        Action<int> onSelected,
        IReadOnlyList<string> options,
        string? label = null,
        string? name = null,
        string? testId = null) =>
        MaterialExposedDropdownMenu.Create(variant, selectedIndex, onSelected, options, label, name, testId,
            MaterialMenus.Kind(menuVariant));

    /// <summary>An editable filled exposed dropdown. The editor keeps focus while the user filters options.</summary>
    /// <param name="text">The tracked value shown by the field.</param>
    /// <param name="onChanged">Writes each edit and the text of a chosen option.</param>
    /// <param name="options">The labels, in display order. A tracked list can change while the menu is open.</param>
    /// <param name="label">The floating field label.</param>
    /// <param name="name">The accessible name. Defaults to the label.</param>
    /// <param name="testId">A test identifier. The trailing button adds a <c>-chevron</c> suffix.</param>
    /// <param name="onSelected">Receives the chosen index in the original list, after the text has been written.</param>
    /// <param name="matches">Optional predicate of (option, query). The default underlines a case-insensitive
    /// subsequence. A custom predicate supplies its own filtering and leaves the text unmarked.</param>
    public static MaterialEditableDropdownMenuNode FilledExposedDropdownMenu(
        Func<string> text,
        Action<string> onChanged,
        IReadOnlyList<string> options,
        string? label = null,
        string? name = null,
        string? testId = null,
        Action<int>? onSelected = null,
        Func<string, string, bool>? matches = null) =>
        ExposedDropdownMenu(MaterialTextFieldVariant.Filled, text, onChanged, options, label, name, testId, onSelected, matches);

    /// <summary>An editable outlined exposed dropdown. The editor keeps focus while the user filters options.</summary>
    /// <param name="text">The tracked value shown by the field.</param>
    /// <param name="onChanged">Writes each edit and the text of a chosen option.</param>
    /// <param name="options">The labels, in display order. A tracked list can change while the menu is open.</param>
    /// <param name="label">The floating field label.</param>
    /// <param name="name">The accessible name. Defaults to the label.</param>
    /// <param name="testId">A test identifier. The trailing button adds a <c>-chevron</c> suffix.</param>
    /// <param name="onSelected">Receives the chosen index in the original list, after the text has been written.</param>
    /// <param name="matches">Optional predicate of (option, query). The default underlines a case-insensitive
    /// subsequence. A custom predicate supplies its own filtering and leaves the text unmarked.</param>
    public static MaterialEditableDropdownMenuNode OutlinedExposedDropdownMenu(
        Func<string> text,
        Action<string> onChanged,
        IReadOnlyList<string> options,
        string? label = null,
        string? name = null,
        string? testId = null,
        Action<int>? onSelected = null,
        Func<string, string, bool>? matches = null) =>
        ExposedDropdownMenu(MaterialTextFieldVariant.Outlined, text, onChanged, options, label, name, testId, onSelected, matches);

    /// <summary>An editable exposed dropdown. The editor keeps focus while the user filters options.</summary>
    /// <param name="variant">The text-field treatment.</param>
    /// <param name="text">The tracked value shown by the field.</param>
    /// <param name="onChanged">Writes each edit and the text of a chosen option.</param>
    /// <param name="options">The labels, in display order. A tracked list can change while the menu is open.</param>
    /// <param name="label">The floating field label.</param>
    /// <param name="name">The accessible name. Defaults to the label.</param>
    /// <param name="testId">A test identifier. The trailing button adds a <c>-chevron</c> suffix.</param>
    /// <param name="onSelected">Receives the chosen index in the original list, after the text has been written.</param>
    /// <param name="matches">Optional predicate of (option, query). The default underlines a case-insensitive
    /// subsequence. A custom predicate supplies its own filtering and leaves the text unmarked.</param>
    public static MaterialEditableDropdownMenuNode ExposedDropdownMenu(
        MaterialTextFieldVariant variant,
        Func<string> text,
        Action<string> onChanged,
        IReadOnlyList<string> options,
        string? label = null,
        string? name = null,
        string? testId = null,
        Action<int>? onSelected = null,
        Func<string, string, bool>? matches = null) =>
        new(variant, text, onChanged, options, label, name, testId, onSelected, matches);

    /// <summary>
    /// Creates the reference's <c>SearchBar</c> with an <c>ExpandedFullScreenSearchBar</c>: a bar in the page whose
    /// surface grows until it covers the window, one field node throughout, and shrinks back when it collapses.
    /// </summary>
    /// <param name="query">The current query.</param>
    /// <param name="onQueryChanged">Receives each edited query.</param>
    /// <param name="accessibleName">The field's accessible name.</param>
    /// <param name="onSubmit">Receives the query when Enter is pressed in the field; collapsing is the caller's to do.</param>
    /// <param name="results">Builds the results the expanded search shows.</param>
    /// <param name="state">The search's expansion, if the caller drives it.</param>
    public static MaterialSearchBarMorphNode SearchBar(
        Func<string> query,
        Action<string> onQueryChanged,
        string accessibleName,
        Action<string> onSubmit,
        Func<Node> results,
        MaterialSearchBarState? state = null) =>
        SearchBar(MaterialSearchBar.Input(query, onQueryChanged, accessibleName, onSubmit), results, state);

    /// <summary>Expands the field over the window, optionally keeping it in a rounded container.</summary>
    /// <param name="input">The query, actions and slots of the field.</param>
    /// <param name="results">Builds the suggestions. Reads of state are tracked.</param>
    /// <param name="state">The expansion, if the caller drives it.</param>
    /// <param name="expansion">Whether the field keeps its own container when expanded.</param>
    public static MaterialSearchBarMorphNode SearchBar(
        MaterialSearchInput input,
        Func<Node> results,
        MaterialSearchBarState? state = null,
        MaterialFullScreenSearch.Expansion expansion = MaterialFullScreenSearch.Expansion.FullScreen) =>
        new(input, results, state, MaterialFullScreenSearch.Form(expansion));

    /// <summary>
    /// Creates the reference's <c>SearchBar</c> with an <c>ExpandedDockedSearchBar</c>: a bar that stays where it is and
    /// whose surface grows downward over the page, with a divider and the results under the field.
    /// </summary>
    /// <param name="query">The current query.</param>
    /// <param name="onQueryChanged">Receives each edited query.</param>
    /// <param name="accessibleName">The field's accessible name.</param>
    /// <param name="onSubmit">Receives the query when Enter is pressed in the field; collapsing is the caller's to do.</param>
    /// <param name="results">Builds the results; Down moves from the field through their tab stops.</param>
    /// <param name="state">The bar's expansion, if the caller drives it.</param>
    public static MaterialDockedSearchBarNode DockedSearchBar(
        Func<string> query,
        Action<string> onQueryChanged,
        string accessibleName,
        Action<string> onSubmit,
        Func<Node> results,
        MaterialSearchBarState? state = null) =>
        DockedSearchBar(MaterialSearchBar.Input(query, onQueryChanged, accessibleName, onSubmit), results, state);

    /// <summary>Expands the field and its results in one surface over the page.</summary>
    /// <param name="input">The query, actions and slots of the field.</param>
    /// <param name="results">Builds the suggestions. Reads of state are tracked.</param>
    /// <param name="state">The expansion, if the caller drives it.</param>
    public static MaterialDockedSearchBarNode DockedSearchBar(
        MaterialSearchInput input,
        Func<Node> results,
        MaterialSearchBarState? state = null) =>
        new(input, results, state);

    /// <summary>
    /// Creates the reference's <c>SearchBar</c> with an <c>ExpandedDockedSearchBarWithGap</c>: a bar that stays where it
    /// is, with a dropdown of results <see cref="MaterialSearchBarDefaults.DropdownGap"/> under it, over a scrim.
    /// </summary>
    /// <param name="query">The current query.</param>
    /// <param name="onQueryChanged">Receives each edited query.</param>
    /// <param name="accessibleName">The field's accessible name.</param>
    /// <param name="onSubmit">Receives the query when Enter is pressed in the field; collapsing is the caller's to do.</param>
    /// <param name="results">Builds the dropdown's results.</param>
    /// <param name="state">The bar's expansion, if the caller drives it.</param>
    public static MaterialSearchBarNode DockedSearchBarWithGap(
        Func<string> query,
        Action<string> onQueryChanged,
        string accessibleName,
        Action<string> onSubmit,
        Func<Node> results,
        MaterialSearchBarState? state = null) =>
        DockedSearchBarWithGap(MaterialSearchBar.Input(query, onQueryChanged, accessibleName, onSubmit), results, state);

    /// <summary>Opens a separate results dropdown under the field, over a scrim.</summary>
    /// <param name="input">The query, actions and slots of the field.</param>
    /// <param name="results">Builds the suggestions. Reads of state are tracked.</param>
    /// <param name="state">The expansion, if the caller drives it.</param>
    public static MaterialSearchBarNode DockedSearchBarWithGap(
        MaterialSearchInput input,
        Func<Node> results,
        MaterialSearchBarState? state = null) =>
        new(input, results, state);

    /// <summary>
    /// Creates the reference's <c>AppBarWithSearch</c> (<c>TopSearchBar</c> is its deprecated name) with an
    /// <c>ExpandedFullScreenSearchBar</c>: a search bar in an app bar row, with the bar's navigation and actions beside
    /// it, whose surface grows over the window when it expands.
    /// </summary>
    /// <param name="query">The current query.</param>
    /// <param name="onQueryChanged">Receives each edited query.</param>
    /// <param name="accessibleName">The field's accessible name.</param>
    /// <param name="results">Builds the results the expanded search shows.</param>
    /// <param name="navigation">The app bar's leading slot, or <see langword="null"/>.</param>
    /// <param name="actions">The app bar's trailing slot, or <see langword="null"/>.</param>
    public static MaterialTopSearchBarNode TopSearchBar(
        Func<string> query,
        Action<string> onQueryChanged,
        string accessibleName,
        Func<Node> results,
        Node? navigation = null,
        Node? actions = null) =>
        TopSearchBar(new MaterialSearchInput(query, onQueryChanged, accessibleName), results, navigation, actions);

    /// <summary>Places a full-screen or contained search between the app bar's navigation and actions.</summary>
    /// <param name="input">The query, actions and slots of the field.</param>
    /// <param name="results">Builds the suggestions. Reads of state are tracked.</param>
    /// <param name="navigation">The app bar's leading slot.</param>
    /// <param name="actions">The app bar's trailing slot.</param>
    /// <param name="state">The expansion, if the caller drives it.</param>
    /// <param name="scrollBehavior">The behaviour shared with the content's scroller.</param>
    /// <param name="expansion">Whether the field keeps its own container when expanded.</param>
    public static MaterialTopSearchBarNode TopSearchBar(
        MaterialSearchInput input,
        Func<Node> results,
        Node? navigation = null,
        Node? actions = null,
        MaterialSearchBarState? state = null,
        MaterialAppBarScrollBehavior? scrollBehavior = null,
        MaterialFullScreenSearch.Expansion expansion = MaterialFullScreenSearch.Expansion.FullScreen) =>
        new(input, results, navigation, actions, state, scrollBehavior, MaterialFullScreenSearch.Form(expansion));

    /// <summary>
    /// Shows a search over the window on its own, without a bar in the page, laid out as the reference's expanded
    /// full-screen search bars are. Escape and Back close it and restore the focus.
    /// </summary>
    /// <param name="host">The window to show it in.</param>
    /// <param name="query">The current query.</param>
    /// <param name="onQueryChanged">Receives each edited query.</param>
    /// <param name="results">Builds the results, in the search's own scrolling viewport.</param>
    /// <param name="expansion">Which of the reference's two full-screen surfaces it takes.</param>
    public static MaterialFullScreenSearchSession FullScreenSearch(
        WindowHost host,
        Func<string> query,
        Action<string> onQueryChanged,
        Func<Node> results,
        MaterialFullScreenSearch.Expansion expansion = MaterialFullScreenSearch.Expansion.FullScreen) =>
        FullScreenSearch(host, new MaterialSearchInput(query, onQueryChanged), results, expansion);

    /// <summary>Shows the field and a scrolling list of suggestions over a window, without a bar on the page.</summary>
    /// <param name="host">The window to show it in.</param>
    /// <param name="input">The query, actions and slots of the field.</param>
    /// <param name="results">Builds the suggestions. Reads of state are tracked.</param>
    /// <param name="expansion">Whether the field has its own rounded container.</param>
    public static MaterialFullScreenSearchSession FullScreenSearch(
        WindowHost host,
        MaterialSearchInput input,
        Func<Node> results,
        MaterialFullScreenSearch.Expansion expansion = MaterialFullScreenSearch.Expansion.FullScreen)
    {
        ArgumentNullException.ThrowIfNull(host);
        return new MaterialFullScreenSearchSession(host, input, results, MaterialFullScreenSearch.Form(expansion));
    }
}
