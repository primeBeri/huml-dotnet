using AwesomeAssertions;
using Huml.Net.Parser;
using Huml.Net.Serialization;
using Xunit;

namespace Huml.Net.Tests.Serialization;

/// <summary>
/// Unit tests for the value rendering used in deserialisation error messages (issue #63, TASK-040).
/// </summary>
public sealed class ErrorValueFormatterTests
{
    [Theory]
    [InlineData(ScalarKind.Integer, 42L, "42")]
    [InlineData(ScalarKind.Integer, -9223372036854775808L, "-9223372036854775808")]
    [InlineData(ScalarKind.Integer, 18446744073709551615UL, "18446744073709551615")]
    [InlineData(ScalarKind.Float, 1.5, "1.5")]
    [InlineData(ScalarKind.Float, 1e300, "1E+300")]
    [InlineData(ScalarKind.Bool, true, "true")]
    [InlineData(ScalarKind.Bool, false, "false")]
    [InlineData(ScalarKind.Null, null, "null")]
    [InlineData(ScalarKind.NaN, "nan", "nan")]
    [InlineData(ScalarKind.Inf, "-inf", "-inf")]
    [InlineData(ScalarKind.Inf, "+inf", "+inf")]
    [InlineData(ScalarKind.String, "abc", "\"abc\"")]
    public void Format_renders_each_scalar_kind(ScalarKind kind, object? value, string expected)
    {
        ErrorValueFormatter.Format(new HumlScalar(kind, value)).Should().Be(expected);
    }

    [Fact]
    public void Float_rendering_is_culture_invariant()
    {
        var previous = Thread.CurrentThread.CurrentCulture;
        try
        {
            Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
            ErrorValueFormatter.Format(new HumlScalar(ScalarKind.Float, 1.5)).Should().Be("1.5");
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = previous;
        }
    }

    [Theory]
    [InlineData("say \"hi\"", "\"say \\\"hi\\\"\"")]
    [InlineData("C:\\temp", "\"C:\\\\temp\"")]
    [InlineData("a\nb\r\nc\td", "\"a\\nb\\r\\nc\\td\"")]
    [InlineData("bell\u0007", "\"bell\\u0007\"")]
    [InlineData("abc\u202Edef", "\"abc\\u202Edef\"")]       // bidi override (Trojan Source)
    [InlineData("zero\u200Bwidth", "\"zero\\u200Bwidth\"")]  // zero-width space (Cf)
    [InlineData("line\u2028sep", "\"line\\u2028sep\"")]
    [InlineData("caf\u00e9 \U0001F600", "\"caf\u00e9 \U0001F600\"")] // printable non-ASCII kept
    public void FormatString_escapes_characters_that_would_break_or_disguise_the_message(string input, string expected)
    {
        ErrorValueFormatter.FormatString(input).Should().Be(expected);
    }

    [Fact]
    public void FormatString_escapes_lone_surrogates()
    {
        ErrorValueFormatter.FormatString("x\uD800y").Should().Be("\"x\\uD800y\"");
        ErrorValueFormatter.FormatString("x\uDC00y").Should().Be("\"x\\uDC00y\"");
    }

    [Fact]
    public void FormatString_keeps_a_value_of_exactly_the_limit_whole()
    {
        var value = new string('a', ErrorValueFormatter.MaxStringLength);
        ErrorValueFormatter.FormatString(value).Should().Be($"\"{value}\"");
    }

    [Fact]
    public void FormatString_truncates_past_the_limit_with_ellipsis_outside_the_quotes()
    {
        var value = new string('a', ErrorValueFormatter.MaxStringLength) + "TAIL";
        ErrorValueFormatter.FormatString(value)
            .Should().Be($"\"{new string('a', ErrorValueFormatter.MaxStringLength)}\"\u2026");
    }

    [Fact]
    public void FormatString_never_splits_a_surrogate_pair_at_the_cut()
    {
        // 79 'a's then an emoji (2 chars) puts the high surrogate at index 79, the last kept slot.
        var value = new string('a', ErrorValueFormatter.MaxStringLength - 1) + "\U0001F600" + "rest";
        var formatted = ErrorValueFormatter.FormatString(value);

        formatted.Should().Be($"\"{new string('a', ErrorValueFormatter.MaxStringLength - 1)}\"\u2026");
    }

    [Fact]
    public void FormatString_counts_source_characters_not_escaped_output()
    {
        var value = new string('\n', ErrorValueFormatter.MaxStringLength + 1);
        var formatted = ErrorValueFormatter.FormatString(value);

        formatted.Should().EndWith("\"\u2026");
        formatted.Should().NotContain("\n");
        // 80 escaped newlines (2 chars each) + 2 quotes + ellipsis
        formatted.Length.Should().Be((ErrorValueFormatter.MaxStringLength * 2) + 3);
    }
}
