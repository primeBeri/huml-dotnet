using AwesomeAssertions;
using Huml.Net.Exceptions;
using Huml.Net.Versioning;
using Xunit;

namespace Huml.Net.Tests.Serialization;

/// <summary>
/// Regression tests for TASK-041: a HUML float literal deserialised into an integer type throws
/// instead of being silently rounded (previously 1.5 and 2.5 both became 2, and -0.5 became a
/// byte 0). Whole-valued floats (1.0, 1e3, -0.0) are rejected too, matching System.Text.Json.
/// </summary>
public sealed class FloatIntoIntegerTests
{
    private static readonly HumlOptions Opts = HumlOptions.LatestSupported;

    private const string Hint = "Integer types need an integer literal, without a decimal point or exponent.";

    private sealed class Numbers
    {
        public int I { get; set; }
        public long L { get; set; }
        public short S { get; set; }
        public byte B { get; set; }
        public sbyte SB { get; set; }
        public uint UI { get; set; }
        public ulong UL { get; set; }
        public ushort US { get; set; }
        public int? MaybeI { get; set; }
        public float F { get; set; }
        public double D { get; set; }
        public decimal M { get; set; }
        public object? O { get; set; }
        public List<int> Items { get; set; } = new();
        public Dictionary<string, int> Map { get; set; } = new();
    }

    private sealed record Point(int X, int Y);

    private static T Read<T>(string body, HumlOptions? options = null) =>
        HumlSerializer.Deserialize<T>($"%HUML v0.2.0\n{body}\n", options ?? Opts);

    private static HumlDeserializeException Fail<T>(string body, HumlOptions? options = null)
    {
        var act = () => Read<T>(body, options);
        return act.Should().Throw<HumlDeserializeException>().Which;
    }

    // ── The bug: values that used to be rounded or wrapped ──────────────────

    [Theory]
    [InlineData("1.5")]   // was 2
    [InlineData("2.5")]   // was 2 (round half to even)
    [InlineData("1.9")]   // was 2
    [InlineData("-1.5")]  // was -2
    public void Fractional_float_into_int_throws_instead_of_rounding(string literal)
    {
        var ex = Fail<Numbers>($"I: {literal}");

        ex.Message.Should().Be($"[line 2, col 3] Key 'I': Cannot convert {literal} to 'Int32'. {Hint}");
        ex.Key.Should().Be("I");
    }

    [Fact]
    public void Negative_fraction_into_byte_throws_instead_of_becoming_zero()
    {
        Fail<Numbers>("B: -0.5").Message.Should().EndWith($"Cannot convert -0.5 to 'Byte'. {Hint}");
    }

    [Fact]
    public void Float_beyond_the_range_throws()
    {
        Fail<Numbers>("I: 1e20").Message.Should().EndWith($"Cannot convert 1e20 to 'Int32'. {Hint}");
    }

    // ── Policy: whole-valued floats are rejected too (System.Text.Json parity) ─

    // The message quotes the literal as written, so the decimal point or exponent the error is
    // about stays visible (RadKit rc.3 feedback: "2025.0" used to be shown as "2025").
    [Theory]
    [InlineData("1.0")]
    [InlineData("1e3")]
    [InlineData("1E+3")]
    [InlineData("-0.0")]
    [InlineData("8080.0")]
    [InlineData("2025.0")]
    [InlineData("1_000.0")]
    public void Whole_valued_float_into_int_throws(string literal)
    {
        Fail<Numbers>($"I: {literal}").Message.Should().EndWith($"Cannot convert {literal} to 'Int32'. {Hint}");
    }

    [Theory]
    [InlineData("L", "Int64")]
    [InlineData("S", "Int16")]
    [InlineData("B", "Byte")]
    [InlineData("SB", "SByte")]
    [InlineData("UI", "UInt32")]
    [InlineData("UL", "UInt64")]
    [InlineData("US", "UInt16")]
    [InlineData("MaybeI", "Int32")]
    public void Every_integer_type_rejects_a_float(string key, string typeName)
    {
        Fail<Numbers>($"{key}: 2.0").Message.Should().EndWith($"Cannot convert 2.0 to '{typeName}'. {Hint}");
    }

    // ── Every route into an integer slot follows the same rule ──────────────

    [Fact]
    public void List_element_rejects_a_float()
    {
        Fail<Numbers>("Items:: 1, 2.5, 3").Message.Should().Contain("Cannot convert 2.5 to 'Int32'.");
    }

    [Fact]
    public void Dictionary_value_rejects_a_float()
    {
        Fail<Numbers>("Map::\n  a: 1\n  b: 2.5").Message.Should().Contain("Cannot convert 2.5 to 'Int32'.");
    }

    [Fact]
    public void Constructor_parameter_rejects_a_float()
    {
        Fail<Point>("X: 1\nY: 2.5").Message.Should().Contain("Cannot convert 2.5 to 'Int32'.");
    }

    [Fact]
    public void Root_scalar_rejects_a_float()
    {
        var act = () => HumlSerializer.Deserialize<int>("%HUML v0.2.0\n1.5\n", Opts);

        act.Should().Throw<HumlDeserializeException>()
            .Which.Message.Should().Be($"Cannot convert 1.5 to 'Int32'. {Hint}");
    }

    [Fact]
    public void Source_generated_path_rejects_a_float()
    {
        var options = new HumlOptions { TypeInfoResolver = SGTestContext.Default };
        var act = () => HumlSerializer.Deserialize<SGDto>("%HUML v0.2.0\nName: \"A\"\nAge: 1.5\n", options);

        act.Should().Throw<HumlDeserializeException>()
            .Which.Message.Should().EndWith($"Cannot convert 1.5 to 'Int32'. {Hint}");
    }

    // ── Unchanged behaviour ─────────────────────────────────────────────────

    [Fact]
    public void Integer_literals_still_read_into_integer_types()
    {
        var n = Read<Numbers>("I: 42\nB: 255\nUL: 0xFF\nItems:: 1, 2\nMap::\n  a: 3");

        n.I.Should().Be(42);
        n.B.Should().Be(255);
        n.UL.Should().Be(255UL);
        n.Items.Should().Equal(1, 2);
        n.Map["a"].Should().Be(3);
    }

    [Fact]
    public void Floats_still_read_into_float_double_decimal_and_object()
    {
        var n = Read<Numbers>("F: 1.5\nD: 2.5\nM: 1.25\nO: 1.5");

        n.F.Should().Be(1.5f);
        n.D.Should().Be(2.5);
        n.M.Should().Be(1.25m);
        n.O.Should().Be(1.5);
    }

    [Theory]
    [InlineData("1.5")]
    [InlineData("1.0")]
    [InlineData("1e3")]
    public void Quoted_floats_were_already_rejected_with_reading_from_string(string literal)
    {
        // Parity check: the quoted path has always rejected these; the unquoted path now agrees.
        var options = new HumlOptions { NumberHandling = HumlNumberHandling.AllowReadingFromString };

        Fail<Numbers>($"I: \"{literal}\"", options).Message
            .Should().EndWith($"Cannot convert \"{literal}\" to 'Int32'.");
    }
}
