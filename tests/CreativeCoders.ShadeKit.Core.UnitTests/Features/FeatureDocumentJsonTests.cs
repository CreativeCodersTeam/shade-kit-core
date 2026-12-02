using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Features.Sources;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Features;

public class FeatureDocumentJsonTests
{
    private const string ExpectedIssueFeatureJson = """
                                                    {
                                                      "schemaVersion": 1,
                                                      "id": "gh-142-login-sso",
                                                      "title": "Login with SSO",
                                                      "profile": "feature",
                                                      "source": {
                                                        "kind": "issue",
                                                        "value": "https://github.com/acme/shop/issues/142"
                                                      },
                                                      "createdAt": "2026-11-29T14:15:00+01:00",
                                                      "createdBy": {
                                                        "name": "Jane Doe",
                                                        "email": "jane@example.com"
                                                      },
                                                      "phase": "new",
                                                      "completedSteps": [],
                                                      "planApproved": false,
                                                      "history": []
                                                    }

                                                    """;

    private const string ExpectedTextFeatureJson = """
                                                   {
                                                     "schemaVersion": 1,
                                                     "id": "20261129-1415-csv-export",
                                                     "title": "CSV export",
                                                     "profile": "feature",
                                                     "source": {
                                                       "kind": "text",
                                                       "value": null
                                                     },
                                                     "createdAt": "2026-11-29T14:15:00+01:00",
                                                     "createdBy": {
                                                       "name": "Jane Doe",
                                                       "email": "jane@example.com"
                                                     },
                                                     "phase": "new",
                                                     "completedSteps": [],
                                                     "planApproved": false,
                                                     "history": []
                                                   }

                                                   """;

    [Theory]
    [Trait("Requirement", "cli-feature-commands:IF-2")]
    [InlineData(FeatureSourceKind.Issue)]
    [InlineData(FeatureSourceKind.Text)]
    public void Serialize_NewFeature_MatchesSpecifiedShape(FeatureSourceKind kind)
    {
        // Arrange
        var createdAt = new DateTimeOffset(2026, 11, 29, 14, 15, 0, 123, TimeSpan.FromHours(1));
        var createdBy = new FeatureActor("Jane Doe", "jane@example.com");
        var document = kind == FeatureSourceKind.Issue
            ? FeatureDocument.CreateNew("gh-142-login-sso", "Login with SSO", "feature", kind,
                "https://github.com/acme/shop/issues/142", createdAt, createdBy)
            : FeatureDocument.CreateNew("20261129-1415-csv-export", "CSV export", "feature", kind, sourceValue: null,
                createdAt, createdBy);

        // Act
        var json = ShadeKitJson.Serialize(document);

        // Assert
        json.Should().Be(kind == FeatureSourceKind.Issue ? ExpectedIssueFeatureJson : ExpectedTextFeatureJson);
    }

    [Theory]
    [InlineData(0, "2026-11-29T14:15:00+00:00")]
    [InlineData(-5.5, "2026-11-29T14:15:00-05:30")]
    public void Serialize_CreatedAtWithOtherOffsets_WritesOffsetWithSecondsPrecision(double offsetHours,
        string expectedCreatedAt)
    {
        // Arrange
        var createdAt = new DateTimeOffset(2026, 11, 29, 14, 15, 0, 999, TimeSpan.FromHours(offsetHours));
        var document = FeatureDocument.CreateNew("a-1", "A", "feature", FeatureSourceKind.Text, sourceValue: null,
            createdAt, new FeatureActor("Jane Doe", "jane@example.com"));

        // Act
        var json = ShadeKitJson.Serialize(document);

        // Assert
        json.Should().Contain($"\"createdAt\": \"{expectedCreatedAt}\",");
    }
}
