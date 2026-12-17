// Adapted from ExposedDropdownMenuSamples.kt, Copyright 2022 The Android Open Source Project,
// licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

using System.Text;
using Fuju.Typography;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>A matching option, with its original index and the positions of the matched text in the label.</summary>
internal readonly struct MaterialDropdownMatch(int index, string label, int[]? positions)
{
    internal int Index { get; } = index;
    internal string Label { get; } = label;

    // Source: ExposedDropdownMenuSamples.kt, filteredBy and underlineSubsequence. A match has the query's
    // characters in order, ignoring case. Ours: compare whole Unicode scalars so a supplementary character
    // cannot match halves of two different characters or be split between spans.
    internal static List<MaterialDropdownMatch> Filter(IReadOnlyList<string> options, string query,
        Func<string, string, bool>? matches)
    {
        var results = new List<MaterialDropdownMatch>();
        int[]? hits = matches is null && query.Length > 0 ? new int[query.Length] : null;
        for (int i = 0; i < options.Count; i++)
        {
            string option = options[i];
            if (matches is not null && !matches(option, query))
                continue;
            if (hits is not null && !Find(option, query, hits))
                continue;
            results.Add(new MaterialDropdownMatch(i, option, hits?.AsSpan().ToArray()));
        }

        return results;
    }

    private static bool Find(string option, string query, int[] hits)
    {
        int start = 0, read = 0;
        foreach (Rune rune in query.EnumerateRunes())
        {
            int length = rune.Utf16SequenceLength;
            int delta = option.AsSpan(start).IndexOf(query.AsSpan(read, length), StringComparison.OrdinalIgnoreCase);
            if (delta < 0)
                return false;
            start += delta;
            for (int n = 0; n < length; n++)
                hits[read++] = start++;
        }

        return true;
    }

    internal TextNode BuildLabel()
    {
        if (positions is null)
            return Text(Label);

        var spans = new List<TextSpan>();
        int start = 0;
        for (int i = 0; i < positions.Length;)
        {
            int first = positions[i++];
            if (first > start)
                spans.Add(Span(Label[start..first]));
            start = first + 1;
            while (i < positions.Length && positions[i] == start)
            {
                i++;
                start++;
            }
            spans.Add(Span(Label[first..start]).Underline());
        }

        if (start < Label.Length)
            spans.Add(Span(Label[start..]));
        return Text([.. spans]);
    }
}
