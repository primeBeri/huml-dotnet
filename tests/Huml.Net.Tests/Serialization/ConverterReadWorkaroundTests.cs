using AwesomeAssertions;
using Huml.Net.Parser;
using Huml.Net.Serialization;
using Huml.Net.Versioning;
using Xunit;

namespace Huml.Net.Tests.Serialization;

/// <summary>
/// Pins the interim answers given on GitHub issue #59 (TASK-039) until a converter read context
/// exists: with today's API a converter can (1) map an invalid value to "unset" for a
/// <c>T?</c> property by registering a converter for <c>T?</c> itself, which wins over the
/// automatic Nullable&lt;T&gt; unwrap, and (2) learn its target type and the options by being
/// created through a <see cref="HumlConverterFactory"/>.
/// </summary>
public sealed class ConverterReadWorkaroundTests
{
    public enum Highlight { None, Red, Green }

    public sealed class Badges
    {
        public Highlight Required { get; set; }
        public Highlight? Optional { get; set; }
    }

    /// <summary>Strict converter for the non-nullable member: unknown names fall back to None.</summary>
    private sealed class LenientHighlightConverter : HumlConverter<Highlight>
    {
        public override Highlight Read(HumlNode node) =>
            node is HumlScalar { Value: string s } && Enum.TryParse<Highlight>(s, out var h) ? h : Highlight.None;

        public override void Write(HumlWriterContext context, Highlight value) => context.AppendRaw($"\"{value}\"");
    }

    /// <summary>Converter registered for Highlight? itself: unknown names become null ("unset").</summary>
    private sealed class LenientNullableHighlightConverter : HumlConverter<Highlight?>
    {
        public override Highlight? Read(HumlNode node) =>
            node is HumlScalar { Value: string s } && Enum.TryParse<Highlight>(s, out var h) ? h : null;

        public override void Write(HumlWriterContext context, Highlight? value) => context.AppendRaw($"\"{value}\"");
    }

    [Fact]
    public void Converter_registered_for_nullable_type_can_map_invalid_value_to_null()
    {
        var options = new HumlOptions
        {
            Converters = new List<HumlConverter> { new LenientHighlightConverter(), new LenientNullableHighlightConverter() },
        };

        var result = HumlSerializer.Deserialize<Badges>(
            "%HUML v0.2.0\nRequired: \"Typo\"\nOptional: \"Typo\"\n", options);

        result.Required.Should().Be(Highlight.None, "the T converter can only return a member");
        result.Optional.Should().BeNull("the T? converter takes precedence and can say 'no value'");
    }

    [Fact]
    public void Nullable_converter_still_reads_valid_values()
    {
        var options = new HumlOptions
        {
            Converters = new List<HumlConverter> { new LenientHighlightConverter(), new LenientNullableHighlightConverter() },
        };

        HumlSerializer.Deserialize<Badges>("%HUML v0.2.0\nOptional: \"Green\"\n", options)
            .Optional.Should().Be(Highlight.Green);
    }

    /// <summary>Factory: CreateConverter receives the target type and the options.</summary>
    private sealed class ContextCapturingFactory : HumlConverterFactory
    {
        public static readonly List<(Type Type, bool HasPolicy)> Seen = new();

        public override bool CanConvert(Type typeToConvert) =>
            typeToConvert == typeof(Highlight) || typeToConvert == typeof(Highlight?);

        public override HumlConverter? CreateConverter(Type typeToConvert, HumlOptions options)
        {
            lock (Seen) Seen.Add((typeToConvert, options.PropertyNamingPolicy is not null));
            return typeToConvert == typeof(Highlight?)
                ? new LenientNullableHighlightConverter()
                : new LenientHighlightConverter();
        }
    }

    [Fact]
    public void Factory_created_converter_learns_target_type_and_options()
    {
        var options = new HumlOptions
        {
            PropertyNamingPolicy = HumlNamingPolicy.CamelCase,
            Converters = new List<HumlConverter> { new ContextCapturingFactory() },
        };

        var result = HumlSerializer.Deserialize<Badges>(
            "%HUML v0.2.0\nrequired: \"Red\"\noptional: \"Typo\"\n", options);

        result.Required.Should().Be(Highlight.Red);
        result.Optional.Should().BeNull();
        lock (ContextCapturingFactory.Seen)
        {
            ContextCapturingFactory.Seen.Should().Contain((typeof(Highlight), true))
                .And.Contain((typeof(Highlight?), true));
        }
    }
}
