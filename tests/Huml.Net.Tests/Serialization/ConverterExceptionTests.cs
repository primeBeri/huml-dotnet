using AwesomeAssertions;
using Huml.Net.Exceptions;
using Huml.Net.Parser;
using Huml.Net.Serialization;
using Huml.Net.Versioning;
using Xunit;

namespace Huml.Net.Tests.Serialization;

/// <summary>
/// An exception thrown inside a custom converter's <c>Read</c> is reported like any other
/// deserialisation error: a <see cref="HumlDeserializeException"/> with key, line and column, and
/// the converter's exception as <see cref="Exception.InnerException"/> (RadKit rc.3 feedback, TASK-043).
/// </summary>
public sealed class ConverterExceptionTests
{
    // ── Helper types ──────────────────────────────────────────────────────────

    public readonly record struct Label(string Text);

    /// <summary>Throws whatever exception the test assigns, so one converter covers every case.</summary>
    private sealed class ThrowingLabelConverter : HumlConverter<Label>
    {
        [ThreadStatic] internal static Exception? ToThrow;

        public override Label Read(HumlNode node) =>
            throw (ToThrow ?? new InvalidOperationException("bad label"));

        public override void Write(HumlWriterContext context, Label value) =>
            context.AppendRaw("\"x\"");
    }

    private sealed class GenericThrowingConverter<TTag> : HumlConverter<Label>
    {
        public override Label Read(HumlNode node) =>
            throw new FormatException($"bad {typeof(TTag).Name}");

        public override void Write(HumlWriterContext context, Label value) =>
            context.AppendRaw("\"x\"");
    }

    private sealed class PropertyConverterDto
    {
        public string? Name { get; set; }

        [HumlConverter(typeof(ThrowingLabelConverter))]
        public Label Label { get; set; }
    }

    private sealed class PlainDto
    {
        public string? Name { get; set; }
        public Label Label { get; set; }
        public Label? MaybeLabel { get; set; }
        public List<Label> Labels { get; set; } = [];
    }

    private static HumlOptions OptionsWith(HumlConverter converter) =>
        new() { Converters = new List<HumlConverter> { converter } };

    private static HumlDeserializeException Fail<T>(string huml, HumlOptions? options = null, Exception? toThrow = null)
    {
        ThrowingLabelConverter.ToThrow = toThrow;
        try
        {
            var act = () => HumlSerializer.Deserialize<T>(huml, options);
            return act.Should().Throw<HumlDeserializeException>().Which;
        }
        finally
        {
            ThrowingLabelConverter.ToThrow = null;
        }
    }

    // ── Every converter route is wrapped ──────────────────────────────────────

    [Fact]
    public void Property_level_converter_exception_gets_key_and_position()
    {
        var original = new InvalidOperationException("bad label");

        var ex = Fail<PropertyConverterDto>("Name: \"a\"\nLabel: \"oops\"", toThrow: original);

        ex.Message.Should().Be(
            "[line 2, col 7] Key 'Label': Converter 'ThrowingLabelConverter' threw InvalidOperationException: bad label");
        ex.Key.Should().Be("Label");
        ex.Line.Should().Be(2);
        ex.Column.Should().Be(7);
        ex.InnerException.Should().BeSameAs(original);
    }

    [Fact]
    public void Options_registered_converter_exception_gets_key_and_position()
    {
        var ex = Fail<PlainDto>("Label: \"oops\"", OptionsWith(new ThrowingLabelConverter()));

        ex.Message.Should().Be(
            "[line 1, col 7] Key 'Label': Converter 'ThrowingLabelConverter' threw InvalidOperationException: bad label");
        ex.InnerException.Should().BeOfType<InvalidOperationException>();
    }

    [Fact]
    public void Nullable_property_names_the_users_converter_not_the_internal_adapter()
    {
        var ex = Fail<PlainDto>("MaybeLabel: \"oops\"", OptionsWith(new ThrowingLabelConverter()));

        ex.Message.Should().Be(
            "[line 1, col 12] Key 'MaybeLabel': Converter 'ThrowingLabelConverter' threw InvalidOperationException: bad label");
    }

    [Fact]
    public void List_element_converter_exception_is_wrapped_with_its_position()
    {
        var ex = Fail<PlainDto>("Labels:: \"a\", \"b\"", OptionsWith(new ThrowingLabelConverter()));

        // A list element has no key of its own; the position is on the exception.
        ex.Key.Should().BeNull();
        ex.Line.Should().Be(1);
        ex.Column.Should().Be(9);
        ex.Message.Should().Be("Converter 'ThrowingLabelConverter' threw InvalidOperationException: bad label");
        ex.InnerException.Should().BeOfType<InvalidOperationException>();
    }

    [Fact]
    public void Generic_converter_is_named_without_its_arity_suffix()
    {
        var ex = Fail<PlainDto>("Label: \"oops\"", OptionsWith(new GenericThrowingConverter<Guid>()));

        ex.Message.Should().EndWith("Converter 'GenericThrowingConverter' threw FormatException: bad Guid");
    }

    // ── What passes through ───────────────────────────────────────────────────

    [Fact]
    public void Converter_HumlDeserializeException_without_position_gets_one()
    {
        var original = new HumlDeserializeException("Expected a quoted label.");

        var ex = Fail<PlainDto>("Label: 5", OptionsWith(new ThrowingLabelConverter()), original);

        ex.Message.Should().Be("[line 1, col 7] Key 'Label': Expected a quoted label.");
        ex.Key.Should().Be("Label");
        ex.InnerException.Should().BeSameAs(original);
    }

    [Fact]
    public void Converter_HumlDeserializeException_with_position_passes_through_unchanged()
    {
        var original = new HumlDeserializeException("inner problem", "Nested", 9, 4);

        var ex = Fail<PlainDto>("Label: 5", OptionsWith(new ThrowingLabelConverter()), original);

        ex.Should().BeSameAs(original);
    }

    [Fact]
    public void OperationCanceledException_is_not_wrapped()
    {
        ThrowingLabelConverter.ToThrow = new OperationCanceledException();
        try
        {
            var act = () => HumlSerializer.Deserialize<PlainDto>("Label: 5", OptionsWith(new ThrowingLabelConverter()));
            act.Should().Throw<OperationCanceledException>();
        }
        finally
        {
            ThrowingLabelConverter.ToThrow = null;
        }
    }

    [Fact]
    public void Converter_that_succeeds_is_unaffected()
    {
        var dto = HumlSerializer.Deserialize<PlainDto>("Name: \"a\"");

        dto.Name.Should().Be("a");
    }
}
