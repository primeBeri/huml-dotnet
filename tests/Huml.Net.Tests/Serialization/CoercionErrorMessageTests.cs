using AwesomeAssertions;
using Huml.Net.Exceptions;
using Huml.Net.Serialization;
using Huml.Net.Versioning;
using Xunit;

namespace Huml.Net.Tests.Serialization;

/// <summary>
/// Regression tests for GitHub issue #63 (TASK-040): a scalar that cannot be converted to its
/// target type produces an error that names the offending value, the underlying (non-nullable)
/// target type, and keeps the original .NET exception as <see cref="Exception.InnerException"/>.
/// </summary>
public sealed class CoercionErrorMessageTests
{
    private static readonly HumlOptions Opts = HumlOptions.LatestSupported;

    private enum Colour { Red, Green }

    private sealed class Target
    {
        public Guid Id { get; set; }
        public Guid? MaybeId { get; set; }
        public Uri? Link { get; set; }
        public Version? Ver { get; set; }
        public int Count { get; set; }
        public int? MaybeCount { get; set; }
        public ushort Small { get; set; }
        public Colour Colour { get; set; }
        public DateTime At { get; set; }
#if NET6_0_OR_GREATER
        public DateOnly Day { get; set; }
#endif
    }

    private static HumlDeserializeException Fail(string entry, HumlOptions? options = null)
    {
        var act = () => HumlSerializer.Deserialize<Target>($"%HUML v0.2.0\n{entry}\n", options ?? Opts);
        return act.Should().Throw<HumlDeserializeException>().Which;
    }

    private static int Occurrences(string haystack, string needle)
    {
        int count = 0;
        for (int i = haystack.IndexOf(needle, StringComparison.Ordinal); i >= 0;
             i = haystack.IndexOf(needle, i + needle.Length, StringComparison.Ordinal))
            count++;
        return count;
    }

    // ── String-backed scalars (issue #57 types) ─────────────────────────────

    [Fact]
    public void Guid_error_names_the_value_key_and_position()
    {
        var ex = Fail("Id: \"1111-not-a-guid\"");

        ex.Message.Should().Be("[line 2, col 4] Key 'Id': Cannot convert \"1111-not-a-guid\" to 'Guid'.");
        ex.Key.Should().Be("Id");
        ex.InnerException.Should().BeOfType<FormatException>();
    }

    [Fact]
    public void Nullable_target_names_the_underlying_type()
    {
        var ex = Fail("MaybeId: \"1234\"");

        ex.Message.Should().EndWith("Cannot convert \"1234\" to 'Guid'.");
        ex.Message.Should().NotContain("Nullable");
    }

    [Fact]
    public void Uri_error_names_the_value()
    {
        var ex = Fail("Link: \"http://\"");

        ex.Message.Should().EndWith("Cannot convert \"http://\" to 'Uri'.");
        ex.InnerException.Should().BeAssignableTo<FormatException>();
    }

    [Theory]
    [InlineData("1")]        // too few components: ArgumentException
    [InlineData("one.two")]  // non-numeric component: FormatException
    public void Version_error_names_the_value_and_the_expected_shape(string raw)
    {
        var ex = Fail($"Ver: \"{raw}\"");

        ex.Message.Should().EndWith(
            $"Cannot convert \"{raw}\" to 'Version'. Expected major.minor[.build[.revision]], e.g. \"1.2.3\".");
        ex.InnerException.Should().NotBeNull();
    }

    [Fact]
    public void Boolean_into_guid_names_the_bare_value()
    {
        var ex = Fail("Id: true");

        ex.Message.Should().EndWith("Cannot convert true to 'Guid'.");
        ex.InnerException.Should().BeOfType<InvalidCastException>();
    }

    // ── Numeric ──────────────────────────────────────────────────────────────

    [Fact]
    public void Integer_overflow_names_the_value_and_the_range_problem()
    {
        var ex = Fail("Small: 70000");

        ex.Message.Should().EndWith(
            "Cannot convert 70000 to 'UInt16'. The value is outside the range of 'UInt16'.");
        ex.InnerException.Should().BeOfType<OverflowException>();
    }

    [Fact]
    public void Literal_above_long_range_into_int_names_the_value()
    {
        var ex = Fail("Count: 18446744073709551615");

        ex.Message.Should().Contain("Cannot convert 18446744073709551615 to 'Int32'.");
        ex.InnerException.Should().BeOfType<OverflowException>();
    }

    [Theory]
    [InlineData("nan", "nan")]
    [InlineData("-inf", "inf")]
    [InlineData("+inf", "inf")]
    public void Nan_and_inf_into_an_integer_name_the_token(string token, string kindWord)
    {
        var ex = Fail($"MaybeCount: {token}");

        ex.Message.Should().EndWith(
            $"Cannot convert {token} to 'Int32'. Only float and double accept {kindWord}.");
    }

    [Fact]
    public void String_into_numeric_without_opt_in_names_the_value()
    {
        var ex = Fail("Count: \"42\"");

        ex.Message.Should().Contain("Cannot assign string scalar \"42\" to numeric type 'Int32'.");
        ex.Message.Should().Contain("AllowReadingFromString");
    }

    [Fact]
    public void Unparseable_string_into_numeric_names_the_value_exactly_once()
    {
        // On .NET 8+ the BCL FormatException text itself contains the value; it must not be
        // appended, or the value would appear twice (and untruncated).
        var options = new HumlOptions { NumberHandling = HumlNumberHandling.AllowReadingFromString };
        var ex = Fail("Count: \"abc\"", options);

        ex.Message.Should().EndWith("Cannot convert \"abc\" to 'Int32'.");
        Occurrences(ex.Message, "abc").Should().Be(1);
        ex.InnerException.Should().BeOfType<FormatException>();
    }

    // ── Enums ────────────────────────────────────────────────────────────────

    [Fact]
    public void Unknown_enum_name_names_the_value()
    {
        var ex = Fail("Colour: \"purple\"");

        ex.Message.Should().EndWith("Value \"purple\" is not a valid member of enum 'Colour'.");
    }

    [Fact]
    public void Non_string_into_enum_names_the_value()
    {
        var ex = Fail("Colour: true");

        ex.Message.Should().EndWith("Cannot convert true to enum 'Colour'.");
    }

    // ── Date/time ────────────────────────────────────────────────────────────

#if NET6_0_OR_GREATER
    [Fact]
    public void DateOnly_error_names_the_value_and_the_accepted_form()
    {
        var ex = Fail("Day: \"10/12/2026\"");

        ex.Message.Should().EndWith(
            "Cannot convert \"10/12/2026\" to 'DateOnly'. Accepted ISO 8601 forms: yyyy-MM-dd.");
        Occurrences(ex.Message, "10/12/2026").Should().Be(1);
    }
#endif

    // ── Rendering safeguards ────────────────────────────────────────────────

    [Fact]
    public void Long_value_is_truncated_with_an_ellipsis()
    {
        var raw = new string('x', 200);
        var ex = Fail($"Id: \"{raw}\"");

        var shown = new string('x', ErrorValueFormatter.MaxStringLength);
        ex.Message.Should().EndWith($"Cannot convert \"{shown}\"… to 'Guid'.");
        ex.Message.Should().NotContain(new string('x', ErrorValueFormatter.MaxStringLength + 1));
    }

    [Fact]
    public void Multi_line_value_is_escaped_onto_one_line()
    {
        var ex = Fail("Id: \"line1\\nline2\"");

        ex.Message.Should().EndWith("Cannot convert \"line1\\nline2\" to 'Guid'.");
        ex.Message.Should().NotContain("\n");
    }

    [Fact]
    public void Truncation_and_escaping_also_apply_to_date_time_errors()
    {
        var raw = "first\\n" + new string('z', 100);
        var ex = Fail($"At: \"{raw}\"");

        ex.Message.Should().Contain("Cannot convert \"first\\nzzz");
        ex.Message.Should().Contain("\"… to 'DateTime'. Accepted ISO 8601 forms:");
        ex.Message.Should().NotContain("\n");
        ex.Message.Should().NotContain(new string('z', ErrorValueFormatter.MaxStringLength));
    }

    [Fact]
    public void Root_level_scalar_error_has_no_key_prefix()
    {
        var act = () => HumlSerializer.Deserialize<Guid>("%HUML v0.2.0\n\"nope\"\n", Opts);

        act.Should().Throw<HumlDeserializeException>()
            .Which.Message.Should().Be("Cannot convert \"nope\" to 'Guid'.");
    }
}
