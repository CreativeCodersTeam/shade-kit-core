using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Features.Sources;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Features;

public class FeatureDocumentTests
{
    private static readonly FeatureActor JaneDoe = new FeatureActor("Jane Doe", "jane@example.com");

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-23")]
    [InlineData(FeatureSourceKind.Text, null, "text")]
    [InlineData(FeatureSourceKind.File, "docs/requests/login.md", "file")]
    [InlineData(FeatureSourceKind.Issue, "https://github.com/acme/shop/issues/142", "issue")]
    public void CreateNew_SourceKinds_SetsInitialStateAndSourceValue(FeatureSourceKind kind, string? sourceValue,
        string expectedKind)
    {
        // Arrange
        var createdAt = new DateTimeOffset(2026, 11, 29, 14, 15, 7, 456, TimeSpan.FromHours(1)).AddTicks(789);

        // Act
        var document = FeatureDocument.CreateNew("a-1-login", "Login", "bugfix", kind, sourceValue, createdAt,
            JaneDoe);

        // Assert
        document.SchemaVersion.Should().Be(1);
        document.Id.Should().Be("a-1-login");
        document.Title.Should().Be("Login");
        document.Profile.Should().Be("bugfix");
        document.Source.Should().Be(new FeatureSourceRecord(expectedKind, sourceValue));
        document.CreatedAt.Should().Be(new DateTimeOffset(2026, 11, 29, 14, 15, 7, TimeSpan.FromHours(1)));
        document.CreatedAt.Offset.Should().Be(TimeSpan.FromHours(1));
        document.CreatedBy.Should().Be(JaneDoe);
        document.Phase.Should().Be("new");
        document.CompletedSteps.Should().BeEmpty();
        document.PlanApproved.Should().BeFalse();
        document.History.Should().BeEmpty();
    }

    [Theory]
    [InlineData(FeatureSourceKind.Text, "unexpected")]
    [InlineData(FeatureSourceKind.File, null)]
    [InlineData(FeatureSourceKind.Issue, null)]
    public void CreateNew_SourceValueDoesNotFitKind_ThrowsArgumentException(FeatureSourceKind kind,
        string? mismatchedValue)
    {
        // Arrange
        var createdAt = new DateTimeOffset(2026, 11, 29, 14, 15, 0, TimeSpan.Zero);

        // Act
        var act = () => FeatureDocument.CreateNew("a-1", "A", "feature", kind, mismatchedValue, createdAt, JaneDoe);

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("sourceValue");
    }

    [Theory]
    [InlineData("../x")]
    [InlineData("Upper")]
    [InlineData("")]
    public void CreateNew_IdOutsideIdPattern_ThrowsArgumentException(string invalidId)
    {
        // Arrange
        var createdAt = new DateTimeOffset(2026, 11, 29, 14, 15, 0, TimeSpan.Zero);

        // Act
        var act = () => FeatureDocument.CreateNew(invalidId, "A", "feature", FeatureSourceKind.Text, sourceValue: null,
            createdAt, JaneDoe);

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("id");
    }
}
