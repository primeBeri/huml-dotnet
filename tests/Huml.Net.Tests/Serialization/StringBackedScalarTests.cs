using AwesomeAssertions;
using Huml.Net.Exceptions;
using Huml.Net.Versioning;
using Xunit;

namespace Huml.Net.Tests.Serialization;

/// <summary>
/// Regression tests for GitHub issue #57 (TASK-006, G3 finding M8): <see cref="Guid"/>,
/// <see cref="Uri"/> and <see cref="Version"/> are written as quoted strings and read back from
/// string scalars without a custom converter.
/// </summary>
public sealed class StringBackedScalarTests
{
    private static readonly HumlOptions Opts = HumlOptions.LatestSupported;
    private static readonly Guid SampleGuid = Guid.Parse("6f9619ff-8b86-d011-b42d-00cf4fc964ff");

    private sealed class Ids
    {
        public Guid Id { get; set; }
        public Guid? MaybeId { get; set; }
        public Uri? Link { get; set; }
        public Version? Ver { get; set; }
        public List<Guid> Many { get; set; } = new();
        public Dictionary<string, Uri> Links { get; set; } = new();
    }

    [Fact]
    public void Guid_property_reads_from_string()
    {
        var dto = HumlSerializer.Deserialize<Ids>(
            "%HUML v0.2.0\nId: \"6f9619ff-8b86-d011-b42d-00cf4fc964ff\"\n", Opts);

        dto.Id.Should().Be(SampleGuid);
    }

    [Theory]
    [InlineData("6F9619FF-8B86-D011-B42D-00CF4FC964FF")]
    [InlineData("{6f9619ff-8b86-d011-b42d-00cf4fc964ff}")]
    [InlineData("6f9619ff8b86d011b42d00cf4fc964ff")]
    public void Guid_reads_common_string_forms(string raw)
    {
        HumlSerializer.Deserialize<Ids>($"%HUML v0.2.0\nId: \"{raw}\"\n", Opts).Id.Should().Be(SampleGuid);
    }

    [Theory]
    [InlineData("https://example.com/a?b=c#d", UriKind.Absolute)]
    [InlineData("relative/path.huml", UriKind.Relative)]
    [InlineData("../up/one", UriKind.Relative)]
    public void Uri_property_reads_absolute_and_relative(string raw, UriKind kind)
    {
        var dto = HumlSerializer.Deserialize<Ids>($"%HUML v0.2.0\nLink: \"{raw}\"\n", Opts);

        dto.Link.Should().NotBeNull();
        dto.Link!.IsAbsoluteUri.Should().Be(kind == UriKind.Absolute);
        dto.Link.OriginalString.Should().Be(raw);
    }

    [Theory]
    [InlineData("1.2")]
    [InlineData("1.2.3")]
    [InlineData("1.2.3.4")]
    public void Version_property_reads_from_string(string raw)
    {
        HumlSerializer.Deserialize<Ids>($"%HUML v0.2.0\nVer: \"{raw}\"\n", Opts)
            .Ver.Should().Be(Version.Parse(raw));
    }

    [Fact]
    public void All_three_types_round_trip_including_nullable_collections_and_dictionary_values()
    {
        var original = new Ids
        {
            Id = SampleGuid,
            MaybeId = Guid.Empty,
            Link = new Uri("https://example.com/x"),
            Ver = new Version(2, 0, 1),
            Many = { SampleGuid, Guid.Empty },
            Links = { ["home"] = new Uri("https://example.com/"), ["rel"] = new Uri("docs/a", UriKind.Relative) },
        };

        var text = HumlSerializer.Serialize(original, Opts);
        var back = HumlSerializer.Deserialize<Ids>(text, Opts);

        text.Should().Contain("Id: \"6f9619ff-8b86-d011-b42d-00cf4fc964ff\"");
        text.Should().Contain("Link: \"https://example.com/x\"");
        text.Should().Contain("Ver: \"2.0.1\"");
        back.Should().BeEquivalentTo(original);
    }

    [Fact]
    public void Null_values_round_trip()
    {
        var back = HumlSerializer.Deserialize<Ids>(
            HumlSerializer.Serialize(new Ids { Id = SampleGuid }, Opts), Opts);

        back.MaybeId.Should().BeNull();
        back.Link.Should().BeNull();
        back.Ver.Should().BeNull();
    }

    [Fact]
    public void Root_values_round_trip()
    {
        HumlSerializer.Deserialize<Guid>(HumlSerializer.Serialize(SampleGuid, Opts), Opts).Should().Be(SampleGuid);
        HumlSerializer.Deserialize<Version>(HumlSerializer.Serialize(new Version(3, 1), Opts), Opts)
            .Should().Be(new Version(3, 1));
    }

    [Theory]
    [InlineData("Id", "not-a-guid", "Guid")]
    [InlineData("MaybeId", "1234", "Guid")]
    [InlineData("Ver", "one.two", "Version")]
    [InlineData("Ver", "1", "Version")]
    [InlineData("Link", "http://", "Uri")]
    public void Malformed_value_throws_deserialize_exception_naming_type_and_key(string key, string raw, string typeName)
    {
        var act = () => HumlSerializer.Deserialize<Ids>($"%HUML v0.2.0\n{key}: \"{raw}\"\n", Opts);

        // Quoted type name and the value itself: before issue #63 the Guid? row only matched
        // because the BCL text ("Unrecognized Guid format.") contained "Guid" while the message
        // itself said 'Nullable`1'.
        act.Should().Throw<HumlDeserializeException>()
            .WithMessage($"*'{typeName}'*")
            .WithMessage($"*\"{raw}\"*")
            .WithMessage($"*'{key}'*");
    }

    [Fact]
    public void Non_string_scalar_into_guid_throws_deserialize_exception()
    {
        var act = () => HumlSerializer.Deserialize<Ids>("%HUML v0.2.0\nId: 42\n", Opts);
        act.Should().Throw<HumlDeserializeException>();
    }
}
