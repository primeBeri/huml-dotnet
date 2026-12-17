using System.Globalization;
using System.Text;
using Huml.Net.Parser;

namespace Huml.Net.Serialization;

/// <summary>
/// Renders a HUML scalar for inclusion in an error message, so a deserialisation error can
/// name the value that failed (issue #63) without flooding or corrupting the message.
/// </summary>
/// <remarks>
/// Strings are double-quoted with backslash escapes; every other scalar is rendered
/// culture-invariantly. A string longer than <see cref="MaxStringLength"/> characters is cut
/// and followed by an ellipsis placed <em>outside</em> the closing quote, so a truncated value
/// can never be mistaken for one that ends in "…". Newlines, control characters and Unicode
/// format characters (including bidirectional overrides) are escaped, so the message stays on
/// one line and renders the same in a log, a console or a dialog.
/// </remarks>
internal static class ErrorValueFormatter
{
    /// <summary>Maximum number of source characters of a string value shown in a message.</summary>
    internal const int MaxStringLength = 80;

    private static readonly char[] FloatMarkers = ['.', 'E', 'e'];

    /// <summary>Renders <paramref name="scalar"/> as it should appear in an error message.</summary>
    internal static string Format(HumlScalar scalar) => scalar.Kind switch
    {
        ScalarKind.String => FormatString(scalar.Value as string ?? string.Empty),
        ScalarKind.Null => "null",
        ScalarKind.Bool => scalar.Value is true ? "true" : "false",
        // A number parsed from a document is shown exactly as written (2025.0, 1e3, 0x1FF,
        // 1_000): the parsed value would hide the very detail an error is about, such as the
        // decimal point in "2025.0" when an integer is required.
        ScalarKind.Integer or ScalarKind.Float when scalar.SourceText is { Length: > 0 } text => text,
        ScalarKind.Float when scalar.Value is double d => FormatFloat(d),
        // Integer (long, or ulong above long.MaxValue); NaN/Inf hold their raw token ("nan", "-inf").
        _ => Convert.ToString(scalar.Value, CultureInfo.InvariantCulture) ?? string.Empty,
    };

    /// <summary>
    /// Renders a float with no recorded source text (a hand-built <see cref="HumlScalar"/>) so it
    /// still reads as a float: a whole value gets <c>.0</c> (<c>2025.0</c>, not <c>2025</c>).
    /// </summary>
    private static string FormatFloat(double d)
    {
        var text = d.ToString("R", CultureInfo.InvariantCulture);
        return double.IsFinite(d) && text.IndexOfAny(FloatMarkers) < 0 ? text + ".0" : text;
    }

    /// <summary>Quotes, escapes and, past <see cref="MaxStringLength"/> characters, truncates a string value.</summary>
    internal static string FormatString(string value)
    {
        int length = value.Length;
        bool truncated = length > MaxStringLength;
        if (truncated)
        {
            length = MaxStringLength;
            // Never split a surrogate pair: drop a lone high surrogate left at the cut.
            if (char.IsHighSurrogate(value[length - 1]))
                length--;
        }

        var sb = new StringBuilder(length + 8);
        sb.Append('"');
        for (int i = 0; i < length; i++)
        {
            char c = value[i];
            if (char.IsHighSurrogate(c) && i + 1 < length && char.IsLowSurrogate(value[i + 1]))
            {
                sb.Append(c).Append(value[++i]); // well-formed pair (e.g. an emoji): keep as-is
                continue;
            }

            if (char.IsSurrogate(c))
            {
                AppendUnicodeEscape(sb, c); // lone surrogate: not printable on its own
                continue;
            }

            AppendEscaped(sb, c);
        }
        sb.Append('"');
        if (truncated)
            sb.Append('…');
        return sb.ToString();
    }

    private static void AppendEscaped(StringBuilder sb, char c)
    {
        switch (c)
        {
            case '"': sb.Append("\\\""); return;
            case '\\': sb.Append("\\\\"); return;
            case '\n': sb.Append("\\n"); return;
            case '\r': sb.Append("\\r"); return;
            case '\t': sb.Append("\\t"); return;
        }

        if (char.IsControl(c) || IsInvisibleOrLayoutChanging(c))
        {
            AppendUnicodeEscape(sb, c);
            return;
        }

        sb.Append(c);
    }

    private static void AppendUnicodeEscape(StringBuilder sb, char c) =>
        sb.Append("\\u").Append(((int)c).ToString("X4", CultureInfo.InvariantCulture));

    // Format characters (Cf: bidi overrides, zero-width joiners, BOM) and line/paragraph
    // separators would reorder, hide or break the message text when displayed.
    private static bool IsInvisibleOrLayoutChanging(char c) =>
        CharUnicodeInfo.GetUnicodeCategory(c) is UnicodeCategory.Format
            or UnicodeCategory.LineSeparator
            or UnicodeCategory.ParagraphSeparator;
}
