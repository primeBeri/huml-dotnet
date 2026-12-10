using AwesomeAssertions;
using Huml.Net.Versioning;
using Xunit;

namespace Huml.Net.Tests.Serialization;

/// <summary>
/// The fixes for GitHub issues #54–#57 live in shared scalar coercion; these tests pin that the
/// source-generated resolver path reads and writes the same values as the reflection path.
/// </summary>
public sealed class ScalarSourceGenParityTests
{
    private static readonly HumlOptions SGOptions = new() { TypeInfoResolver = SGScalarContext.Default };
    private static readonly HumlOptions ReflectionOptions = HumlOptions.LatestSupported;

    private const string HandWritten =
        "%HUML v0.2.0\n" +
        "Id: \"6f9619ff-8b86-d011-b42d-00cf4fc964ff\"\n" +
        "Link: \"https://example.com/x\"\n" +
        "Ver: \"1.2.3\"\n" +
        "Big: 18446744073709551615\n" +
        "At: \"2026-12-10T10:00:00Z\"\n" +
        "Any: nan\n";

    [Fact]
    public void Source_generated_context_is_in_use()
    {
        SGScalarContext.Default.GetTypeInfo(typeof(SGScalarDto), SGOptions)?.Properties.Should().NotBeNull();
    }

    [Fact]
    public void Hand_written_document_reads_identically_on_both_paths()
    {
        var viaSg = HumlSerializer.Deserialize<SGScalarDto>(HandWritten, SGOptions);
        var viaReflection = HumlSerializer.Deserialize<SGScalarDto>(HandWritten, ReflectionOptions);

        viaSg.Id.Should().Be(Guid.Parse("6f9619ff-8b86-d011-b42d-00cf4fc964ff"));
        viaSg.Link.Should().Be(new Uri("https://example.com/x"));
        viaSg.Ver.Should().Be(new Version(1, 2, 3));
        viaSg.Big.Should().Be(ulong.MaxValue);
        viaSg.At.Should().Be(new DateTimeOffset(2026, 12, 10, 10, 0, 0, TimeSpan.Zero));
        viaSg.Any.Should().BeOfType<double>().Which.Should().Be(double.NaN);

        viaReflection.Should().BeEquivalentTo(viaSg);
    }

    [Fact]
    public void Empty_source_generated_root_writes_empty_signifier_and_round_trips()
    {
        SGScalarContext.Default.GetTypeInfo(typeof(SGEmptyDto), SGOptions)?.Properties.Should().NotBeNull();

        var text = HumlSerializer.Serialize(new SGEmptyDto(), SGOptions);

        text.Should().Be("%HUML v0.2.0\n{}\n").And.Be(HumlSerializer.Serialize(new SGEmptyDto(), ReflectionOptions));
        HumlSerializer.Deserialize<SGEmptyDto>(text, SGOptions).Should().NotBeNull();
    }

    [Fact]
    public void Both_paths_write_the_same_document()
    {
        var dto = HumlSerializer.Deserialize<SGScalarDto>(HandWritten, ReflectionOptions);

        HumlSerializer.Serialize(dto, SGOptions).Should().Be(HumlSerializer.Serialize(dto, ReflectionOptions));
    }
}
