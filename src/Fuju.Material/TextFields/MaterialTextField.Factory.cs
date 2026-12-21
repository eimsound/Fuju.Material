namespace Fuju.Material;

/// <summary>
/// Creates Material 3 filled and outlined text fields. The editor inside is Fuju's own
/// <see cref="TextEditorNode"/>, so typing, selection, the clipboard, the input method and the platform's editing keys
/// behave as they do for <c>UI.TextField</c>.
/// </summary>
/// <example>
/// <code>
/// MaterialTextField.Outlined(() =&gt; Name, v =&gt; Name = v)
///     .Label("Name")
///     .Supporting("As it appears on your passport");
/// </code>
/// </example>
public static class MaterialTextField
{
    /// <summary>A filled field holding its own text, starting with <paramref name="text"/>.</summary>
    /// <param name="text">The initial text.</param>
    /// <param name="multiline">Whether the field takes several lines; a multi-line field wraps and grows with its text.</param>
    internal static MaterialTextFieldNode Filled(string text = "", bool multiline = false) =>
        Create(MaterialTextFieldVariant.Filled, multiline, text, null, null);

    /// <summary>A filled field bound two ways to a value, as <c>UI.TextField(Func&lt;string&gt;, Action&lt;string&gt;)</c> is.</summary>
    /// <param name="text">The tracked value shown.</param>
    /// <param name="onChanged">Called with the new text after each change the user makes.</param>
    /// <param name="multiline">Whether the field takes several lines; a multi-line field wraps and grows with its text.</param>
    internal static MaterialTextFieldNode Filled(Func<string> text, Action<string> onChanged, bool multiline = false) =>
        Create(MaterialTextFieldVariant.Filled, multiline, null, text, onChanged);

    /// <summary>A filled field that edits text with tokens.</summary>
    /// <param name="document">The document edited, which decides whether the field takes one line or several.</param>
    /// <param name="render">Creates a fresh node for each occurrence of a token in this field.</param>
    internal static MaterialTextFieldNode Filled(InlineDocument document, Func<InlineTokenContext, Node> render) =>
        Create(MaterialTextFieldVariant.Filled, document, render);

    /// <summary>An outlined field holding its own text, starting with <paramref name="text"/>.</summary>
    /// <param name="text">The initial text.</param>
    /// <param name="multiline">Whether the field takes several lines; a multi-line field wraps and grows with its text.</param>
    internal static MaterialTextFieldNode Outlined(string text = "", bool multiline = false) =>
        Create(MaterialTextFieldVariant.Outlined, multiline, text, null, null);

    /// <summary>An outlined field bound two ways to a value, as <c>UI.TextField(Func&lt;string&gt;, Action&lt;string&gt;)</c> is.</summary>
    /// <param name="text">The tracked value shown.</param>
    /// <param name="onChanged">Called with the new text after each change the user makes.</param>
    /// <param name="multiline">Whether the field takes several lines; a multi-line field wraps and grows with its text.</param>
    internal static MaterialTextFieldNode Outlined(Func<string> text, Action<string> onChanged, bool multiline = false) =>
        Create(MaterialTextFieldVariant.Outlined, multiline, null, text, onChanged);

    /// <summary>An outlined field that edits text with tokens.</summary>
    /// <param name="document">The document edited, which decides whether the field takes one line or several.</param>
    /// <param name="render">Creates a fresh node for each occurrence of a token in this field.</param>
    internal static MaterialTextFieldNode Outlined(InlineDocument document, Func<InlineTokenContext, Node> render) =>
        Create(MaterialTextFieldVariant.Outlined, document, render);

    /// <summary>A filled secure field: its text is drawn as bullets and copied nowhere.</summary>
    /// <param name="password">The tracked password.</param>
    /// <param name="onChanged">Called with the new password after each change the user makes.</param>
    internal static MaterialTextFieldNode FilledPassword(Func<string> password, Action<string> onChanged) =>
        Create(MaterialTextFieldVariant.Filled, multiline: false, text: null, boundText: password, onChanged, password: true);

    /// <summary>An outlined secure field: its text is drawn as bullets and copied nowhere.</summary>
    /// <param name="password">The tracked password.</param>
    /// <param name="onChanged">Called with the new password after each change the user makes.</param>
    internal static MaterialTextFieldNode OutlinedPassword(Func<string> password, Action<string> onChanged) =>
        Create(MaterialTextFieldVariant.Outlined, multiline: false, text: null, boundText: password, onChanged, password: true);

    private static MaterialTextFieldNode Create(
        MaterialTextFieldVariant variant, InlineDocument document, Func<InlineTokenContext, Node> render)
    {
        ArgumentNullException.ThrowIfNull(document);
        TextEditorNode editor = document.IsSingleLine ? UI.TextField(document, render) : UI.TextArea(document, render);
        return new MaterialTextFieldNode(variant, editor);
    }

    private static MaterialTextFieldNode Create(
        MaterialTextFieldVariant variant,
        bool multiline,
        string? text,
        Func<string>? boundText,
        Action<string>? onChanged,
        bool password = false)
    {
        TextEditorNode editor;
        if (boundText is null)
        {
            editor = password ? UI.PasswordBox(text ?? "") : multiline ? UI.TextArea(text ?? "") : UI.TextField(text ?? "");
        }
        else
        {
            ArgumentNullException.ThrowIfNull(onChanged);
            editor = password ? UI.PasswordBox(boundText, onChanged) : multiline ? UI.TextArea(boundText, onChanged) : UI.TextField(boundText, onChanged);
        }

        return new MaterialTextFieldNode(variant, editor);
    }
}
