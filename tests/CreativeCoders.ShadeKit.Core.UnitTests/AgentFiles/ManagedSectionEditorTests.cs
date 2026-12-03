using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.AgentFiles;

namespace CreativeCoders.ShadeKit.Core.UnitTests.AgentFiles;

public class ManagedSectionEditorTests
{
    private const string Begin = "<!-- shade-kit:begin -->";

    private const string End = "<!-- shade-kit:end -->";

    private static readonly string LfSection = ManagedSection.Text;

    private static readonly string CrLfSection = ManagedSection.Text.Replace("\n", "\r\n", StringComparison.Ordinal);

    public static TheoryData<string, ManagedSectionChange, string?> OneMarkerPairCases => new TheoryData<string, ManagedSectionChange, string?>()
    {
        // Different content between the markers: only the marker span changes.
        {
            "# Title\n\n" + Begin + "\nold note\n" + End + "\n\nFooter\n",
            ManagedSectionChange.Replaced,
            "# Title\n\n" + LfSection + "\n\nFooter\n"
        },
        // Markers without anything around them.
        {
            Begin + End,
            ManagedSectionChange.Replaced,
            LfSection
        },
        // Mixed line endings outside the markers stay byte for byte, the section uses LF.
        {
            "A\r\nB\n" + Begin + "x" + End + "tail\r\n",
            ManagedSectionChange.Replaced,
            "A\r\nB\n" + LfSection + "tail\r\n"
        },
        // Identical content: nothing to write.
        {
            "# Title\n\n" + LfSection + "\n",
            ManagedSectionChange.Unchanged,
            null
        },
        // Identical content without a final line break: nothing to write either.
        {
            LfSection,
            ManagedSectionChange.Unchanged,
            null
        }
    };

    public static TheoryData<string, string> NoMarkersCases => new TheoryData<string, string>()
    {
        // File ends with a line break.
        { "# Title\n", "# Title\n\n" + LfSection + "\n" },
        // File ends without a line break.
        { "# Title", "# Title\n\n" + LfSection + "\n" },
        // File already ends with a blank line: existing content stays byte-identical
        // (spec cli-init-command FR-18, decision P-2).
        { "# Title\n\n", "# Title\n\n\n" + LfSection + "\n" },
        // Mixed line endings: LF is used, existing content stays byte-identical.
        { "A\r\nB\n", "A\r\nB\n\n" + LfSection + "\n" }
    };

    public static TheoryData<string, ManagedSectionChange, string?> CrLfCases => new TheoryData<string, ManagedSectionChange, string?>()
    {
        // Replace: the section is written in CRLF.
        {
            "A\r\n" + Begin + "\r\nold\r\n" + End + "\r\n",
            ManagedSectionChange.Replaced,
            "A\r\n" + CrLfSection + "\r\n"
        },
        // Append after a last line without a line break: the added break, blank line, section and final break are CRLF.
        {
            "A\r\nB",
            ManagedSectionChange.Appended,
            "A\r\nB\r\n\r\n" + CrLfSection + "\r\n"
        },
        // Append after a last line with a line break.
        {
            "A\r\n",
            ManagedSectionChange.Appended,
            "A\r\n\r\n" + CrLfSection + "\r\n"
        },
        // Unchanged compares with the section in CRLF.
        {
            "A\r\n\r\n" + CrLfSection + "\r\n",
            ManagedSectionChange.Unchanged,
            null
        }
    };

    [Theory]
    [Trait("Requirement", "FR-17")]
    [MemberData(nameof(OneMarkerPairCases))]
    public void Apply_OneMarkerPair_ReplacesOnlyBetweenMarkersOrReportsUnchanged(string existingContent,
        ManagedSectionChange expectedChange, string? expectedContent)
    {
        // Arrange — the existing content is given by the theory data

        // Act
        var edit = ManagedSectionEditor.Apply(existingContent);

        // Assert
        edit.Change.Should().Be(expectedChange);
        edit.NewContent.Should().Be(expectedContent);
    }

    [Theory]
    [Trait("Requirement", "FR-18")]
    [MemberData(nameof(NoMarkersCases))]
    public void Apply_NoMarkers_AppendsSectionAfterOneBlankLine(string existingContent, string expectedContent)
    {
        // Arrange — the existing content is given by the theory data

        // Act
        var edit = ManagedSectionEditor.Apply(existingContent);

        // Assert
        edit.Should().Be(ManagedSectionEdit.Appended(expectedContent));
    }

    [Fact]
    public void Apply_EmptyContent_WritesSectionWithFinalLineBreakOnly()
    {
        // Arrange
        const string existingContent = "";

        // Act
        var edit = ManagedSectionEditor.Apply(existingContent);

        // Assert
        edit.Should().Be(ManagedSectionEdit.Appended(LfSection + "\n"));
    }

    [Theory]
    [Trait("Requirement", "FR-19")]
    [InlineData("# Title\n" + Begin + "\nnote\n")]
    [InlineData("# Title\nnote\n" + End + "\n")]
    [InlineData("# Title\n" + End + "\nnote\n" + Begin + "\n")]
    [InlineData(Begin + "\na\n" + End + "\n" + Begin + "\nb\n" + End + "\n")]
    [InlineData(Begin + "\n" + Begin + "\nnote\n" + End + "\n")]
    [InlineData(Begin + "\nnote\n" + End + "\n" + End + "\n")]
    public void Apply_MalformedMarkers_ReturnsMalformed(string existingContent)
    {
        // Arrange — the existing content is given by the theory data

        // Act
        var edit = ManagedSectionEditor.Apply(existingContent);

        // Assert
        edit.Should().Be(ManagedSectionEdit.Malformed);
    }

    [Theory]
    [Trait("Requirement", "FR-27")]
    [MemberData(nameof(CrLfCases))]
    public void Apply_CrLfContent_WritesEveryAddedBreakAsCrLf(string existingContent,
        ManagedSectionChange expectedChange, string? expectedContent)
    {
        // Arrange — the existing content is given by the theory data

        // Act
        var edit = ManagedSectionEditor.Apply(existingContent);

        // Assert
        edit.Change.Should().Be(expectedChange);
        edit.NewContent.Should().Be(expectedContent);
        (edit.NewContent ?? string.Empty).Replace("\r\n", string.Empty, StringComparison.Ordinal)
            .Should().NotContain("\n");
    }

    [Theory]
    [InlineData("# Title\n")]
    [InlineData("# Title")]
    [InlineData("A\r\nB")]
    [InlineData("A\r\nB\n")]
    [InlineData("")]
    [InlineData("# Title\n\n" + Begin + "\nold\n" + End + "\n")]
    [InlineData("A\r\n" + Begin + "\r\nold\r\n" + End + "\r\n")]
    public void Apply_ContentWrittenByApply_ReturnsUnchanged(string existingContent)
    {
        // Arrange
        var firstEdit = ManagedSectionEditor.Apply(existingContent);

        // Act
        var secondEdit = ManagedSectionEditor.Apply(firstEdit.NewContent!);

        // Assert
        secondEdit.Should().Be(ManagedSectionEdit.Unchanged);
    }

    [Fact]
    public void Apply_CrLfSectionInLfFile_ReplacesWithLfSection()
    {
        // Arrange
        var existingContent = "A\n" + CrLfSection + "\n";

        // Act
        var edit = ManagedSectionEditor.Apply(existingContent);

        // Assert
        edit.Should().Be(ManagedSectionEdit.Replaced("A\n" + LfSection + "\n"));
    }

    [Theory]
    [InlineData("<!-- SHADE-KIT:BEGIN -->\n<!-- SHADE-KIT:END -->\n")]
    [InlineData("<!--shade-kit:begin-->\n<!--shade-kit:end-->\n")]
    public void Apply_MarkersNotMatchingOrdinally_AppendsSection(string existingContent)
    {
        // Arrange — the existing content is given by the theory data

        // Act
        var edit = ManagedSectionEditor.Apply(existingContent);

        // Assert
        edit.Should().Be(ManagedSectionEdit.Appended(existingContent + "\n" + LfSection + "\n"));
    }

    [Theory]
    [InlineData("\n", "\n\n", "\n")]
    [InlineData("\r\n", "\r\n\r\n", "\r\n")]
    public void Apply_LineBreakOnlyContent_AppendsBlankLineAndSection(string existingContent, string expectedPrefix,
        string lineBreak)
    {
        // Arrange
        var section = lineBreak == "\n" ? LfSection : CrLfSection;

        // Act
        var edit = ManagedSectionEditor.Apply(existingContent);

        // Assert
        edit.Should().Be(ManagedSectionEdit.Appended(expectedPrefix + section + lineBreak));
    }

    [Fact]
    public void Apply_NullContent_ThrowsArgumentNullException()
    {
        // Arrange
        string? existingContent = null;

        // Act
        var act = () => ManagedSectionEditor.Apply(existingContent!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("existingContent");
    }
}
