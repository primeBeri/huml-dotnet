using AwesomeAssertions;
using Huml.Net.Exceptions;
using Huml.Net.Versioning;
using Xunit;

namespace Huml.Net.Tests.Serialization;

/// <summary>
/// Regression tests for GitHub issue #56 (TASK-037): date and time types read hand-written
/// ISO 8601 values, not only the exact round-trip format the serialiser writes. Reading stays
/// culture-invariant: locale forms remain rejected. Writing is unchanged.
/// </summary>
public sealed class DateTimeLenientReadTests
{
    private static readonly HumlOptions Opts = HumlOptions.LatestSupported;

    private sealed class WithDto
    {
        public DateTimeOffset At { get; set; }
    }

    private sealed class WithDt
    {
        public DateTime At { get; set; }
    }

    private sealed class WithSpan
    {
        public TimeSpan Span { get; set; }
    }

    private static T Read<T>(string key, string raw) =>
        HumlSerializer.Deserialize<T>($"%HUML v0.2.0\n{key}: \"{raw}\"\n", Opts);

    [Theory]
    [InlineData("2026-12-10T10:00:00Z", 0)]
    [InlineData("2026-12-10T10:00:00+00:00", 0)]
    [InlineData("2026-12-10T11:00:00+01:00", 1)]
    [InlineData("2026-12-10T05:00:00-05:00", -5)]
    [InlineData("2026-12-10T10:00Z", 0)]
    [InlineData("2026-12-10T10:00:00.5Z", 0)]
    [InlineData("2026-12-10T10:00:00.123+00:00", 0)]
    [InlineData("2026-12-10T10:00:00.0000000+00:00", 0)]
    public void DateTimeOffset_reads_hand_written_iso_8601(string raw, int offsetHours)
    {
        var value = Read<WithDto>("At", raw).At;

        value.Offset.Should().Be(TimeSpan.FromHours(offsetHours));
        value.UtcDateTime.Date.Should().Be(new DateTime(2026, 12, 10));
        value.UtcDateTime.Hour.Should().Be(10);
    }

    [Fact]
    public void DateTimeOffset_without_offset_is_rejected()
    {
        // A DateTimeOffset needs an offset; reading one without would silently pick the
        // machine's local offset, making the result depend on where the code runs.
        var act = () => Read<WithDto>("At", "2026-12-10T10:00:00");
        act.Should().Throw<HumlDeserializeException>();
    }

    [Theory]
    [InlineData("2026-12-10T10:00:00Z", DateTimeKind.Utc)]
    [InlineData("2026-12-10T10:00:00.25Z", DateTimeKind.Utc)]
    [InlineData("2026-12-10T10:00:00", DateTimeKind.Unspecified)]
    [InlineData("2026-12-10T10:00", DateTimeKind.Unspecified)]
    public void DateTime_reads_hand_written_iso_8601_and_keeps_kind(string raw, DateTimeKind kind)
    {
        var value = Read<WithDt>("At", raw).At;

        value.Kind.Should().Be(kind);
        value.Date.Should().Be(new DateTime(2026, 12, 10));
        value.Hour.Should().Be(10);
    }

    [Fact]
    public void DateTime_with_offset_converts_to_local_like_round_trip_kind()
    {
        var expected = DateTime.Parse("2026-12-10T10:00:00+01:00", System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.RoundtripKind);

        Read<WithDt>("At", "2026-12-10T10:00:00+01:00").At.Should().Be(expected);
    }

    [Fact]
    public void Date_only_string_reads_into_DateTime_as_midnight()
    {
        var value = Read<WithDt>("At", "2026-12-10").At;

        value.Should().Be(new DateTime(2026, 12, 10));
        value.Kind.Should().Be(DateTimeKind.Unspecified);
    }

    [Theory]
    [InlineData("10/12/2026")]
    [InlineData("12/10/2026 10:00")]
    [InlineData("10 December 2026")]
    [InlineData("not a date")]
    public void Locale_and_free_text_forms_are_rejected_with_accepted_forms_listed(string raw)
    {
        var act = () => Read<WithDto>("At", raw);

        act.Should().Throw<HumlDeserializeException>()
            .WithMessage("*ISO 8601*")
            .WithMessage("*'At'*");
    }

    [Theory]
    [InlineData("1.02:03:04", 1, 2, 3, 4, 0)]
    [InlineData("02:03:04", 0, 2, 3, 4, 0)]
    [InlineData("00:00:01.5", 0, 0, 0, 1, 500)]
    [InlineData("1:02:03:04.250", 1, 2, 3, 4, 250)]
    [InlineData("-00:30:00", 0, 0, -30, 0, 0)]
    public void TimeSpan_reads_constant_and_general_forms(string raw, int d, int h, int m, int s, int ms)
    {
        Read<WithSpan>("Span", raw).Span.Should().Be(new TimeSpan(d, h, m, s, ms));
    }

    [Fact]
    public void Serialised_output_still_uses_round_trip_formats()
    {
        var dto = new WithDto { At = new DateTimeOffset(2026, 12, 10, 10, 0, 0, TimeSpan.FromHours(1)) };
        HumlSerializer.Serialize(dto, Opts).Should().Contain("At: \"2026-12-10T10:00:00.0000000+01:00\"");

        var span = new WithSpan { Span = new TimeSpan(1, 2, 3, 4) };
        HumlSerializer.Serialize(span, Opts).Should().Contain("Span: \"1.02:03:04\"");
    }

#if NET6_0_OR_GREATER
    private sealed class WithTimeOnly
    {
        public TimeOnly At { get; set; }
    }

    private sealed class WithDateOnly
    {
        public DateOnly Day { get; set; }
    }

    [Theory]
    [InlineData("10:00", 10, 0, 0, 0)]
    [InlineData("10:00:30", 10, 0, 30, 0)]
    [InlineData("10:00:30.5", 10, 0, 30, 500)]
    [InlineData("23:59:59.9999999", 23, 59, 59, 999)]
    public void TimeOnly_reads_with_and_without_seconds_and_fraction(string raw, int h, int m, int s, int ms)
    {
        var value = Read<WithTimeOnly>("At", raw).At;

        value.Hour.Should().Be(h);
        value.Minute.Should().Be(m);
        value.Second.Should().Be(s);
        value.Millisecond.Should().Be(ms);
    }

    [Fact]
    public void TimeOnly_rejects_twelve_hour_clock()
    {
        var act = () => Read<WithTimeOnly>("At", "10:00 PM");
        act.Should().Throw<HumlDeserializeException>().WithMessage("*HH:mm*");
    }

    [Fact]
    public void DateOnly_still_reads_iso_date()
    {
        Read<WithDateOnly>("Day", "2026-12-10").Day.Should().Be(new DateOnly(2026, 12, 10));
    }
#endif
}
