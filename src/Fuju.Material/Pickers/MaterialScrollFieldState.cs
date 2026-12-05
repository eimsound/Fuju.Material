namespace Fuju.Material;

/// <summary>
/// The position of a <see cref="MaterialScrollFieldNode"/>: which option it has selected and which one it is scrolling past, from
/// ScrollField.kt's <c>ScrollFieldState</c>.
/// </summary>
/// <remarks>
/// Ours: the reference keeps a <c>PagerState</c> and wraps by scrolling a finite pager; this keeps a fractional position over a
/// list that repeats, so a wheel can turn past its last option into its first without a seam.
/// </remarks>
public sealed class MaterialScrollFieldState
{
    private int _selected;
    private float _position;

    /// <summary>Creates the state of a field with the given number of options.</summary>
    /// <param name="itemCount">How many options the field scrolls through, at least one.</param>
    /// <param name="selectedIndex">The option selected at first.</param>
    public MaterialScrollFieldState(int itemCount, int selectedIndex = 0)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(itemCount, 1);
        ItemCount = itemCount;
        _selected = Wrap(selectedIndex);
        _position = _selected;
    }

    /// <summary>How many options the field scrolls through.</summary>
    public int ItemCount { get; }

    /// <summary>The option selected now.</summary>
    public int SelectedIndex => _selected;

    /// <summary>Where the wheel is, in options: 2.4 is a fifth of the way from option 2 to option 3.</summary>
    public float Position => _position;

    /// <summary>Whether a drag or a snap is moving the wheel.</summary>
    public bool IsScrollInProgress { get; private set; }

    /// <summary>Asks the field to move to an option, which it animates to.</summary>
    /// <param name="index">The option, wrapped into the list.</param>
    public void ScrollToOption(int index) => Select(index);

    /// <summary>Asks the field to select an option, which it animates to.</summary>
    /// <param name="index">The option, wrapped into the list.</param>
    public void Select(int index)
    {
        int wrapped = Wrap(index);
        if (!IsScrollInProgress && wrapped == _selected && _position == wrapped)
            return;
        _selected = wrapped;
        TargetChanged?.Invoke(wrapped);
        SelectedChanged?.Invoke(wrapped);
    }

    /// <summary>
    /// Runs when the field settles on a different option, which is how a picker follows which hour or minute the reader chose.
    /// </summary>
    public event Action<int>? SelectedChanged;

    /// <summary>Asks the field to animate to an option, raised by <see cref="Select"/>.</summary>
    internal event Action<int>? TargetChanged;

    /// <summary>Records where the field is drawing itself, which the field calls as it moves.</summary>
    internal void Advance(float position, int selected, bool scrolling)
    {
        _position = position;
        _selected = Wrap(selected);
        IsScrollInProgress = scrolling;
    }

    /// <summary>The option a position is nearest, wrapped into the list.</summary>
    internal int Nearest(float position) => Wrap((int)MathF.Round(position));

    private int Wrap(int index) => ((index % ItemCount) + ItemCount) % ItemCount;
}
