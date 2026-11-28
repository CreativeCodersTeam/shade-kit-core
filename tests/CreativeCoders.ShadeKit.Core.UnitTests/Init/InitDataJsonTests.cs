using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Init;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Init;

public class InitDataJsonTests
{
    [Fact]
    [Trait("Requirement", "IF-5")]
    public void Serialize_InitData_WritesRootAndEntriesWithLowercaseResults()
    {
        // Arrange
        var data = new InitData(
            "/abs/path/to/repo",
            [
                new InitEntry(".shadekit/config.json", EntryResult.Created),
                new InitEntry(".shadekit/templates/spec.md", EntryResult.Skipped),
                new InitEntry("AGENTS.md", EntryResult.Updated),
                new InitEntry("CLAUDE.md", EntryResult.Unchanged)
            ]);

        // Act
        var json = ShadeKitJson.Serialize(data);

        // Assert
        json.Should().Be("""
            {
              "root": "/abs/path/to/repo",
              "entries": [
                {
                  "path": ".shadekit/config.json",
                  "result": "created"
                },
                {
                  "path": ".shadekit/templates/spec.md",
                  "result": "skipped"
                },
                {
                  "path": "AGENTS.md",
                  "result": "updated"
                },
                {
                  "path": "CLAUDE.md",
                  "result": "unchanged"
                }
              ]
            }
            """.ReplaceLineEndings("\n") + "\n");
    }

    [Fact]
    public void Serialize_InitDataInSuccessEnvelope_NestsDataUnderData()
    {
        // Arrange
        var envelope = Envelope<InitData>.Success(
            new InitData("/repo", [new InitEntry("AGENTS.md", EntryResult.Created)]),
            []);

        // Act
        var json = ShadeKitJson.Serialize(envelope);

        // Assert
        json.Should().Be("""
            {
              "ok": true,
              "data": {
                "root": "/repo",
                "entries": [
                  {
                    "path": "AGENTS.md",
                    "result": "created"
                  }
                ]
              },
              "warnings": [],
              "error": null
            }
            """.ReplaceLineEndings("\n") + "\n");
    }
}
