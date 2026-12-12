using AwesomeAssertions;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills;

public class RepositorySkillsTests
{
    [Fact]
    public void ExtractSection_SectionFollowedByHeading_EndsBeforeNextHeading()
    {
        // Arrange
        const string Content = "# Title\n\n## Start checks\n\ncheck\n\n### Detail\n\nmore\n\n## Steps\n\nstep\n";

        // Act
        var section = RepositorySkills.ExtractSection(Content, "Start checks");

        // Assert
        section.Should().Be("\n## Start checks\n\ncheck\n\n### Detail\n\nmore\n");
    }

    [Fact]
    public void ExtractSection_LastSection_RunsToEndOfFile()
    {
        // Arrange
        const string Content = "# Title\n\n## Steps\n\nstep\n";

        // Act
        var section = RepositorySkills.ExtractSection(Content, "Steps");

        // Assert
        section.Should().Be("\n## Steps\n\nstep\n");
    }

    [Theory]
    [InlineData("# Title\n\n## Start checks x\n\ncheck\n")]
    [InlineData("# Title\n\n### Start checks\n\ncheck\n")]
    [InlineData("# Title\n")]
    public void ExtractSection_NoMatchingHeading_ReturnsNull(string content)
    {
        // Act
        var section = RepositorySkills.ExtractSection(content, "Start checks");

        // Assert
        section.Should().BeNull();
    }

    [Fact]
    public void ExtractBlock_BothMarkers_ReturnsTextBetweenMarkers()
    {
        // Arrange
        var content = "a\n" + RepositorySkills.BeginMarker + "\nblock\n" + RepositorySkills.EndMarker + "\nb\n";

        // Act
        var block = RepositorySkills.ExtractBlock(content);

        // Assert
        block.Should().Be("\nblock\n");
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void ExtractBlock_MarkerMissing_ReturnsNull(bool withBegin, bool withEnd)
    {
        // Arrange
        var content = (withBegin ? RepositorySkills.BeginMarker : string.Empty) + "\nblock\n"
                      + (withEnd ? RepositorySkills.EndMarker : string.Empty);

        // Act
        var block = RepositorySkills.ExtractBlock(content);

        // Assert
        block.Should().BeNull();
    }

    [Fact]
    public void ExtractBlock_EndBeforeBegin_ReturnsNull()
    {
        // Arrange
        var content = RepositorySkills.EndMarker + "\nblock\n" + RepositorySkills.BeginMarker;

        // Act
        var block = RepositorySkills.ExtractBlock(content);

        // Assert
        block.Should().BeNull();
    }

    [Fact]
    public void ExtractFrontmatter_NameOnlyInBody_FrontmatterHasNoName()
    {
        // Arrange
        const string Content = "---\ndescription: d\n---\n\nname: shade-kit-new\n";

        // Act
        var frontmatter = RepositorySkills.ExtractFrontmatter(Content);

        // Assert
        frontmatter.Should().Be("description: d\n");
    }

    [Theory]
    [InlineData("# Title\n")]
    [InlineData("---\nname: x\n")]
    public void ExtractFrontmatter_NoClosedFrontmatter_ReturnsNull(string content)
    {
        // Act
        var frontmatter = RepositorySkills.ExtractFrontmatter(content);

        // Assert
        frontmatter.Should().BeNull();
    }

    [Theory]
    [InlineData("abab", "ab", 2)]
    [InlineData("aaa", "aa", 1)]
    [InlineData("abc", "x", 0)]
    public void CountOccurrences_Value_CountsNonOverlappingOccurrences(string content, string value, int expected)
    {
        // Act
        var count = RepositorySkills.CountOccurrences(content, value);

        // Assert
        count.Should().Be(expected);
    }

    [Fact]
    public void CountOccurrences_EmptyValue_ThrowsArgumentException()
    {
        // Act
        var act = () => RepositorySkills.CountOccurrences("abc", string.Empty);

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void ExtractCliCalls_Table_ReturnsCodeSpansOfFirstColumnInOrder()
    {
        // Arrange
        const string Content = "# Title\n\n## CLI calls\n\n| Call | When |\n|---|---|\n"
                               + "| `shade-kit version --json` | Start, `status` later |\n"
                               + "| `shade-kit feature current --json` / `feature list --json` | Step 1 |\n"
                               + "\n## Artifacts\n\n| `shade-kit step done x --json` | not a call |\n";

        // Act
        var calls = RepositorySkills.ExtractCliCalls(Content);

        // Assert
        calls.Should().Equal("shade-kit version --json", "shade-kit feature current --json", "feature list --json");
    }

    [Fact]
    public void ExtractCliCalls_EscapedPipeInCall_KeepsWholeCall()
    {
        // Arrange
        const string Content = "# Title\n\n## CLI calls\n\n| Call | When |\n|---|---|\n"
                               + "| `shade-kit phase enter <implement\\|done> --json` | Gate |\n";

        // Act
        var calls = RepositorySkills.ExtractCliCalls(Content);

        // Assert
        calls.Should().Equal("shade-kit phase enter <implement|done> --json");
    }

    [Theory]
    [InlineData("# Title\n\n## Steps\n\n1. `shade-kit status --json`\n")]
    [InlineData("# Title\n\n## CLI calls\n\nNone.\n")]
    public void ExtractCliCalls_NoCallsTable_ReturnsEmpty(string content)
    {
        // Act
        var calls = RepositorySkills.ExtractCliCalls(content);

        // Assert
        calls.Should().BeEmpty();
    }

    [Theory]
    [InlineData("shade-kit version --json", "version")]
    [InlineData("shade-kit feature list --active --json", "feature list")]
    [InlineData("shade-kit feature new --source <text|file|issue-url> [--title <t>] --json", "feature new")]
    [InlineData("shade-kit phase enter <implement|done> --json", "phase enter")]
    [InlineData("feature list --json", "feature list")]
    [InlineData("shade-kit status … --json", "status")]
    public void GetCliCommand_Call_ReturnsCommandWords(string call, string expected)
    {
        // Act
        var command = RepositorySkills.GetCliCommand(call);

        // Assert
        command.Should().Be(expected);
    }
}
