namespace Fuju.Material;

/// <summary>A carousel's items: nodes made up front, or a count and a builder the carousel calls for the items it
/// shows.</summary>
internal sealed class MaterialCarouselItems
{
    private MaterialCarouselItems(Node[]? nodes, Func<int>? count, Func<int, Node>? content)
    {
        Nodes = nodes;
        Count = count;
        Content = content;
    }

    /// <summary>The items made up front, every one of which is in the carousel; or <see langword="null"/>.</summary>
    internal Node[]? Nodes { get; }

    /// <summary>The number of items to build, read as tracked state; or <see langword="null"/>.</summary>
    internal Func<int>? Count { get; }

    /// <summary>Builds the item at an index; or <see langword="null"/>.</summary>
    internal Func<int, Node>? Content { get; }

    /// <summary>Whether items are built as they come into view.</summary>
    internal bool IsLazy => Nodes is null;

    public static implicit operator MaterialCarouselItems(Node[] nodes) => new(nodes, null, null);

    internal static MaterialCarouselItems Built(Func<int> count, Func<int, Node> content)
    {
        ArgumentNullException.ThrowIfNull(count);
        ArgumentNullException.ThrowIfNull(content);
        return new MaterialCarouselItems(null, count, content);
    }
}
