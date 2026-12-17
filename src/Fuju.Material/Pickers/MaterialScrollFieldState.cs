namespace Fuju.Material;

/// <summary>
/// The position of a <see cref="MaterialScrollFieldNode"/>: which option it has selected and which one it is scrolling past, from
/// ScrollField.kt's <c>ScrollFieldState</c>.
/// </summary>
/// <remarks>
/// Ours: the reference keeps a <c>PagerState</c> and wraps by scrolling a finite pager; this keeps a fractional position that is
/// never wrapped, over a list whose labels repeat, so a wheel turning past its last option carries on into its first instead of
/// running back through the whole list to reach it.
/// </remarks>
public sealed class MaterialScrollFieldState
{
    private int _selected;
    private float _position;
    private float _targetPosition;

    /// <summary>Creates the state of a field with the given number of options.</summary>
    /// <param name="itemCount">How many options the field scrolls through, at least one.</param>
    /// <param name="selectedIndex">The option selected at first.</param>
    public MaterialScrollFieldState(int itemCount, int selectedIndex = 0)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(itemCount, 1);
        ItemCount = itemCount;
        // Source: ScrollField.kt, rememberScrollFieldState: index.coerceIn(0, itemCount - 1).
        _selected = Math.Clamp(selectedIndex, 0, itemCount - 1);
        _position = _selected;
        _targetPosition = _selected;
    }

    /// <summary>How many options the field scrolls through.</summary>
    public int ItemCount { get; private set; }

    // Ours: reindexing the hours of the same time is a presentation change. A selection event
    // would write a new value into the picker and, through it, into other windows.
    internal void ResetOptions(int itemCount, int selectedIndex)
    {
        ItemCount = itemCount;
        _targetPosition = selectedIndex;
        Arrive(selectedIndex, false);
    }

    /// <summary>The option selected now.</summary>
    public int SelectedIndex => _selected;

    /// <summary>Where an option next lies along the wheel's unrolled length, counting from where it is now.</summary>
    internal float TargetOf(int index)
    {
        float wrapped = Wrap(index);
        return wrapped + (ItemCount * MathF.Round((_position - wrapped) / ItemCount));
    }

    /// <summary>Where the wheel is, in options: 2.4 is a fifth of the way from option 2 to option 3.</summary>
    public float Position => _position;

    /// <summary>Whether a drag or a snap is moving the wheel.</summary>
    public bool IsScrollInProgress { get; private set; }

    /// <summary>
    /// Where the wheel was last asked to be, along its unrolled length. A wheel that is put back into the tree starts here rather
    /// than where it was drawn last: a caller can move it while it is away, and the option it was asked for is the one it shows.
    /// </summary>
    internal float TargetPosition => _targetPosition;

    /// <summary>The requested option, even while other options pass through the centre.</summary>
    internal int TargetIndex => Nearest(_targetPosition);

    /// <summary>Asks the field to move to an option, which it animates to.</summary>
    /// <param name="index">The option; one outside the list is taken as its first or its last.</param>
    // Source: ScrollField.kt, ScrollFieldState.scrollToOption and animateScrollToOption: option.coerceIn(0, itemCount - 1).
    public void ScrollToOption(int index) => Select(Math.Clamp(index, 0, ItemCount - 1));

    /// <summary>Asks the field to select an option, which it animates to.</summary>
    /// <param name="index">The option, wrapped into the list.</param>
    public void Select(int index)
    {
        int wrapped = Wrap(index);
        float target = TargetOf(wrapped);
        if (!IsScrollInProgress && wrapped == _selected && MathF.Abs(_position - target) < 0.001f)
            return;
        _selected = wrapped;
        _targetPosition = target;
        TargetChanged?.Invoke(target);
        SelectedChanged?.Invoke(wrapped);
    }

    /// <summary>
    /// Runs when the field is asked for an option, before it has turned to it: by a key, a click, a wheel notch, the end of a
    /// drag or <see cref="Select"/>. It is how a picker follows which hour or minute the reader chose.
    /// </summary>
    public event Action<int>? SelectedChanged;

    /// <summary>
    /// Asks the field to animate to a position on its unrolled length, raised by <see cref="Select"/>; it is not an option index,
    /// because the wheel keeps turning in the direction it was going rather than back to the nearest equal option.
    /// </summary>
    internal event Action<float>? TargetChanged;

    /// <summary>Records where the field is drawing itself, which the field calls as it moves.</summary>
    internal void Advance(float position, int selected, bool scrolling) => Arrive(position, scrolling, selected);

    /// <summary>
    /// Records where the field is, and whether it is moving: what it draws, what it has settled on, and whether a picker may move
    /// it to the time it holds.
    /// </summary>
    internal void Arrive(float position, bool scrolling, int? selected = null)
    {
        _position = position;
        _selected = Wrap(selected ?? Nearest(position));
        IsScrollInProgress = scrolling;
    }

    /// <summary>The option a position is nearest, wrapped into the list.</summary>
    internal int Nearest(float position) => Wrap((int)MathF.Round(position));

    private int Wrap(int index) => ((index % ItemCount) + ItemCount) % ItemCount;
}
