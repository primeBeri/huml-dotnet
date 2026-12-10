using AwesomeAssertions;
using Huml.Net.Parser;
using Huml.Net.Serialization;
using Huml.Net.Versioning;
using Xunit;

namespace Huml.Net.Tests.Serialization;

/// <summary>
/// Regression tests for GitHub issue #53 (TASK-034): serialising an empty object, dictionary or
/// list at the document root must write the HUML v0.2 empty signifier (<c>{}</c> / <c>[]</c>)
/// rather than a header-only document, which the parser rejects as an empty document.
/// </summary>
public sealed class RootEmptyRoundTripTests
{
    private static readonly HumlOptions Opts = HumlOptions.LatestSupported;

    private sealed class NoMembers { }

    private sealed class AllOmitted
    {
        [HumlProperty(OmitIfDefault = true)]
        public int Count { get; set; }

        [HumlProperty(OmitIfDefault = true)]
        public string? Name { get; set; }
    }

    [HumlConverter(typeof(EmptyMarkerConverter))]
    private sealed class EmptyMarker { }

    private sealed class EmptyMarkerConverter : HumlConverter<EmptyMarker>
    {
        public override EmptyMarker Read(HumlNode node) => new();
        public override void Write(HumlWriterContext context, EmptyMarker value) => context.AppendRaw("\"marker\"");
    }

    [Fact]
    public void Empty_dictionary_root_serialises_as_empty_dict_and_round_trips()
    {
        var text = HumlSerializer.Serialize(new Dictionary<string, object?>(), Opts);

        text.Should().Be("%HUML v0.2.0\n{}\n");
        HumlSerializer.Deserialize<Dictionary<string, object?>>(text, Opts).Should().BeEmpty();
    }

    [Fact]
    public void Empty_list_root_serialises_as_empty_list_and_round_trips()
    {
        var text = HumlSerializer.Serialize(new List<object?>(), Opts);

        text.Should().Be("%HUML v0.2.0\n[]\n");
        HumlSerializer.Deserialize<List<object?>>(text, Opts).Should().BeEmpty();
    }

    [Fact]
    public void Empty_array_root_serialises_as_empty_list_and_round_trips()
    {
        var text = HumlSerializer.Serialize(Array.Empty<int>(), Opts);

        text.Should().Be("%HUML v0.2.0\n[]\n");
        HumlSerializer.Deserialize<int[]>(text, Opts).Should().BeEmpty();
    }

    [Fact]
    public void Poco_without_members_serialises_as_empty_dict_and_round_trips()
    {
        var text = HumlSerializer.Serialize(new NoMembers(), Opts);

        text.Should().Be("%HUML v0.2.0\n{}\n");
        HumlSerializer.Deserialize<NoMembers>(text, Opts).Should().NotBeNull();
    }

    [Fact]
    public void Poco_with_every_member_omitted_serialises_as_empty_dict_and_round_trips()
    {
        var text = HumlSerializer.Serialize(new AllOmitted(), Opts);

        text.Should().Be("%HUML v0.2.0\n{}\n");
        var back = HumlSerializer.Deserialize<AllOmitted>(text, Opts);
        back.Count.Should().Be(0);
        back.Name.Should().BeNull();
    }

    [Fact]
    public void Untyped_serialise_overload_also_writes_empty_signifier()
    {
        HumlSerializer.Serialize((object)new Dictionary<string, int>(), typeof(object), Opts)
            .Should().Be("%HUML v0.2.0\n{}\n");
        HumlSerializer.Serialize((object)new List<string>(), typeof(object), Opts)
            .Should().Be("%HUML v0.2.0\n[]\n");
    }

    [Fact]
    public void Root_value_written_by_a_converter_is_not_altered()
    {
        HumlSerializer.Serialize(new EmptyMarker(), Opts).Should().Be("%HUML v0.2.0\n\"marker\"");
    }

    [Fact]
    public void Non_empty_roots_are_unchanged()
    {
        HumlSerializer.Serialize(new Dictionary<string, int> { ["a"] = 1 }, Opts)
            .Should().Be("%HUML v0.2.0\na: 1\n");
        HumlSerializer.Serialize(new List<int> { 1 }, Opts)
            .Should().Be("%HUML v0.2.0\n- 1\n");
    }
}
