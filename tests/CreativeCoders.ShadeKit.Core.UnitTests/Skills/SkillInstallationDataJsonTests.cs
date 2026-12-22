using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Skills;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills;

public class SkillInstallationDataJsonTests
{
    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-6")]
    public void Serialize_SkillInstallationData_WritesDirectoriesWithAgentsAndSkills()
    {
        // Arrange
        var data = new SkillInstallationData("1.2.0",
        [
            new SkillDirectoryReport("/Users/me/.agents/skills", ["codex", "copilot"],
            [
                new SkillReport("shade-kit-checklist", SkillResult.Unchanged),
                new SkillReport("shade-kit-new", SkillResult.Updated)
            ]),
            new SkillDirectoryReport("/Users/me/.claude/skills", [],
            [
                new SkillReport("shade-kit-checklist", SkillResult.Created),
                new SkillReport("shade-kit-interview", SkillResult.Moved),
                new SkillReport("shade-kit-new", SkillResult.Removed)
            ])
        ]);

        // Act
        var json = ShadeKitJson.Serialize(data);

        // Assert
        json.Should().Be("""
            {
              "version": "1.2.0",
              "directories": [
                {
                  "directory": "/Users/me/.agents/skills",
                  "agents": [
                    "codex",
                    "copilot"
                  ],
                  "skills": [
                    {
                      "name": "shade-kit-checklist",
                      "result": "unchanged"
                    },
                    {
                      "name": "shade-kit-new",
                      "result": "updated"
                    }
                  ]
                },
                {
                  "directory": "/Users/me/.claude/skills",
                  "agents": [],
                  "skills": [
                    {
                      "name": "shade-kit-checklist",
                      "result": "created"
                    },
                    {
                      "name": "shade-kit-interview",
                      "result": "moved"
                    },
                    {
                      "name": "shade-kit-new",
                      "result": "removed"
                    }
                  ]
                }
              ]
            }
            """.ReplaceLineEndings("\n") + "\n");
    }
}
