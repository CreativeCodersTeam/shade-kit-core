using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Features;

public class FeatureListFilterTests
{
    private static readonly string[] KnownPhases = ["new", "spec", "implement", "done"];

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-42")]
    [InlineData(null, false, "new,spec,implement,done")]
    [InlineData(null, true, "new,spec,implement")]
    [InlineData("new", false, "new")]
    [InlineData("new,spec", false, "new,spec")]
    [InlineData("done,implement", false, "implement,done")]
    [InlineData("new,new", false, "new")]
    [InlineData("foo", false, null)]
    [InlineData("new,foo", false, null)]
    [InlineData("new", true, null)]
    [InlineData("foo", true, null)]
    public void Parse_PhaseAndActiveOptions_ReturnsFilterOrUsageError(string? phases, bool active,
        string? expectedMatchingPhases)
    {
        // Act
        var result = FeatureListFilter.Parse(phases, active);

        // Assert
        if (expectedMatchingPhases is null)
        {
            result.Filter.Should().BeNull();
            result.Error.Should().NotBeNull();
            result.Error.Code.Should().Be(ShadeKitCodes.UsageError);
        }
        else
        {
            result.Error.Should().BeNull();
            result.Filter.Should().NotBeNull();
            KnownPhases.Where(result.Filter.Matches).Should().Equal(expectedMatchingPhases.Split(','));
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData(",")]
    [InlineData("new,")]
    [InlineData("new,,spec")]
    [InlineData(" new")]
    [InlineData("new ")]
    [InlineData("new, spec")]
    [InlineData("New")]
    [InlineData("DONE")]
    public void Parse_EmptyPaddedOrUpperCaseEntry_ReturnsUsageError(string phases)
    {
        // Act
        var result = FeatureListFilter.Parse(phases, active: false);

        // Assert
        result.Filter.Should().BeNull();
        result.Error.Should().NotBeNull();
        result.Error.Code.Should().Be(ShadeKitCodes.UsageError);
    }

    [Fact]
    public void Parse_UnknownPhase_ReturnsErrorNamingThePhase()
    {
        // Act
        var result = FeatureListFilter.Parse("new,foo", active: false);

        // Assert
        result.Error.Should().Be(new ShadeKitError(ShadeKitCodes.UsageError,
            "--phase 'new,foo' names the unknown phase 'foo'; use new, spec, implement, or done."));
    }

    [Theory]
    [InlineData("foo,bar", "--phase 'foo,bar' names the unknown phase 'foo'; use new, spec, implement, or done.")]
    [InlineData("new,", "--phase 'new,' names the unknown phase ''; use new, spec, implement, or done.")]
    public void Parse_SeveralOrEmptyUnknownEntries_ReturnsErrorNamingTheFirstOne(string phases,
        string expectedMessage)
    {
        // Act
        var result = FeatureListFilter.Parse(phases, active: false);

        // Assert
        result.Error.Should().Be(new ShadeKitError(ShadeKitCodes.UsageError, expectedMessage));
    }

    [Fact]
    public void Parse_PhaseWithActive_ReturnsErrorNamingBothOptions()
    {
        // Act
        var result = FeatureListFilter.Parse("new", active: true);

        // Assert
        result.Error.Should().Be(new ShadeKitError(ShadeKitCodes.UsageError,
            "--phase and --active cannot be used together."));
    }

    [Theory]
    [InlineData(null, false, true)]
    [InlineData(null, true, true)]
    [InlineData("new,spec", false, false)]
    public void Matches_PhaseOutsideKnownPhases_FollowsTheOptions(string? phases, bool active, bool expected)
    {
        // Arrange
        var filter = FeatureListFilter.Parse(phases, active).Filter!;

        // Act
        var matches = filter.Matches("review");

        // Assert
        matches.Should().Be(expected);
    }

    [Theory]
    [InlineData("Done", true)]
    [InlineData("done", false)]
    public void Matches_ActiveFilter_ComparesPhaseCaseSensitively(string phase, bool expected)
    {
        // Arrange
        var filter = FeatureListFilter.Parse(phases: null, active: true).Filter!;

        // Act
        var matches = filter.Matches(phase);

        // Assert
        matches.Should().Be(expected);
    }
}
