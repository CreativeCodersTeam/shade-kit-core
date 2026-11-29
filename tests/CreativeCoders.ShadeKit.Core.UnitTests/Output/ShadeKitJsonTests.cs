using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Init;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Output;

public class ShadeKitJsonTests
{
    [Fact]
    [Trait("Requirement", "NFR-4")]
    public void Serialize_AnyValue_UsesTwoSpaceIndentLfAndTrailingNewline()
    {
        // Arrange
        var value = new Outer("top", new Inner(42, ["a", "b"]));

        // Act
        var json = ShadeKitJson.Serialize(value);

        // Assert
        json.Should().NotContain("\r");
        json.Should().NotContain("\t");
        json.Should().StartWith("{");
        json.Should().EndWith("}\n").And.NotEndWith("\n\n");
        json.Should().Be(
            "{\n" +
            "  \"label\": \"top\",\n" +
            "  \"inner\": {\n" +
            "    \"number\": 42,\n" +
            "    \"items\": [\n" +
            "      \"a\",\n" +
            "      \"b\"\n" +
            "    ]\n" +
            "  }\n" +
            "}\n");
    }

    [Theory]
    [InlineData("a string")]
    [InlineData(7)]
    [InlineData(null)]
    public void Serialize_ScalarValue_EndsWithSingleNewline(object? value)
    {
        // Arrange — the scalar is given by the theory data

        // Act
        var json = ShadeKitJson.Serialize(value);

        // Assert
        json.Should().EndWith("\n").And.NotEndWith("\n\n").And.NotContain("\r");
    }

    [Fact]
    public void Serialize_NullProperty_WritesNull()
    {
        // Arrange
        var value = new WithNullable(null);

        // Act
        var json = ShadeKitJson.Serialize(value);

        // Assert
        json.Should().Be("{\n  \"optional\": null\n}\n");
    }

    [Fact]
    public void Serialize_DictionaryKeys_AreWrittenUnchanged()
    {
        // Arrange
        var value = new Dictionary<string, string> { ["GitHub.Com"] = "gh", ["Self-Hosted Git"] = "glab" };

        // Act
        var json = ShadeKitJson.Serialize(value);

        // Assert
        json.Should().Be("{\n  \"GitHub.Com\": \"gh\",\n  \"Self-Hosted Git\": \"glab\"\n}\n");
    }

    [Fact]
    public void Serialize_MultiWordEnum_WritesCamelCaseString()
    {
        // Arrange
        var value = new WithEnum(SampleKind.MultiWordValue);

        // Act
        var json = ShadeKitJson.Serialize(value);

        // Assert
        json.Should().Be("{\n  \"kind\": \"multiWordValue\"\n}\n");
    }

    [Theory]
    [InlineData("/Users/jürgen/my repo/.shadekit", "/Users/jürgen/my repo/.shadekit")]
    [InlineData("Cannot write 'AGENTS.md' <managed section>", "Cannot write 'AGENTS.md' <managed section>")]
    [InlineData("Größe & Maß + mehr", "Größe & Maß + mehr")]
    [InlineData("say \"hi\"", "say \\\"hi\\\"")]
    [InlineData("C:\\repo", "C:\\\\repo")]
    [InlineData("line1\nline2", "line1\\nline2")]
    [InlineData("tab\there", "tab\\there")]
    [InlineData("bell\u0007", "bell\\u0007")]
    [InlineData("del\u007F", "del\\u007F")]
    [InlineData("ls\u2028ps\u2029", "ls\\u2028ps\\u2029")]
    [InlineData("emoji \U0001F600", "emoji \\uD83D\\uDE00")]
    public void Serialize_Text_EscapesOnlyCharactersJsonRequiresEscaped(string text, string expectedJsonContent)
    {
        // Arrange — the text is given by the theory data

        // Act
        var json = ShadeKitJson.Serialize(text);

        // Assert
        json.Should().Be("\"" + expectedJsonContent + "\"\n");
    }

    [Fact]
    public void Serialize_UnpairedSurrogate_WritesReplacementCharacter()
    {
        // Arrange
        var text = "lone" + (char)0xD800 + "x";

        // Act
        var json = ShadeKitJson.Serialize(text);

        // Assert
        json.Should().Be("\"lone\\uFFFDx\"\n");
    }

    [Fact]
    public void ToOutputName_EveryEntryResult_EqualsJsonName()
    {
        // Arrange
        var values = Enum.GetValues<EntryResult>();

        // Act
        var names = values.Select(value => ShadeKitJson.ToOutputName(value)).ToArray();

        // Assert
        names.Should().Equal(values.Select(value => ShadeKitJson.Serialize(value).TrimEnd('\n').Trim('"')));
        names.Should().Equal("created", "skipped", "updated", "unchanged");
    }

    [Fact]
    public void ToOutputName_MultiWordEnum_ReturnsCamelCaseName()
    {
        // Arrange
        const SampleKind value = SampleKind.MultiWordValue;

        // Act
        var name = ShadeKitJson.ToOutputName(value);

        // Assert
        name.Should().Be("multiWordValue");
    }

    [Fact]
    public void ToOutputName_UndefinedValue_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        const SampleKind value = (SampleKind)42;

        // Act
        var act = () => ShadeKitJson.ToOutputName(value);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("value");
    }

    private sealed record Outer(string Label, Inner Inner);

    private sealed record Inner(int Number, IReadOnlyList<string> Items);

    private sealed record WithNullable(string? Optional);

    private sealed record WithEnum(SampleKind Kind);

    private enum SampleKind
    {
        None,
        MultiWordValue
    }
}
