using Fuju;
using Fuju.Accessibility;
using Fuju.Material;
using Fuju.Platform;
using Fuju.Theming;
using Icons = Fuju.MaterialIcons.Outlined;
using static Fuju.UI;
using static MaterialGallery.Examples;

namespace MaterialGallery;

sealed partial class DragHandlePage : Component
{
    [State] private partial float InboxShare { get; set; } = 40;
    [State] private partial bool Dragging { get; set; }
    private float _initial;

    private void Resize(DragEventArgs e)
    {
        if (e.Phase == DragPhase.Started)
            _initial = InboxShare;
        Dragging = e.Phase is DragPhase.Started or DragPhase.Moved;
        if (e.Phase == DragPhase.Cancelled)
        {
            InboxShare = _initial;
            return;
        }

        // The two growing panes share the row after the handle takes its width. Total includes
        // the motion that started the drag and stays in window coordinates as the handle moves.
        float free = e.Node.Parent!.Bounds.Width - e.Node.Bounds.Width;
        float delta = e.Node.IsRightToLeft ? -e.Total.X : e.Total.X;
        if (free > 0)
            InboxShare = Math.Clamp(_initial + 100 * delta / free, 25, 75);
    }

    protected override Node Build() => Example("Mail panes",
        Column(
            Row(
                MaterialUI.Surface(Stack(Icon(Icons.Inbox).Width(32).Height(32)).AlignItems(Align.Center))
                    .Fill(MaterialColors.PrimaryContainer).Corner(MaterialCorners.Large)
                    .Grow(() => InboxShare),
                MaterialUI.Label(
                    MaterialUI.VerticalDragHandle(Resize).Height(60).AlignSelf(Align.Center)
                        .Adjustable(() => InboxShare, value => InboxShare = (float)value, 25, 75, smallChange: 5,
                            orientation: Orientation.Vertical)
                        .Role(SemanticRole.Splitter).AccessibleName("Inbox width in percent")
                        .Cursor(CursorShape.ResizeColumn).CornerRadius(MaterialCorners.Medium)
                        .FocusVisible(s => s.FocusVisual(-4, 0)),
                    () => MaterialUI.LabelSurface(() => $"{InboxShare / 100:P0}"), () => Dragging),
                MaterialUI.Surface(Stack(Icon(Icons.Mail).Width(32).Height(32)).AlignItems(Align.Center))
                    .Fill(MaterialColors.TertiaryContainer).Corner(MaterialCorners.Large)
                    .Grow(() => 100 - InboxShare))
                .Height(156).AlignItems(Align.Stretch),
            Text(() => $"Inbox {InboxShare / 100:P0}   ·   Message {(100 - InboxShare) / 100:P0}")
                .TextStyle(MaterialTypography.TitleSmall).Wrap(),
            MaterialUI.FilledTonalButton("Reset widths", () => InboxShare = 40).AlignSelf(Align.Start))
            .Gap(16).AlignItems(Align.Stretch),
        "Drag sideways to resize the inbox. With the handle focused, use the arrow keys, Home or End.");
}
