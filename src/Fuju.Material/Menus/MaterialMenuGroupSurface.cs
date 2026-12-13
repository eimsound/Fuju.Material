// The values transcribed here are from androidx.compose.material3 1.5.0, Copyright (C) 2021 The Android Open
// Source Project, licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

namespace Fuju.Material;

/// <summary>
/// The container of an expressive menu: Menu.kt's <c>DropdownMenuGroup</c>, whose shape is the group's own until the
/// pointer has been over it and left, and its inactive shape from then on, until the pointer comes back.
/// </summary>
internal sealed class MaterialMenuGroupSurface : Layout
{
    private readonly Node _content;
    private bool _hasBeenHovered;
    private bool _inactive;

    internal MaterialMenuGroupSurface(Node content, MaterialMenuKind kind)
    {
        _content = content;
        AddChild(content);
        this.Style(MaterialMenuStyles.Container(kind));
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
        this.CornerRadius(inactive ? MaterialCorners.Small : MaterialCorners.Large);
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
