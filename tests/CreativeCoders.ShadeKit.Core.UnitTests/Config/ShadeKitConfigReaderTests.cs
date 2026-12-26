using System.IO.Abstractions.TestingHelpers;
using System.Text;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Config;
using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Config;

public class ShadeKitConfigReaderTests
{
    private const string ConfigPath = ".shadekit/config.json";

    private const string FullConfig =
        """
        {
          "schemaVersion": 1,
          "defaultProfile": "bugfix",
          "trackers": { "github.com": "gh", "gitlab.com": "glab" },
          "report": "always",
          "coverageThreshold": 80.5,
          "initializedWith": "1.2.0",
          "reviewSkill": "code-review",
          "simplifySkill": "code-simplifier"
        }
        """;

    private static readonly string RepositoryRoot = MockUnixSupport.Path(@"C:\repo");

    public static TheoryData<string, ShadeKitConfig?> ConfigContents => new TheoryData<string, ShadeKitConfig?>
    {
        // Invalid: not JSON, not an object, schemaVersion missing or not 1
        { "{ not json", null },
        { "", null },
        { """{ "schemaVersion": 1, }""", null },
        { "{ // comment\n \"schemaVersion\": 1 }", null },
        { "[]", null },
        { "\"text\"", null },
        { "{}", null },
        { """{ "defaultProfile": "feature" }""", null },
        { """{ "schemaVersion": 2 }""", null },
        { """{ "schemaVersion": 0 }""", null },
        { """{ "schemaVersion": 1.5 }""", null },
        { """{ "schemaVersion": "1" }""", null },
        { """{ "schemaVersion": null }""", null },
        { """{ "schemaVersion": 4294967297 }""", null },
        // Invalid: a field with a wrong type
        { """{ "schemaVersion": 1, "defaultProfile": 5 }""", null },
        { """{ "schemaVersion": 1, "defaultProfile": null }""", null },
        { """{ "schemaVersion": 1, "trackers": [] }""", null },
        { """{ "schemaVersion": 1, "trackers": { "github.com": 1 } }""", null },
        { """{ "schemaVersion": 1, "report": true }""", null },
        { """{ "schemaVersion": 1, "coverageThreshold": "80" }""", null },
        { """{ "schemaVersion": 1, "coverageThreshold": 1e30 }""", null },
        { """{ "schemaVersion": 1, "initializedWith": 1 }""", null },
        // Valid: every field given
        {
            FullConfig,
            new ShadeKitConfig(1, "bugfix",
                new Dictionary<string, string> { ["github.com"] = "gh", ["gitlab.com"] = "glab" }, "always", 80.5m,
                "1.2.0", "code-review", "code-simplifier")
        },
        // Valid: missing fields take the init defaults; defaultProfile values are not checked here (task #9)
        { """{ "schemaVersion": 1 }""", Defaults(initializedWith: "") },
        { """{ "schemaVersion": 1, "initializedWith": "1.0.0" }""", Defaults(initializedWith: "1.0.0") },
        { """{ "schemaVersion": 1, "trackers": {} }""", Defaults(initializedWith: "") },
        {
            """{ "schemaVersion": 1, "trackers": { "gitlab.com": "glab" } }""",
            Defaults(initializedWith: "") with
            {
                Trackers = new Dictionary<string, string> { ["github.com"] = "gh", ["gitlab.com"] = "glab" }
            }
        },
        {
            """{ "schemaVersion": 1, "trackers": { "github.com": "custom" } }""",
            Defaults(initializedWith: "") with
            {
                Trackers = new Dictionary<string, string> { ["github.com"] = "custom" }
            }
        },
        { """{ "schemaVersion": 1, "coverageThreshold": null }""", Defaults(initializedWith: "") },
        {
            """{ "schemaVersion": 1, "defaultProfile": "other", "initializedWith": "1.0.0" }""",
            Defaults(initializedWith: "1.0.0") with { DefaultProfile = "other" }
        },
        // Valid: unknown fields are ignored
        {
            """{ "schemaVersion": 1, "unknown": { "nested": [1, 2] }, "initializedWith": "1.0.0" }""",
            Defaults(initializedWith: "1.0.0")
        }
    };

    public static TheoryData<string, ShadeKitConfig?> SkillFieldContents => new TheoryData<string, ShadeKitConfig?>
    {
        // reviewSkill — invalid: neither a string nor null
        { """{ "schemaVersion": 1, "reviewSkill": 5 }""", null },
        { """{ "schemaVersion": 1, "reviewSkill": true }""", null },
        { """{ "schemaVersion": 1, "reviewSkill": {} }""", null },
        { """{ "schemaVersion": 1, "reviewSkill": [] }""", null },
        // reviewSkill — valid: any string is kept unchanged, including an empty one; null means that none is set
        {
            """{ "schemaVersion": 1, "reviewSkill": "code-review" }""",
            Defaults(initializedWith: "") with { ReviewSkill = "code-review" }
        },
        { """{ "schemaVersion": 1, "reviewSkill": "" }""", Defaults(initializedWith: "") with { ReviewSkill = "" } },
        { """{ "schemaVersion": 1, "reviewSkill": "  " }""", Defaults(initializedWith: "") with { ReviewSkill = "  " } },
        { """{ "schemaVersion": 1, "reviewSkill": null }""", Defaults(initializedWith: "") },
        // simplifySkill — invalid: neither a string nor null
        { """{ "schemaVersion": 1, "simplifySkill": 5 }""", null },
        { """{ "schemaVersion": 1, "simplifySkill": true }""", null },
        { """{ "schemaVersion": 1, "simplifySkill": {} }""", null },
        { """{ "schemaVersion": 1, "simplifySkill": [] }""", null },
        // simplifySkill — valid: a missing field means null, so a file written before the field existed stays valid
        {
            """{ "schemaVersion": 1, "initializedWith": "1.0.0", "reviewSkill": null }""",
            Defaults(initializedWith: "1.0.0")
        },
        // simplifySkill — valid: any string is kept unchanged, including an empty one; null means that none is set
        {
            """{ "schemaVersion": 1, "simplifySkill": "code-simplifier" }""",
            Defaults(initializedWith: "") with { SimplifySkill = "code-simplifier" }
        },
        {
            """{ "schemaVersion": 1, "simplifySkill": "" }""",
            Defaults(initializedWith: "") with { SimplifySkill = "" }
        },
        {
            """{ "schemaVersion": 1, "simplifySkill": "  " }""",
            Defaults(initializedWith: "") with { SimplifySkill = "  " }
        },
        { """{ "schemaVersion": 1, "simplifySkill": null }""", Defaults(initializedWith: "") }
    };

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-20")]
    [MemberData(nameof(ConfigContents))]
    public void Read_ConfigContent_ReturnsConfigWithDefaultsOrConfigInvalid(string content,
        ShadeKitConfig? expectedConfig)
    {
        // Arrange
        var files = CreateFiles(Encoding.UTF8.GetBytes(content));

        // Act
        var result = ShadeKitConfigReader.Read(files);

        // Assert
        AssertConfigOrConfigInvalid(result, expectedConfig);
    }

    [Theory]
    [Trait("Requirement", "FR-9")]
    [MemberData(nameof(SkillFieldContents))]
    public void Read_SkillField_ReturnsValueOrConfigInvalid(string content, ShadeKitConfig? expectedConfig)
    {
        // Arrange
        var files = CreateFiles(Encoding.UTF8.GetBytes(content));

        // Act
        var result = ShadeKitConfigReader.Read(files);

        // Assert
        AssertConfigOrConfigInvalid(result, expectedConfig);
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-20")]
    [InlineData("{ not json", "not valid JSON")]
    [InlineData("[]", "not a JSON object")]
    [InlineData("{}", "'schemaVersion' is missing")]
    [InlineData("""{ "schemaVersion": 2 }""", "'schemaVersion' must be 1")]
    [InlineData("""{ "schemaVersion": 1, "trackers": { "github.com": 1 } }""", "'trackers.github.com'")]
    [InlineData("""{ "schemaVersion": 1, "report": true, "defaultProfile": 5 }""", "'defaultProfile'")]
    public void Read_InvalidConfig_ErrorMessageNamesReason(string content, string expectedReason)
    {
        // Arrange
        var files = CreateFiles(Encoding.UTF8.GetBytes(content));

        // Act
        var result = ShadeKitConfigReader.Read(files);

        // Assert
        AssertConfigInvalidNamingReason(result, expectedReason);
    }

    [Theory]
    [Trait("Requirement", "FR-9")]
    [InlineData("""{ "schemaVersion": 1, "reviewSkill": 5 }""", "'reviewSkill' must be a string or null")]
    [InlineData("""{ "schemaVersion": 1, "reviewSkill": 5, "initializedWith": 1 }""", "'initializedWith'")]
    [InlineData("""{ "schemaVersion": 1, "simplifySkill": 5 }""", "'simplifySkill' must be a string or null")]
    [InlineData("""{ "schemaVersion": 1, "simplifySkill": 5, "reviewSkill": 5 }""", "'reviewSkill'")]
    public void Read_SkillFieldWrongType_ErrorMessageNamesFirstWrongFieldInWriteOrder(string content,
        string expectedReason)
    {
        // Arrange
        var files = CreateFiles(Encoding.UTF8.GetBytes(content));

        // Act
        var result = ShadeKitConfigReader.Read(files);

        // Assert
        AssertConfigInvalidNamingReason(result, expectedReason);
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-20")]
    [InlineData("defaultProfile")]
    [InlineData("trackersKey")]
    public void Read_InvalidUtf8InString_ReturnsConfigInvalid(string location)
    {
        // Arrange — 0xE9 is a Latin-1 "é", which is not valid UTF-8
        var content = location == "defaultProfile"
            ? """{ "schemaVersion": 1, "defaultProfile": "d#faut" }"""u8.ToArray()
            : """{ "schemaVersion": 1, "trackers": { "d#faut": "gh" } }"""u8.ToArray();
        content[Array.IndexOf(content, (byte)'#')] = 0xE9;
        var files = CreateFiles(content);

        // Act
        var result = ShadeKitConfigReader.Read(files);

        // Assert
        result.Config.Should().BeNull();
        result.Error.Should().NotBeNull();
        result.Error.Code.Should().Be(ShadeKitCodes.ConfigInvalid);
        result.Error.Message.Should().Contain(ConfigPath);
    }

    [Fact]
    public void Read_ConfigFileMissing_ThrowsFileOperationExceptionNamingPath()
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(RepositoryRoot);
        var files = new RepositoryFiles(fileSystem, RepositoryRoot);

        // Act
        var act = () => ShadeKitConfigReader.Read(files);

        // Assert
        act.Should().Throw<FileOperationException>().Which.Path.Should().Be(ConfigPath);
    }

    [Fact]
    public void Read_NullFiles_ThrowsArgumentNullException()
    {
        // Arrange — nothing to arrange

        // Act
        var act = () => ShadeKitConfigReader.Read(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    private static void AssertConfigOrConfigInvalid(ConfigReadResult result, ShadeKitConfig? expectedConfig)
    {
        if (expectedConfig is null)
        {
            result.Config.Should().BeNull();
            result.Error.Should().NotBeNull();
            result.Error.Code.Should().Be(ShadeKitCodes.ConfigInvalid);
            result.Error.Message.Should().Contain(ConfigPath);
        }
        else
        {
            result.Error.Should().BeNull();
            result.Config.Should().BeEquivalentTo(expectedConfig);
        }
    }

    private static void AssertConfigInvalidNamingReason(ConfigReadResult result, string expectedReason)
    {
        // With several wrong fields, the first field in schema order is named
        result.Error.Should().NotBeNull();
        result.Error.Code.Should().Be(ShadeKitCodes.ConfigInvalid);
        result.Error.Message.Should().Contain(expectedReason);
        result.Error.Message.Should().NotContain("'report'");
    }

    private static ShadeKitConfig Defaults(string initializedWith)
    {
        return ShadeKitConfig.CreateDefault("0.0.0") with { InitializedWith = initializedWith };
    }

    private static RepositoryFiles CreateFiles(byte[] configContent)
    {
        var fileSystem = new MockFileSystem();
        fileSystem.AddFile(Path.Combine(RepositoryRoot, ".shadekit", "config.json"), new MockFileData(configContent));

        return new RepositoryFiles(fileSystem, RepositoryRoot);
    }
}
