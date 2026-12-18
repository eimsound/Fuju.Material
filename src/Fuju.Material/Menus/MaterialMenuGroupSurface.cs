// The values transcribed here are from androidx.compose.material3 1.5.0, Copyright (C) 2021 The Android Open
// Source Project, licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

namespace Fuju.Material;

/// <summary>
/// A group of an expressive menu: Menu.kt's <c>DropdownMenuGroup</c>, whose shape is the group's own until the pointer
/// has been over it and left, and its inactive shape from then on, until the pointer comes back.
/// </summary>
internal sealed class MaterialMenuGroupSurface : Layout
{
    private readonly Node _content;
    private bool _hasBeenHovered;
    private readonly int _index;
    private readonly int _count;
    private bool _inactive;

    /// <summary>A group of a menu.</summary>
    /// <param name="content">The group's entries.</param>
    /// <param name="kind">The menu's colours.</param>
    /// <param name="index">Which group, from 0 at the top.</param>
    /// <param name="count">How many groups the menu has.</param>
    internal MaterialMenuGroupSurface(Node content, MaterialMenuKind kind, int index, int count)
    {
        _content = content;
        _index = index;
        _count = count;
        AddChild(content);
        this.Style(MaterialMenuStyles.Container(kind));
        Shape();
        // The node's own hover reaches OnStateSourceChanged through a follower, as a part's does.
        AddInteractionFollower(this);
    }

    /// <summary>Whether the group shows its inactive shape.</summary>
    internal bool IsInactive => _inactive;

    /// <inheritdoc/>
    protected override void OnStateSourceChanged()
    {
        base.OnStateSourceChanged();
        bool hovered = IsHovered;
        if (hovered)
            _hasBeenHovered = true;
        // Source: Menu.kt shapeByInteraction(MenuGroupShapes, hasBeenHovered, hovered): the inactive shape
        // (MenuDefaults.inactiveGroupShape, SegmentedMenuTokens.InactiveContainerShape, CornerSmall) once the pointer has
        // left a group it was over, the group's shape (CornerLarge for a menu of one group) otherwise.
        bool inactive = _hasBeenHovered && !hovered;
        if (inactive == _inactive)
            return;
        _inactive = inactive;
        Shape();
    }

    // Source: MenuDefaults.groupShape(index, count): standaloneGroupShape (SegmentedMenuTokens.ContainerShape,
    // CornerLarge) for a menu of one group, leadingGroupShape and trailingGroupShape (CornerValueLarge at the menu's outer
    // edge, CornerValueSmall at the inner one) for its first and last, and middleGroupShape (SegmentedMenuTokens.GroupShape,
    // CornerSmall) between them.
    private void Shape()
    {
        const float Large = 16, Small = 8;
        if (_inactive || _count > 2 && _index > 0 && _index < _count - 1)
            this.CornerRadius(MaterialCorners.Small);
        else if (_count <= 1)
            this.CornerRadius(MaterialCorners.Large);
        else if (_index == 0)
            this.CornerRadius(new CornerRadii(Large, Large, Small, Small));
        else
            this.CornerRadius(new CornerRadii(Small, Small, Large, Large));
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = default;
        for (int i = 0; i < children.Count; i++)
        {
            LayoutChild child = children[i];
            if (!ReferenceEquals(child.Node, _content))
                continue;
            size = child.Measure(constraints);
            child.Place(0, 0);
        }

        return size;
    }
}
