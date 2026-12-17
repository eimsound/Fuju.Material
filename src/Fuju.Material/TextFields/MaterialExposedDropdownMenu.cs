using System.Numerics;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// The read-only Material 3 exposed dropdown shows the selected option in its field. For a field
/// that filters its options as the user types, see <see cref="MaterialEditableDropdownMenuNode"/>.
/// </summary>
/// <remarks>
/// The core flyout handles focus, arrow keys, type-ahead, Escape and outside dismissal. The menu matches the
/// field's width and uses <c>ExposedDropdownMenuDefaults.ItemContentPadding</c>. The classic menu shows the choice
/// in the field alone. With a <see cref="MaterialMenus.Variant"/>, the menu also marks the selected row, as in
/// Compose's <c>ExposedDropdownMenuSample</c>. Both forms expose radio items to assistive technology.
/// The chevron turns over on a spring. Compose's <c>TrailingIcon</c> rotates by 180 degrees at once.
/// </remarks>
/// <example>
/// <code>
/// MaterialUI.OutlinedExposedDropdownMenu(() =&gt; Index, i =&gt; Index = i, ["Daily", "Weekly", "Monthly"], "Repeat");
/// </code>
/// </example>
public static class MaterialExposedDropdownMenu
{
    /// <summary>Creates a filled exposed dropdown.</summary>
    /// <param name="selectedIndex">Reads the selected option's index; tracked.</param>
    /// <param name="onSelected">Called with the chosen index when an option is activated.</param>
    /// <param name="options">The option labels, in display order.</param>
    /// <param name="label">The field's label, shown in the floating position like any text field's.</param>
    /// <param name="name">The accessible name; the label when omitted.</param>
    /// <param name="testId">A test identifier for the field; the chevron takes it with a <c>-chevron</c> suffix.</param>
    internal static Node Filled(Func<int> selectedIndex, Action<int> onSelected, IReadOnlyList<string> options,
        string? label = null, string? name = null, string? testId = null) =>
        Create(MaterialTextFieldVariant.Filled, selectedIndex, onSelected, options, label, name, testId);

    /// <summary>Creates an outlined exposed dropdown, the default treatment.</summary>
    /// <param name="selectedIndex">Reads the selected option's index; tracked.</param>
    /// <param name="onSelected">Called with the chosen index when an option is activated.</param>
    /// <param name="options">The option labels, in display order.</param>
    /// <param name="label">The field's label, shown in the floating position like any text field's.</param>
    /// <param name="name">The accessible name; the label when omitted.</param>
    /// <param name="testId">A test identifier for the field; the chevron takes it with a <c>-chevron</c> suffix.</param>
    internal static Node Outlined(Func<int> selectedIndex, Action<int> onSelected, IReadOnlyList<string> options,
        string? label = null, string? name = null, string? testId = null) =>
        Create(MaterialTextFieldVariant.Outlined, selectedIndex, onSelected, options, label, name, testId);

    /// <summary>Creates an exposed dropdown in the treatment named.</summary>
    /// <param name="variant">The text-field treatment.</param>
    /// <param name="selectedIndex">Reads the selected option's index; tracked.</param>
    /// <param name="onSelected">Called with the chosen index when an option is activated.</param>
    /// <param name="options">The option labels, in display order.</param>
    /// <param name="label">The field's label, shown in the floating position like any text field's.</param>
    /// <param name="name">The accessible name; the label when omitted.</param>
    /// <param name="testId">A test identifier for the field; the chevron takes it with a <c>-chevron</c> suffix.</param>
    /// <param name="kind">The treatment of the menu items.</param>
    internal static Node Create(MaterialTextFieldVariant variant, Func<int> selectedIndex, Action<int> onSelected,
        IReadOnlyList<string> options, string? label = null, string? name = null, string? testId = null,
        MaterialMenuKind kind = MaterialMenuKind.Classic)
    {
        ArgumentNullException.ThrowIfNull(selectedIndex);
        ArgumentNullException.ThrowIfNull(onSelected);
        ArgumentNullException.ThrowIfNull(options);
        if (options.Count == 0)
            throw new ArgumentException("An exposed dropdown needs at least one option.", nameof(options));
        if ((uint)variant > (uint)MaterialTextFieldVariant.Outlined)
            throw new ArgumentOutOfRangeException(nameof(variant));

        var field = new MaterialTextFieldNode(variant,
            TextField(() => Label(selectedIndex, options), static _ => { }), readOnlyDropdown: true);
        if (!string.IsNullOrWhiteSpace(label))
            field.Label(label);

        var chevron = new MaterialChevron();
        if (!string.IsNullOrEmpty(testId))
        {
            field.TestId(testId);
            chevron.TestId(testId + "-chevron");
        }

        field.SetSlot(leading: false, chevron, accessibleName: null, onClick: null);

        field.MenuFlyout(() => MaterialMenuItemText.Tag(
            Entries(selectedIndex, onSelected, options, field), kind, exposedDropdown: true));
        // One control to assistive technology: the field is the combo box, and its value is the selected option. A
        // describe action is not tracked, so the value comes from a behaviour, whose Describe is read again when the
        // state it read changes — which is what keeps the value fresh after a selection.
        field.Role(SemanticRole.ComboBox)
            .DefaultName(() => name ?? label ?? MaterialText.Option)
            .Semantics(new SelectedOptionSemantics(() => Label(selectedIndex, options)));
        chevron.Bind(() => MenuBehaviour.Of(field)?.IsOpen == true);
        return field;
    }

    /// <summary>
    /// The option shown in the field. An index outside the list — a caller's state before it loads, or after the list
    /// shrinks — shows nothing rather than throwing inside a tracked read.
    /// </summary>
    private static string Label(Func<int> selectedIndex, IReadOnlyList<string> options)
    {
        int index = selectedIndex();
        return index >= 0 && index < options.Count ? options[index] : string.Empty;
    }

    private static MenuEntry[] Entries(Func<int> selectedIndex, Action<int> onSelected, IReadOnlyList<string> options,
        Node anchor)
    {
        var entries = new MenuEntry[options.Count];
        for (int i = 0; i < options.Count; i++)
        {
            int index = i;
            entries[i] = MaterialMenus.Radio(options[index], () => selectedIndex() == index, () =>
            {
                onSelected(index);
                // A pointer selection would otherwise leave focus nowhere; the reference keeps the field focused.
                anchor.Focus();
            });
        }

        return entries;
    }
}

