using static Fuju.Material.MaterialSearchBarDefaults;

namespace Fuju.Material;

/// <summary>The collapsed pill and the expanded header keep their own leading slot and share the rest of the row.</summary>
internal abstract class MaterialSearchLayout : Layout
{
    private MaterialSearchField? _input;

    protected MaterialSearchLayout(Node lead)
    {
        Lead = lead;
        AddChild(lead);
    }

    internal Node Lead { get; }

    // Ours: move the original editor and the caller's nodes together, preserving the selection
    // and keeping one instance of every accessible action across both presentations.
    internal void Take(MaterialSearchField input)
    {
        _input = input;
        if (input.Prefix is { } prefix)
            AddChild(prefix);
        AddChild(input.Editor);
        if (input.Suffix is { } suffix)
            AddChild(suffix);
        if (input.Trailing is { } trailing)
            AddChild(trailing);
    }

    internal void Release()
    {
        _input = null;
        while (Children.Length > 1)
            RemoveChildAt(Children.Length - 1);
    }

    protected void PlaceInput(LayoutChildren children, Size size)
    {
        // Source: SearchBar.kt, SearchBarDefaults.InputField and TextFieldImpl.kt, TextFieldMeasurePolicy.
        // Icons are offset towards the text. The 4 dp offsets account for the 16 - 12 dp next to each icon.
        bool trailing = _input?.Trailing is not null;
        float inset = Math.Min(IconOffset, size.Width / (trailing ? 2 : 1));
        float slot = Math.Min(MaterialSearchBarDefaults.IconSlot, Math.Max(0, size.Width / (trailing ? 2 : 1) - inset));
        children[0].Measure(Constraints.Tight(new Size(slot, size.Height)));
        children[0].Place(inset, 0);
        if (_input is not { } input)
            return;

        float start = inset + slot;
        float end = size.Width;
        if (trailing)
        {
            end -= inset + slot;
            LayoutChild icon = children[children.Count - 1];
            icon.Measure(Constraints.Tight(new Size(slot, size.Height)));
            icon.Place(end, 0);
        }

        // Ours: keep one interactive target's width for editing before offering space to long
        // affixes, as MaterialTextField does. Each child is measured exactly once.
        const float gap = MaterialTextFieldTokens.AffixGap;
        float budget = Math.Max(0, end - start - MaterialSearchBarDefaults.IconSlot - (2 * gap));
        int editor = 1;
        if (input.Prefix is not null)
        {
            LayoutChild prefix = children[editor++];
            Size measured = prefix.Measure(new Constraints(0, budget, 0, size.Height));
            prefix.Place(start, (size.Height - measured.Height) / 2);
            if (measured.Width > 0)
                start += measured.Width + gap;
            budget = Math.Max(0, budget - measured.Width);
        }
        if (input.Suffix is not null)
        {
            LayoutChild suffix = children[editor + 1];
            Size measured = suffix.Measure(new Constraints(0, budget, 0, size.Height));
            suffix.Place(end - measured.Width, (size.Height - measured.Height) / 2);
            if (measured.Width > 0)
                end -= measured.Width + gap;
        }
        children[editor].Measure(Constraints.Tight(new Size(Math.Max(0, end - start), InputFieldHeight)));
        children[editor].Place(start, Math.Max(0, (size.Height - InputFieldHeight) / 2));
    }
}
