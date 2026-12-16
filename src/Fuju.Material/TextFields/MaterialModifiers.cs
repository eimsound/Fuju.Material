using Fuju.Graphics;
using Fuju.Platform;

namespace Fuju.Material;

/// <summary>The label, supporting text, error, placeholder and icon slots of a <see cref="MaterialTextFieldNode"/>.</summary>
public static partial class MaterialModifiers
{
    /// <summary>
    /// Sets the label: shown in the input row while the field is empty and unfocused, and floated to the top when it is
    /// focused or holds text. It is also the field's accessible name.
    /// </summary>
    [Modifier]
    public static MaterialTextFieldNode Label(this MaterialTextFieldNode node, string text,
        MaterialTextFieldLabelPosition position = MaterialTextFieldLabelPosition.Inside)
    {
        ArgumentNullException.ThrowIfNull(node);
        node.LabelText = text;
        node.LabelPosition = position;
        return node;
    }

    /// <summary>
    /// Puts the label in its own row above the container, where it stays, minimized, while the field is focused or filled;
    /// the placeholder, prefix and suffix then show in an empty field.
    /// </summary>
    public static MaterialTextFieldNode LabelAbove(this MaterialTextFieldNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        node.LabelPosition = MaterialTextFieldLabelPosition.Above;
        return node;
    }

    /// <summary>
    /// Keeps an inside label minimized while the field is empty and unfocused, so the placeholder, prefix and suffix show
    /// beside it, as <c>isAlwaysMinimized</c> of Compose's <c>TextFieldLabelPosition.Inside</c> and <c>Cutout</c> does.
    /// </summary>
    [Modifier]
    public static MaterialTextFieldNode LabelAlwaysMinimized(this MaterialTextFieldNode node, bool minimized = true)
    {
        ArgumentNullException.ThrowIfNull(node);
        node.IsLabelAlwaysMinimized = minimized;
        return node;
    }

    /// <summary>
    /// Sets the help text below the field, in the same slot as the error and part of the field's accessible description.
    /// </summary>
    [Modifier]
    public static MaterialTextFieldNode Supporting(this MaterialTextFieldNode node, string text)
    {
        ArgumentNullException.ThrowIfNull(node);
        node.SupportingText = text;
        return node;
    }

    /// <summary>
    /// Sets the error below the field, which replaces the help text, marks the field invalid and announces the message.
    /// An empty string clears the error.
    /// </summary>
    [Modifier]
    public static MaterialTextFieldNode Error(this MaterialTextFieldNode node, string text)
    {
        ArgumentNullException.ThrowIfNull(node);
        node.ErrorText = text;
        return node;
    }

    /// <summary>
    /// Uses Material's tonal colours for the field: SurfaceContainer with a transparent indicator for the filled
    /// treatment, or OnPrimary with an OutlineVariant outline for the outlined one, as
    /// <c>TextFieldDefaults.tonalColors()</c> and <c>OutlinedTextFieldDefaults.tonalColors()</c> define. Off by default.
    /// </summary>
    [Modifier]
    public static MaterialTextFieldNode Tonal(this MaterialTextFieldNode node, bool tonal = true)
    {
        ArgumentNullException.ThrowIfNull(node);
        node.IsTonal = tonal;
        return node;
    }

    /// <summary>
    /// Uses Compose's Expressive rounded shape: 12 px on every corner, as <c>TextFieldDefaults.roundedShape</c> and
    /// <c>OutlinedTextFieldDefaults.roundedShape</c> define. Off by default; the standard filled field rounds its top
    /// corners by 4 px and the outlined field all four by 4 px.
    /// </summary>
    [Modifier]
    public static MaterialTextFieldNode Rounded(this MaterialTextFieldNode node, bool rounded = true)
    {
        ArgumentNullException.ThrowIfNull(node);
        node.IsRounded = rounded;
        return node;
    }

    /// <summary>
    /// Sets the auxiliary text before the input, shown once the label floats, as Compose's <c>prefix</c>. It is body-large
    /// text in the field's prefix role and part of the accessible value.
    /// </summary>
    [Modifier]
    public static MaterialTextFieldNode Prefix(this MaterialTextFieldNode node, string text)
    {
        ArgumentNullException.ThrowIfNull(node);
        node.PrefixText = text;
        return node;
    }

    /// <summary>
    /// Sets the auxiliary text after the input, shown once the label floats, as Compose's <c>suffix</c>. It is body-large
    /// text in the field's suffix role and part of the accessible value.
    /// </summary>
    [Modifier]
    public static MaterialTextFieldNode Suffix(this MaterialTextFieldNode node, string text)
    {
        ArgumentNullException.ThrowIfNull(node);
        node.SuffixText = text;
        return node;
    }

    /// <summary>Sets the hint shown while the field is empty and its label is minimized.</summary>
    [Modifier]
    public static MaterialTextFieldNode Placeholder(this MaterialTextFieldNode node, string text)
    {
        ArgumentNullException.ThrowIfNull(node);
        node.PlaceholderText = text;
        return node;
    }

    /// <summary>Makes the field read-only: its text can be selected and copied but not changed.</summary>
    [Modifier]
    public static MaterialTextFieldNode ReadOnly(this MaterialTextFieldNode node, bool readOnly)
    {
        ArgumentNullException.ThrowIfNull(node);
        node.Editor.IsReadOnly = readOnly;
        return node;
    }

    /// <summary>Hints which keyboard to show for a single-line field. This does not restrict what may be typed.</summary>
    /// <example><c>MaterialUI.OutlinedTextField("").InputPurpose(TextInputPurpose.Email)</c></example>
    /// <exception cref="ArgumentOutOfRangeException">The purpose does not match the kind of field.</exception>
    [Modifier]
    public static MaterialTextFieldNode InputPurpose(this MaterialTextFieldNode node, TextInputPurpose purpose)
    {
        ArgumentNullException.ThrowIfNull(node);
        // Ours: expose the same hint as Fuju's TextField so callers can keep chaining field modifiers.
        node.Editor.InputPurpose = purpose;
        return node;
    }

    /// <summary>Limits the field's text to this many UTF-16 code units, as <c>TextEditorNode.LengthLimit</c> does.</summary>
    [Modifier]
    public static MaterialTextFieldNode MaxLength(this MaterialTextFieldNode node, int length)
    {
        ArgumentNullException.ThrowIfNull(node);
        node.Editor.LengthLimit = length;
        return node;
    }

    /// <summary>
    /// Puts an icon in the field's leading slot, on a 48 by 48 target around a 24 px glyph. With
    /// <paramref name="onClick"/> it is a keyboard-operable button named by <paramref name="accessibleName"/>; without one
    /// it is decorative and hidden from assistive technologies. <see langword="null"/> removes the icon.
    /// </summary>
    /// <param name="node">The field.</param>
    /// <param name="glyph">The icon, such as a Fluent icon's 24 px path.</param>
    /// <param name="accessibleName">What assistive technologies read for an interactive icon.</param>
    /// <param name="onClick">What activating the icon does, or <see langword="null"/> for a decorative icon.</param>
    public static MaterialTextFieldNode LeadingIcon(
        this MaterialTextFieldNode node,
        VectorPath? glyph,
        string? accessibleName = null,
        Action? onClick = null)
    {
        ArgumentNullException.ThrowIfNull(node);
        node.SetIcon(leading: true, glyph, accessibleName, onClick);
        return node;
    }

    /// <summary>
    /// Puts an icon in the field's trailing slot, on a 48 by 48 target around a 24 px glyph. With
    /// <paramref name="onClick"/> it is a keyboard-operable button named by <paramref name="accessibleName"/>; without one
    /// it is decorative and hidden from assistive technologies. <see langword="null"/> removes the icon.
    /// </summary>
    /// <param name="node">The field.</param>
    /// <param name="glyph">The icon, such as a Fluent icon's 24 px path.</param>
    /// <param name="accessibleName">What assistive technologies read for an interactive icon.</param>
    /// <param name="onClick">What activating the icon does, or <see langword="null"/> for a decorative icon.</param>
    public static MaterialTextFieldNode TrailingIcon(
        this MaterialTextFieldNode node,
        VectorPath? glyph,
        string? accessibleName = null,
        Action? onClick = null)
    {
        ArgumentNullException.ThrowIfNull(node);
        node.SetIcon(leading: false, glyph, accessibleName, onClick);
        return node;
    }
}
