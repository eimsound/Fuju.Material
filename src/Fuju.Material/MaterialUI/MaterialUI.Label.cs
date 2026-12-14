namespace Fuju.Material;

public static partial class MaterialUI
{
    /// <summary>
    /// Appends a label to a node: a popup above it that takes no room in the layout, no focus and no input. It shows
    /// while the node is pressed or hovered, or always when <paramref name="isPersistent"/> is set.
    /// </summary>
    /// <remarks>
    /// The reference also shows the label while its interaction source is dragged. A Fuju node's interaction state ends
    /// its press when the pointer leaves the node and does not say that the node is being dragged, so a node that is
    /// dragged gives its own condition to <see cref="Label{T}(T, Func{Node}, Func{bool})"/>.
    /// </remarks>
    /// <param name="content">The node the label is anchored to; it is returned.</param>
    /// <param name="label">Builds the label each time it shows, usually a plain tooltip's surface.</param>
    /// <param name="isPersistent">Whether the label always shows.</param>
    /// <param name="interactionSource">
    /// The node whose press, drag and hover show the label, where that is not <paramref name="content"/>: a row for
    /// a label on its icon.
    /// </param>
    public static T Label<T>(T content, Func<Node> label, bool isPersistent = false, Node? interactionSource = null)
        where T : Node => MaterialLabel.Create(content, label, isPersistent, interactionSource);

    /// <summary>Appends a label of one text on a plain tooltip's surface to a node; see <see cref="Label{T}(T, Func{Node}, bool, Node?)"/>.</summary>
    /// <param name="content">The node the label is anchored to; it is returned.</param>
    /// <param name="text">Reads the label's text. Tracked.</param>
    /// <param name="isPersistent">Whether the label always shows.</param>
    /// <param name="interactionSource">The node whose press, drag and hover show the label, where that is not <paramref name="content"/>.</param>
    public static T Label<T>(T content, Func<string> text, bool isPersistent = false, Node? interactionSource = null)
        where T : Node
    {
        ArgumentNullException.ThrowIfNull(text);
        return MaterialLabel.Create(content, () => MaterialLabel.Text(text), isPersistent, interactionSource);
    }

    /// <summary>
    /// Appends a label to a node and shows it while the caller's condition holds: for an anchor that is dragged, which
    /// keeps the label up from the drag's start to its end wherever the pointer is.
    /// </summary>
    /// <param name="content">The node the label is anchored to; it is returned.</param>
    /// <param name="label">Builds the label each time it shows.</param>
    /// <param name="isShown">Whether the label shows. Tracked.</param>
    public static T Label<T>(T content, Func<Node> label, Func<bool> isShown) where T : Node
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(isShown);
        MaterialLabel.Attach(content, content, isShown, label);
        return content;
    }

    /// <summary>The surface of a label of one text: a plain tooltip's, for a label built by hand.</summary>
    /// <param name="text">Reads the label's text. Tracked.</param>
    public static Node LabelSurface(Func<string> text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return MaterialLabel.Text(text);
    }
}
