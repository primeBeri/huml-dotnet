using AwesomeAssertions;
using Huml.Net.Serialization;
using Huml.Net.Versioning;
using Xunit;

namespace Huml.Net.Tests.Serialization;

/// <summary>
/// Regression tests for GitHub issue #54 (TASK-035): <c>nan</c>, <c>inf</c>, <c>+inf</c> and
/// <c>-inf</c> must deserialise into untyped (<c>object</c>) targets as <see cref="double"/>
/// values, so untyped trees containing special floats round-trip.
/// </summary>
public sealed class SpecialFloatUntypedTests
{
    private static readonly HumlOptions Opts = HumlOptions.LatestSupported;

    private sealed class WithExtensionData
    {
        public int Known { get; set; }

        [HumlExtensionData]
        public Dictionary<string, object?>? Extra { get; set; }
    }

    private sealed class WithObjectProperty
    {
        public object? Value { get; set; }
    }

    [Theory]
    [InlineData("nan", double.NaN)]
    [InlineData("inf", double.PositiveInfinity)]
    [InlineData("+inf", double.PositiveInfinity)]
    [InlineData("-inf", double.NegativeInfinity)]
    public void Special_float_reads_into_dictionary_of_object(string literal, double expected)
    {
        var dict = HumlSerializer.Deserialize<Dictionary<string, object?>>($"%HUML v0.2.0\nx: {literal}\n", Opts);

        dict["x"].Should().BeOfType<double>().Which.Should().Be(expected);
    }

    [Theory]
    [InlineData("nan", double.NaN)]
    [InlineData("-inf", double.NegativeInfinity)]
    public void Special_float_reads_into_object_root_and_property(string literal, double expected)
    {
        HumlSerializer.Deserialize<object>($"%HUML v0.2.0\n{literal}\n", Opts)
            .Should().BeOfType<double>().Which.Should().Be(expected);

        var poco = HumlSerializer.Deserialize<WithObjectProperty>($"%HUML v0.2.0\nValue: {literal}\n", Opts);
        poco.Value.Should().BeOfType<double>().Which.Should().Be(expected);
    }

    [Fact]
    public void Special_floats_read_into_list_of_object()
    {
        var list = HumlSerializer.Deserialize<List<object?>>("%HUML v0.2.0\n- nan\n- +inf\n- -inf\n- 1.5\n", Opts);

        list.Should().Equal(double.NaN, double.PositiveInfinity, double.NegativeInfinity, 1.5);
    }

    [Fact]
    public void Untyped_dictionary_with_special_floats_round_trips()
    {
        var original = new Dictionary<string, object?>
        {
            ["a"] = double.NaN,
            ["b"] = double.PositiveInfinity,
            ["c"] = double.NegativeInfinity,
        };

        var text = HumlSerializer.Serialize(original, Opts);
        var back = HumlSerializer.Deserialize<Dictionary<string, object?>>(text, Opts);

        back.Should().BeEquivalentTo(original);
    }

    [Fact]
    public void Extension_data_captures_special_floats_as_doubles_and_re_emits_literals()
    {
        var poco = HumlSerializer.Deserialize<WithExtensionData>(
            "%HUML v0.2.0\nKnown: 1\nn: nan\np: +inf\nm: -inf\n", Opts);

        poco.Extra.Should().NotBeNull();
        poco.Extra!["n"].Should().BeOfType<double>().Which.Should().Be(double.NaN);
        poco.Extra["p"].Should().Be(double.PositiveInfinity);
        poco.Extra["m"].Should().Be(double.NegativeInfinity);

        HumlSerializer.Serialize(poco, Opts)
            .Should().Be("%HUML v0.2.0\nKnown: 1\nn: nan\np: +inf\nm: -inf\n");
    }

    [Fact]
    public void Typed_targets_are_unchanged()
    {
        HumlSerializer.Deserialize<double>("%HUML v0.2.0\nnan\n", Opts).Should().Be(double.NaN);
        HumlSerializer.Deserialize<float>("%HUML v0.2.0\n-inf\n", Opts).Should().Be(float.NegativeInfinity);
        HumlSerializer.Deserialize<double?>("%HUML v0.2.0\ninf\n", Opts).Should().Be(double.PositiveInfinity);

        var act = () => HumlSerializer.Deserialize<int>("%HUML v0.2.0\nnan\n", Opts);
        act.Should().Throw<Huml.Net.Exceptions.HumlDeserializeException>();
    }
}
