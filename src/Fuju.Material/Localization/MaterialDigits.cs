using System.Globalization;
using System.Text;

namespace Fuju.Material;

internal static class MaterialDigits
{
    internal static string Localize(string text, string[] digits)
    {
        if (digits[0] == "0" || !text.AsSpan().ContainsAnyInRange('0', '9'))
            return text;

        var result = new StringBuilder(text.Length);
        foreach (char c in text)
        {
            if (char.IsAsciiDigit(c))
                result.Append(digits[c - '0']);
            else
                result.Append(c);
        }
        return result.ToString();
    }

    // Ours: Fuju's text offsets are UTF-16. Parse decimal digits as scalars, including supplementary
    // digits, then count and validate the ASCII digits before applying an input pattern.
    internal static string? Normalize(string text)
    {
        if (!text.AsSpan().ContainsAnyExceptInRange('0', '9'))
            return text;
        var result = new StringBuilder(text.Length);
        for (int i = 0; i < text.Length; i++)
        {
            int digit = CharUnicodeInfo.GetDecimalDigitValue(text, i);
            if (digit < 0)
                return null;
            result.Append((char)('0' + digit));
            if (char.IsHighSurrogate(text[i]))
                i++;
        }
        return result.ToString();
    }
}
