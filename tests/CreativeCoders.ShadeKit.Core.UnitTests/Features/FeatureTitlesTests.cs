using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Features;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Features;

public class FeatureTitlesTests
{
    private const string GrinningFace = "\U0001F600";

    public static TheoryData<string, string> TextTitleCases => new TheoryData<string, string>
    {
        { "Export customers as CSV\nwith all fields", "Export customers as CSV" },
        { "\n   \n## Notes  \nmore text", "Notes" },
        { "\r\n\r\n  # Title with CRLF\r\nbody", "Title with CRLF" },
        { "\t plain line \t", "plain line" },
        { "#NoSpace", "NoSpace" },
        { "Title with CR\rbody", "Title with CR" },
        { "###   Deep heading", "Deep heading" },
        { new string('a', 150) + "\nsecond", new string('a', FeatureTitles.MaxLength) }
    };

    public static TheoryData<string, string, string> FileFallbackCases => new TheoryData<string, string, string>
    {
        { "\n## Notes\ntext\n", "req.md", "Notes" },
        { "intro line\n## Notes\n", "req.md", "intro line" },
        { "#NoSpace heading\n", "req.md", "NoSpace heading" },
        { "intro\n  # Indented heading\n", "req.md", "intro" },
        { "\uFEFF\n\n", "bom-only.md", "bom-only" },
        { "\n\n   \n\t\n", "docs/my-request.md", "my-request" },
        { "\r\n\r\n", "notes.txt", "notes" },
        { "", "/abs/path/empty.md", "empty" },
        { "", "no-extension", "no-extension" }
    };

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-14")]
    [MemberData(nameof(TextTitleCases))]
    public void FromText_Text_ReturnsFirstNonEmptyLineWithoutHashesAndLimited(string text, string expected)
    {
        // Act
        var result = FeatureTitles.FromText(text);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:AC-3")]
    [MemberData(nameof(FileFallbackCases))]
    public void FromFile_NoLevelOneHeading_FallsBackToFirstLineThenFileName(string content, string fileName,
        string expected)
    {
        // Act
        var result = FeatureTitles.FromFile(content, fileName);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("intro\n## Sub\n# Login with SSO\nbody", "Login with SSO")]
    [InlineData("# Login with SSO\r\n\r\nbody", "Login with SSO")]
    [InlineData("#  Login with SSO  \n", "Login with SSO")]
    [InlineData("﻿# Login with SSO\n", "Login with SSO")]
    public void FromFile_LevelOneHeading_ReturnsHeadingText(string content, string expected)
    {
        // Act
        var result = FeatureTitles.FromFile(content, "req.md");

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void FromFile_LongHeading_LimitsTitle()
    {
        // Arrange
        var content = "# " + new string('b', 120) + "\n";

        // Act
        var result = FeatureTitles.FromFile(content, "req.md");

        // Assert
        result.Should().Be(new string('b', FeatureTitles.MaxLength));
    }

    [Theory]
    [InlineData("")]
    [InlineData("\n \r\n\t")]
    public void FromText_NoNonEmptyLine_ReturnsEmptyString(string text)
    {
        // Act
        var result = FeatureTitles.FromText(text);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void Limit_AtMostMaxLength_ReturnsTitleUnchanged()
    {
        // Arrange
        var title = new string('a', FeatureTitles.MaxLength);

        // Act
        var result = FeatureTitles.Limit(title);

        // Assert
        result.Should().Be(title);
    }

    [Fact]
    public void Limit_LongerThanMaxLength_CutsToMaxLength()
    {
        // Arrange
        var title = new string('a', FeatureTitles.MaxLength + 1);

        // Act
        var result = FeatureTitles.Limit(title);

        // Assert
        result.Should().Be(new string('a', FeatureTitles.MaxLength));
    }

    [Fact]
    public void Limit_SurrogatePairAtCut_KeepsWholeTextElements()
    {
        // Arrange
        var prefix = new string('a', FeatureTitles.MaxLength - 1);
        var title = prefix + GrinningFace + GrinningFace;

        // Act
        var result = FeatureTitles.Limit(title);

        // Assert
        result.Should().Be(prefix + GrinningFace);
    }

    [Fact]
    public void Limit_CombiningCharacters_CountsTextElements()
    {
        // Arrange
        var title = string.Concat(Enumerable.Repeat("é", FeatureTitles.MaxLength));

        // Act
        var result = FeatureTitles.Limit(title);

        // Assert
        result.Should().Be(title);
    }

    [Fact]
    public void Limit_CombiningCharactersBeyondMaxLength_KeepsWholeSequences()
    {
        // Arrange
        var title = string.Concat(Enumerable.Repeat("e\u0301", FeatureTitles.MaxLength + 1));

        // Act
        var result = FeatureTitles.Limit(title);

        // Assert
        result.Should().Be(string.Concat(Enumerable.Repeat("e\u0301", FeatureTitles.MaxLength)));
    }

    [Fact]
    public void Limit_Empty_ReturnsEmptyString()
    {
        // Act
        var result = FeatureTitles.Limit(string.Empty);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void FromTextAndFromFileAndLimit_NullArguments_ThrowArgumentNullException()
    {
        // Act
        var nullText = () => FeatureTitles.FromText(null!);
        var nullContent = () => FeatureTitles.FromFile(null!, "req.md");
        var nullFileName = () => FeatureTitles.FromFile("x", null!);
        var nullTitle = () => FeatureTitles.Limit(null!);

        // Assert
        nullText.Should().Throw<ArgumentNullException>().WithParameterName("text");
        nullContent.Should().Throw<ArgumentNullException>().WithParameterName("content");
        nullFileName.Should().Throw<ArgumentNullException>().WithParameterName("fileName");
        nullTitle.Should().Throw<ArgumentNullException>().WithParameterName("title");
    }
}
