// The values transcribed here are from androidx.compose.material3 1.5.0, Copyright (C) 2021 The Android Open
// Source Project, licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

namespace Fuju.Material;

/// <summary>
/// The row of a menu item: Menu.kt's <c>Row(Modifier.sizeIn(minWidth, maxWidth, minHeight).padding(contentPadding))</c>
/// with the leading box at its start, the trailing box at its end and the text between them.
/// </summary>
/// <remarks>
/// A menu is as wide as its widest item (<c>width(IntrinsicSize.Max)</c>), each item between its least and greatest
/// width. The core measures a menu without a width first and then lays it out at the width that gave, so this row takes
/// its content's width, with its text wrapped at the greatest width, when it is given no width, and fills the width it
/// is given otherwise. Each child is measured once.
/// </remarks>
internal sealed class MaterialMenuItemRow : Layout
{
    private readonly Node? _leading;
    private readonly Node _text;
    private readonly Node? _trailing;
    private readonly float _horizontalPadding;
    private readonly float _verticalPadding;
    private readonly float _leadingGap;
    private readonly float _trailingGap;
    private readonly float _minWidth;
    private readonly float _maxWidth;
    private readonly float _minHeight;

    /// <summary>Creates the row.</summary>
    /// <param name="leading">The leading box, or <see langword="null"/>.</param>
    /// <param name="text">The label, or the label over its supporting line.</param>
    /// <param name="trailing">The trailing box, or <see langword="null"/>.</param>
    /// <param name="horizontalPadding">The content padding at each side.</param>
    /// <param name="verticalPadding">The content padding above and below.</param>
    /// <param name="leadingGap">The space between the leading box and the text.</param>
    /// <param name="trailingGap">The space between the text and the trailing box.</param>
    /// <param name="minWidth">The least width, padding included.</param>
    /// <param name="maxWidth">The greatest width the row takes of its own accord, padding included.</param>
    /// <param name="minHeight">The least height, padding included.</param>
    internal MaterialMenuItemRow(Node? leading, Node text, Node? trailing, float horizontalPadding, float verticalPadding,
        float leadingGap, float trailingGap, float minWidth, float maxWidth, float minHeight)
    {
        _leading = leading;
        _text = text;
        _trailing = trailing;
        _horizontalPadding = horizontalPadding;
        _verticalPadding = verticalPadding;
        _leadingGap = leadingGap;
        _trailingGap = trailingGap;
        _minWidth = minWidth;
        _maxWidth = maxWidth;
        _minHeight = minHeight;
        if (leading is not null)
            AddChild(leading);
        AddChild(text);
        if (trailing is not null)
            AddChild(trailing);
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        // sizeIn's bounds give way to the incoming ones: a row told to be wider than its greatest width is that wide.
        float minWidth = Math.Min(Math.Max(constraints.MinWidth, _minWidth), constraints.MaxWidth);
        float maxWidth = Math.Max(Math.Min(constraints.MaxWidth, _maxWidth), minWidth);
        float maxHeight = Math.Max(0, constraints.MaxHeight - (2 * _verticalPadding));
        float inner = Math.Max(0, maxWidth - (2 * _horizontalPadding));

        // A hidden child is not passed, so the children are found by node; each is measured once, here.
        Size leading = default, text = default, trailing = default;
        int leadingAt = -1, textAt = -1, trailingAt = -1;
        for (int i = 0; i < children.Count; i++)
        {
            Node node = children[i].Node;
            if (ReferenceEquals(node, _leading))
                leadingAt = i;
            else if (ReferenceEquals(node, _text))
                textAt = i;
            else if (ReferenceEquals(node, _trailing))
                trailingAt = i;
        }

        float used = 0;
        if (leadingAt >= 0)
        {
            leading = children[leadingAt].Measure(new Constraints(0, inner, 0, maxHeight));
            used += leading.Width + _leadingGap;
        }

        if (trailingAt >= 0)
        {
            trailing = children[trailingAt].Measure(new Constraints(0, Math.Max(0, inner - used), 0, maxHeight));
            used += trailing.Width + _trailingGap;
        }

        if (textAt >= 0)
            text = children[textAt].Measure(new Constraints(0, Math.Max(0, inner - used), 0, maxHeight));

        float width = Math.Clamp(used + text.Width + (2 * _horizontalPadding), minWidth, maxWidth);
        float content = Math.Max(leading.Height, Math.Max(text.Height, trailing.Height));
        float height = Math.Max(Math.Max(_minHeight, constraints.MinHeight), content + (2 * _verticalPadding));
        if (constraints.HasBoundedHeight)
            height = Math.Min(height, constraints.MaxHeight);

        // Source: Menu.kt, verticalAlignment = Alignment.CenterVertically.
        float x = _horizontalPadding;
        if (leadingAt >= 0)
        {
            children[leadingAt].Place(x, (height - leading.Height) / 2);
            x += leading.Width + _leadingGap;
        }

        if (textAt >= 0)
            children[textAt].Place(x, (height - text.Height) / 2);
        if (trailingAt >= 0)
            children[trailingAt].Place(width - _horizontalPadding - trailing.Width, (height - trailing.Height) / 2);
        return new Size(width, height);
    }
}
