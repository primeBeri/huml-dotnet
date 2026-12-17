using AwesomeAssertions;
using Huml.Net.Exceptions;
using Huml.Net.Versioning;
using Xunit;

namespace Huml.Net.Tests.Exceptions;

public class HumlParseExceptionTests
{
    [Fact]
    public void Line_property_returns_constructor_value()
    {
        new HumlParseException("err", 5, 10).Line.Should().Be(5);
    }

    [Fact]
    public void Column_property_returns_constructor_value()
    {
        new HumlParseException("err", 5, 10).Column.Should().Be(10);
    }

    [Fact]
    public void Message_uses_the_same_location_format_as_HumlDeserializeException()
    {
        new HumlParseException("err", 5, 10).Message.Should().Be("[line 5, col 10] err");
    }

    [Fact]
    public void Parse_error_message_starts_with_line_and_column()
    {
        var act = () => HumlSerializer.Parse("a: 1\nb: [1, 2]", HumlOptions.LatestSupported);

        var ex = act.Should().Throw<HumlParseException>().Which;
        ex.Message.Should().StartWith($"[line {ex.Line}, col {ex.Column}] ");
    }

    [Fact]
    public void Message_contains_user_message()
    {
        new HumlParseException("err", 5, 10).Message.Should().Contain("err");
    }

    [Fact]
    public void Is_sealed_exception()
    {
        typeof(HumlParseException).IsSealed.Should().BeTrue();
        new HumlParseException("err", 1, 0).Should().BeAssignableTo<Exception>();
    }
}
