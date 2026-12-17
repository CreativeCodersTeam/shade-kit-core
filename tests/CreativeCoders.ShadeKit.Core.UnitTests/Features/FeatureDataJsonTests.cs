using System.Text.Json.Nodes;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Features.Sources;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Features;

public class FeatureDataJsonTests
{
    private const string ExpectedCurrentFeatureJson = """
                                                      {
                                                        "feature": {
                                                          "id": "gh-142-login-sso",
                                                          "title": "Login with SSO",
                                                          "profile": "feature",
                                                          "phase": "new"
                                                        },
                                                        "resolvedBy": "branch"
                                                      }

                                                      """;

    private const string ExpectedNoCurrentFeatureJson = """
                                                        {
                                                          "feature": null,
                                                          "resolvedBy": "none"
                                                        }

                                                        """;

    private const string ExpectedNewFeatureJson = """
                                                  {
                                                    "id": "gh-142-login-sso",
                                                    "title": "Login with SSO",
                                                    "profile": "feature",
                                                    "sourceKind": "issue",
                                                    "path": ".shadekit/features/gh-142-login-sso",
                                                    "files": [
                                                      ".shadekit/features/gh-142-login-sso/request.md",
                                                      ".shadekit/features/gh-142-login-sso/feature.json"
                                                    ],
                                                    "suggestedBranch": "feature/gh-142-login-sso",
                                                    "current": {
                                                      "id": "gh-142-login-sso",
                                                      "resolvedBy": "pointer"
                                                    }
                                                  }

                                                  """;

    private const string ExpectedSetFeatureJson = """
                                                  {
                                                    "id": "gh-142-login-sso",
                                                    "pointer": ".shadekit/features/current-feature.json"
                                                  }

                                                  """;

    private const string ExpectedListFeaturesJson = """
                                                    {
                                                      "features": [
                                                        {
                                                          "id": "gh-142-login-sso",
                                                          "title": "Login with SSO",
                                                          "profile": "bugfix",
                                                          "phase": "spec",
                                                          "createdAt": "2026-11-29T14:15:00+01:00",
                                                          "isCurrent": true
                                                        },
                                                        {
                                                          "id": "20261129-1530-csv-export",
                                                          "title": "CSV export",
                                                          "profile": "feature",
                                                          "phase": "new",
                                                          "createdAt": "2026-11-29T15:30:00Z",
                                                          "isCurrent": false
                                                        }
                                                      ]
                                                    }

                                                    """;

    private const string ExpectedShowFeatureJson = """
                                                   {
                                                     "feature": {
                                                       "schemaVersion": 1,
                                                       "id": "gh-142-login-sso",
                                                       "phase": "spec",
                                                       "CustomField": {
                                                         "Nested_Key": [
                                                           1,
                                                           true,
                                                           null
                                                         ]
                                                       },
                                                       "x-extra": "Ünknown <kept>",
                                                       "PascalCase": null
                                                     },
                                                     "files": [
                                                       ".shadekit/features/gh-142-login-sso/feature.json",
                                                       ".shadekit/features/gh-142-login-sso/request.md"
                                                     ]
                                                   }

                                                   """;

    private const string ExpectedDropFeatureJson = """
                                                   {
                                                     "id": "gh-142-login-sso",
                                                     "title": "Login with SSO",
                                                     "phase": "spec",
                                                     "path": ".shadekit/features/gh-142-login-sso",
                                                     "files": [
                                                       ".shadekit/features/gh-142-login-sso/feature.json",
                                                       ".shadekit/features/gh-142-login-sso/request.md"
                                                     ],
                                                     "pointerRemoved": true
                                                   }

                                                   """;

    private const string ExpectedDropInvalidFeatureJson = """
                                                          {
                                                            "id": "a-1",
                                                            "title": null,
                                                            "phase": null,
                                                            "path": ".shadekit/features/a-1",
                                                            "files": [],
                                                            "pointerRemoved": false
                                                          }

                                                          """;

    private const string ExpectedEmptyListJson = """
                                                 {
                                                   "features": []
                                                 }

                                                 """;

    [Fact]
    [Trait("Requirement", "cli-feature-commands:IF-4")]
    public void Serialize_FeatureNewData_MatchesSpecifiedShape()
    {
        // Arrange
        var data = new FeatureNewData("gh-142-login-sso", "Login with SSO", "feature", FeatureSourceKind.Issue,
            ".shadekit/features/gh-142-login-sso",
            [".shadekit/features/gh-142-login-sso/request.md", ".shadekit/features/gh-142-login-sso/feature.json"],
            "feature/gh-142-login-sso", new CurrentFeatureRef("gh-142-login-sso", ResolvedBy.Pointer));

        // Act
        var json = ShadeKitJson.Serialize(data);

        // Assert
        json.Should().Be(ExpectedNewFeatureJson);
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:IF-4")]
    public void Serialize_FeatureCurrentData_MatchesSpecifiedShape()
    {
        // Arrange
        var withFeature = new FeatureCurrentData(
            new FeatureSummary("gh-142-login-sso", "Login with SSO", "feature", "new"), ResolvedBy.Branch);
        var withoutFeature = new FeatureCurrentData(Feature: null, ResolvedBy.None);

        // Act
        var withFeatureJson = ShadeKitJson.Serialize(withFeature);
        var withoutFeatureJson = ShadeKitJson.Serialize(withoutFeature);

        // Assert
        withFeatureJson.Should().Be(ExpectedCurrentFeatureJson);
        withoutFeatureJson.Should().Be(ExpectedNoCurrentFeatureJson);
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:IF-4")]
    public void Serialize_FeatureSetData_MatchesSpecifiedShape()
    {
        // Arrange
        var data = new FeatureSetData("gh-142-login-sso", ".shadekit/features/current-feature.json");

        // Act
        var json = ShadeKitJson.Serialize(data);

        // Assert
        json.Should().Be(ExpectedSetFeatureJson);
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:IF-4")]
    public void Serialize_FeatureListData_MatchesSpecifiedShape()
    {
        // Arrange
        var data = new FeatureListData([
            new FeatureListItem("gh-142-login-sso", "Login with SSO", "bugfix", "spec", "2026-11-29T14:15:00+01:00",
                IsCurrent: true),
            new FeatureListItem("20261129-1530-csv-export", "CSV export", "feature", "new", "2026-11-29T15:30:00Z",
                IsCurrent: false)
        ]);
        var empty = new FeatureListData([]);

        // Act
        var json = ShadeKitJson.Serialize(data);
        var emptyJson = ShadeKitJson.Serialize(empty);

        // Assert
        json.Should().Be(ExpectedListFeaturesJson);
        emptyJson.Should().Be(ExpectedEmptyListJson);
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:IF-4")]
    public void Serialize_FeatureShowData_MatchesSpecifiedShape()
    {
        // Arrange
        var feature = JsonNode.Parse("""
                                     {
                                       "schemaVersion": 1,
                                       "id": "gh-142-login-sso",
                                       "phase": "spec",
                                       "CustomField": { "Nested_Key": [ 1, true, null ] },
                                       "x-extra": "Ünknown <kept>",
                                       "PascalCase": null
                                     }
                                     """)!.AsObject();
        var data = new FeatureShowData(feature,
            [".shadekit/features/gh-142-login-sso/feature.json", ".shadekit/features/gh-142-login-sso/request.md"]);

        // Act
        var json = ShadeKitJson.Serialize(data);

        // Assert
        json.Should().Be(ExpectedShowFeatureJson);
    }

    [Fact]
    [Trait("Requirement", "cli-feature-drop:FR-13")]
    public void Serialize_FeatureDropData_MatchesSpecifiedShape()
    {
        // Arrange
        var data = new FeatureDropData("gh-142-login-sso", "Login with SSO", "spec",
            ".shadekit/features/gh-142-login-sso",
            [".shadekit/features/gh-142-login-sso/feature.json", ".shadekit/features/gh-142-login-sso/request.md"],
            PointerRemoved: true);
        var invalid = new FeatureDropData("a-1", Title: null, Phase: null, ".shadekit/features/a-1", [],
            PointerRemoved: false);

        // Act
        var json = ShadeKitJson.Serialize(data);
        var invalidJson = ShadeKitJson.Serialize(invalid);

        // Assert
        json.Should().Be(ExpectedDropFeatureJson);
        invalidJson.Should().Be(ExpectedDropInvalidFeatureJson);
    }

    [Theory]
    [InlineData(ResolvedBy.Branch, "branch")]
    [InlineData(ResolvedBy.Pointer, "pointer")]
    [InlineData(ResolvedBy.None, "none")]
    public void Serialize_ResolvedBy_WritesSpecifiedName(ResolvedBy resolvedBy, string expectedName)
    {
        // Act
        var json = ShadeKitJson.Serialize(resolvedBy);

        // Assert
        json.Should().Be($"\"{expectedName}\"\n");
    }
}
