using AwesomeAssertions;
using Huml.Net.Exceptions;
using Huml.Net.Parser;
using Huml.Net.Versioning;
using Xunit;

namespace Huml.Net.Tests.Serialization;

/// <summary>
/// Regression tests for GitHub issue #55 (TASK-036): integer literals in
/// (<see cref="long.MaxValue"/>, <see cref="ulong.MaxValue"/>] parse as <see cref="ulong"/> so the
/// serialiser and parser agree on the supported range. Literals never wrap silently.
/// </summary>
public sealed class UnsignedIntegerRangeTests
{
    private static readonly HumlOptions Opts = HumlOptions.LatestSupported;

    private sealed class WithULong
    {
        public ulong X { get; set; }
        public ulong? Y { get; set; }
    }

    private enum Big : ulong
    {
        Small = 1,
        Huge = ulong.MaxValue,
    }

    private sealed class WithBigEnum
    {
        public Big E { get; set; }
    }

    private static object? ParseValue(string literal)
    {
        var doc = HumlSerializer.Parse($"%HUML v0.2.0\nv: {literal}\n", Opts);
        return ((HumlScalar)((HumlMapping)doc.Entries[0]).Value).Value;
    }

    [Theory]
    [InlineData("18446744073709551615")]
    [InlineData("0xFFFFFFFFFFFFFFFF")]
    [InlineData("0o1777777777777777777777")]
    [InlineData("0b1111111111111111111111111111111111111111111111111111111111111111")]
    [InlineData("18_446_744_073_709_551_615")]
    public void Literal_at_ulong_max_parses_as_ulong_without_wrapping(string literal)
    {
        ParseValue(literal).Should().BeOfType<ulong>().Which.Should().Be(ulong.MaxValue);
    }

    [Theory]
    [InlineData("9223372036854775808", 9223372036854775808UL)]
    [InlineData("0x8000000000000000", 9223372036854775808UL)]
    [InlineData("+9999999999999999999", 9999999999999999999UL)]
    public void Literal_just_above_long_max_parses_as_ulong(string literal, ulong expected)
    {
        ParseValue(literal).Should().BeOfType<ulong>().Which.Should().Be(expected);
    }

    [Theory]
    [InlineData("9223372036854775807", long.MaxValue)]
    [InlineData("-9223372036854775808", long.MinValue)]
    [InlineData("0", 0L)]
    [InlineData("-0x8000000000000000", long.MinValue)]
    public void Literal_within_long_range_still_parses_as_long(string literal, long expected)
    {
        ParseValue(literal).Should().BeOfType<long>().Which.Should().Be(expected);
    }

    [Theory]
    [InlineData("18446744073709551616")]
    [InlineData("0x10000000000000000")]
    [InlineData("-9223372036854775809")]
    [InlineData("-0x8000000000000001")]
    [InlineData("-18446744073709551615")]
    public void Literal_outside_supported_range_throws(string literal)
    {
        var act = () => ParseValue(literal);
        act.Should().Throw<HumlParseException>()
            .WithMessage("*overflows*")
            .WithMessage("*-9223372036854775808 to 18446744073709551615*");
    }

    [Fact]
    public void Ulong_max_round_trips_through_untyped_dictionary()
    {
        var text = HumlSerializer.Serialize(new Dictionary<string, object?> { ["y"] = ulong.MaxValue }, Opts);

        var back = HumlSerializer.Deserialize<Dictionary<string, object?>>(text, Opts);

        back["y"].Should().BeOfType<ulong>().Which.Should().Be(ulong.MaxValue);
    }

    [Fact]
    public void Ulong_and_nullable_ulong_properties_round_trip()
    {
        var original = new WithULong { X = ulong.MaxValue, Y = (ulong)long.MaxValue + 1 };

        var back = HumlSerializer.Deserialize<WithULong>(HumlSerializer.Serialize(original, Opts), Opts);

        back.X.Should().Be(ulong.MaxValue);
        back.Y.Should().Be((ulong)long.MaxValue + 1);
    }

    [Fact]
    public void Ulong_backed_enum_round_trips_from_numeric_literal()
    {
        HumlSerializer.Deserialize<WithBigEnum>("%HUML v0.2.0\nE: 18446744073709551615\n", Opts)
            .E.Should().Be(Big.Huge);
    }

    [Fact]
    public void Large_literal_widens_into_decimal_and_double()
    {
        HumlSerializer.Deserialize<decimal>("%HUML v0.2.0\n18446744073709551615\n", Opts)
            .Should().Be(18446744073709551615m);
        HumlSerializer.Deserialize<double>("%HUML v0.2.0\n18446744073709551615\n", Opts)
            .Should().Be(18446744073709551615d);
    }

    [Theory]
    [InlineData(typeof(long))]
    [InlineData(typeof(int))]
    [InlineData(typeof(uint))]
    [InlineData(typeof(short))]
    [InlineData(typeof(byte))]
    public void Large_literal_into_narrower_integer_throws_deserialize_exception(Type target)
    {
        var act = () => HumlSerializer.Deserialize("%HUML v0.2.0\n18446744073709551615\n", target, Opts);
        act.Should().Throw<HumlDeserializeException>();
    }
}
