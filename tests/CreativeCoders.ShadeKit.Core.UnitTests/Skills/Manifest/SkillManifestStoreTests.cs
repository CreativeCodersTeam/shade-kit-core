using System.IO.Abstractions.TestingHelpers;
using System.Text;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Skills;
using CreativeCoders.ShadeKit.Core.Skills.Manifest;
using CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills.Manifest;

public class SkillManifestStoreTests
{
    private const string Hash = "sha256:0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    // <DIR> is the skill folder and <SKILLS> the skills folder, both as they are written in JSON.
    private const string ValidJson =
        $$$"""{"schemaVersion":1,"agents":["claude","codex"],"skills":{"shade-kit-new":[{"directory":"<DIR>","agents":["claude"],"version":"1.2.0","hash":"{{{Hash}}}","files":["SKILL.md"]}]}}""";

    private static readonly string UserFolderPath = MockUnixSupport.Path(@"C:\Users\me");

    private static readonly string ManifestPath =
        MockUnixSupport.Path(@"C:\Users\me\.shade-kit\skills-manifest.json");

    private static readonly string ClaudeSkills = MockUnixSupport.Path(@"C:\Users\me\.claude\skills");

    private static readonly string AgentsSkills = MockUnixSupport.Path(@"C:\Users\me\.agents\skills");

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-23")]
    public void Save_Manifest_WritesSpecifiedJson()
    {
        // Arrange — nothing is in the order in which the file lists it
        var fileSystem = CreateFileSystem();
        var sut = new SkillManifestStore(fileSystem, UserFolderPath);
        var manifest = new SkillManifest(
            ["copilot", "claude", "codex"],
            new Dictionary<string, IReadOnlyList<SkillManifestEntry>>
            {
                ["shade-kit-new"] =
                [
                    new SkillManifestEntry(Path.Combine(ClaudeSkills, "shade-kit-new"), ["claude"], "1.2.0", Hash,
                        ["references/a.md", "SKILL.md"]),
                    new SkillManifestEntry(Path.Combine(AgentsSkills, "shade-kit-new"), ["copilot", "codex"],
                        "1.2.0-beta.1", Hash, ["SKILL.md"])
                ],
                ["shade-kit-done"] =
                [
                    new SkillManifestEntry(Path.Combine(ClaudeSkills, "shade-kit-done"), ["claude"], "1.2.0", Hash,
                        ["SKILL.md"])
                ]
            });

        // Act
        sut.Save(manifest);

        // Assert
        var expected = $$"""
            {
              "schemaVersion": 1,
              "agents": [
                "claude",
                "codex",
                "copilot"
              ],
              "skills": {
                "shade-kit-done": [
                  {
                    "directory": "{{ToJson(Path.Combine(ClaudeSkills, "shade-kit-done"))}}",
                    "agents": [
                      "claude"
                    ],
                    "version": "1.2.0",
                    "hash": "{{Hash}}",
                    "files": [
                      "SKILL.md"
                    ]
                  }
                ],
                "shade-kit-new": [
                  {
                    "directory": "{{ToJson(Path.Combine(AgentsSkills, "shade-kit-new"))}}",
                    "agents": [
                      "codex",
                      "copilot"
                    ],
                    "version": "1.2.0-beta.1",
                    "hash": "{{Hash}}",
                    "files": [
                      "SKILL.md"
                    ]
                  },
                  {
                    "directory": "{{ToJson(Path.Combine(ClaudeSkills, "shade-kit-new"))}}",
                    "agents": [
                      "claude"
                    ],
                    "version": "1.2.0",
                    "hash": "{{Hash}}",
                    "files": [
                      "SKILL.md",
                      "references/a.md"
                    ]
                  }
                ]
              }
            }

            """;
        fileSystem.File.ReadAllBytes(ManifestPath).Should().Equal(Encoding.UTF8.GetBytes(expected));
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-11")]
    public void Save_EmptyManifest_WritesEmptyAgentsAndSkills()
    {
        // Arrange
        var fileSystem = CreateFileSystem(ValidJson);
        var sut = new SkillManifestStore(fileSystem, UserFolderPath);

        // Act
        sut.Save(SkillManifest.Empty);

        // Assert
        fileSystem.File.ReadAllText(ManifestPath).Should()
            .Be("{\n  \"schemaVersion\": 1,\n  \"agents\": [],\n  \"skills\": {}\n}\n");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-22")]
    public void Save_FailedRename_KeepsOldManifestAndNoTemporaryFile()
    {
        // Arrange
        var inner = CreateFileSystem(ValidJson);
        var before = FileSystemSnapshot.Capture(inner);
        var sut = new SkillManifestStore(FaultyFileSystem.FailOnMove(inner), UserFolderPath);

        // Act
        var act = () => sut.Save(SkillManifest.Empty);

        // Assert
        act.Should().Throw<FileOperationException>().WithMessage($"*{ManifestPath}*");
        FileSystemSnapshot.Capture(inner).Should().BeEquivalentTo(before);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-23")]
    public void Load_SavedManifest_ReturnsSameManifest()
    {
        // Arrange — two entries that name the same agent are valid while a move is not finished
        var sut = new SkillManifestStore(CreateFileSystem(), UserFolderPath);
        var manifest = new SkillManifest(
            ["claude", "codex"],
            new Dictionary<string, IReadOnlyList<SkillManifestEntry>>
            {
                ["shade-kit-new"] =
                [
                    new SkillManifestEntry(Path.Combine(AgentsSkills, "shade-kit-new"), ["claude", "codex"], "1.2.0",
                        Hash, ["SKILL.md", "references/a.md"]),
                    new SkillManifestEntry(Path.Combine(ClaudeSkills, "shade-kit-new"), ["claude"], "1.1.0", Hash,
                        ["SKILL.md"])
                ]
            });

        // Act
        sut.Save(manifest);
        var result = sut.Load();

        // Assert
        result.Error.Should().BeNull();
        result.Manifest.Should().BeEquivalentTo(manifest, options => options.WithStrictOrdering());
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-24")]
    public void Load_ManifestWithUnknownFieldsAndOtherOrder_ReturnsOrderedManifest()
    {
        // Arrange
        var json = ValidJson
            .Replace("\"schemaVersion\":1", "\"schemaVersion\":1,\"later\":{\"x\":[1]}", StringComparison.Ordinal)
            .Replace("[\"claude\",\"codex\"]", "[\"codex\",\"claude\",\"codex\"]", StringComparison.Ordinal)
            .Replace("\"version\":\"1.2.0\"", "\"version\":\"1.2.0\",\"later\":null", StringComparison.Ordinal);
        var sut = new SkillManifestStore(CreateFileSystem(json), UserFolderPath);

        // Act
        var result = sut.Load();

        // Assert
        result.Error.Should().BeNull();
        result.Manifest!.Agents.Should().Equal("claude", "codex");
        result.Manifest.Skills["shade-kit-new"].Should().ContainSingle().Which.Version.Should().Be("1.2.0");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-24")]
    public void Load_EntriesInOtherOrder_ReturnsEntriesOrderedByDirectory()
    {
        // Arrange
        var entry = ValidJson[ValidJson.IndexOf("{\"directory\"", StringComparison.Ordinal)..^3];
        var agentsFolder = ToJson(Path.Combine(AgentsSkills, "shade-kit-new"));
        var json = ValidJson.Replace(entry,
            entry + "," + entry.Replace("<DIR>", agentsFolder, StringComparison.Ordinal), StringComparison.Ordinal);
        var sut = new SkillManifestStore(CreateFileSystem(json), UserFolderPath);

        // Act
        var result = sut.Load();

        // Assert
        result.Error.Should().BeNull();
        result.Manifest!.Skills["shade-kit-new"].Select(item => item.Directory).Should().Equal(
            Path.Combine(AgentsSkills, "shade-kit-new"), Path.Combine(ClaudeSkills, "shade-kit-new"));
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-12")]
    public void Load_MissingFile_ReturnsEmptyManifest()
    {
        // Arrange
        var fileSystem = CreateFileSystem();
        var before = FileSystemSnapshot.Capture(fileSystem);
        var sut = new SkillManifestStore(fileSystem, UserFolderPath);

        // Act
        var result = sut.Load();

        // Assert
        result.Error.Should().BeNull();
        result.Manifest!.Agents.Should().BeEmpty();
        result.Manifest.Skills.Should().BeEmpty();
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
    }

    [Theory]
    // The file
    [InlineData(ValidJson, "", "not valid JSON")]
    [InlineData(ValidJson, "{", "not valid JSON")]
    [InlineData(ValidJson, "[]", "not a JSON object")]
    [InlineData(ValidJson, "null", "not a JSON object")]
    [InlineData("\"agents\":[\"claude\",\"codex\"]", "\"agents\":[\"claude\"],\"agents\":[\"claude\"]", "JSON")]
    [InlineData("\"agents\":[\"claude\",\"codex\"]", "\"agents\":[\"claude\"],\"\\ud800\":1", "JSON")]
    // schemaVersion
    [InlineData("\"schemaVersion\":1,", "", "schemaVersion")]
    [InlineData("\"schemaVersion\":1", "\"schemaVersion\":2", "schemaVersion")]
    [InlineData("\"schemaVersion\":1", "\"schemaVersion\":\"1\"", "schemaVersion")]
    [InlineData("\"schemaVersion\":1", "\"schemaVersion\":null", "schemaVersion")]
    [InlineData("\"schemaVersion\":1", "\"schemaVersion\":1.5", "schemaVersion")]
    // agents
    [InlineData("\"agents\":[\"claude\",\"codex\"],", "", "agents")]
    [InlineData("\"agents\":[\"claude\",\"codex\"]", "\"agents\":null", "agents")]
    [InlineData("\"agents\":[\"claude\",\"codex\"]", "\"agents\":\"claude\"", "agents")]
    [InlineData("\"agents\":[\"claude\",\"codex\"]", "\"agents\":[\"claude\",1]", "agents")]
    [InlineData("\"agents\":[\"claude\",\"codex\"]", "\"agents\":[\"claude\",null]", "agents")]
    [InlineData("\"agents\":[\"claude\",\"codex\"]", "\"agents\":[\"claude\",\"cursor\"]", "cursor")]
    [InlineData("\"agents\":[\"claude\",\"codex\"]", "\"agents\":[\"claude\",\"\\ud800\"]", "agents")]
    // skills
    [InlineData("\"skills\":", "\"other\":", "skills")]
    [InlineData("\"skills\":{", "\"skills\":null,\"other\":{", "skills")]
    [InlineData("\"skills\":{", "\"skills\":[],\"other\":{", "skills")]
    [InlineData("\"shade-kit-new\":[", "\"shade-kit-new\":null,\"shade-kit-x\":[", "shade-kit-new")]
    [InlineData("\"shade-kit-new\":[", "\"shade-kit-new\":[null,", "shade-kit-new")]
    [InlineData("\"shade-kit-new\":[", "\"shade-kit-new\":[1,", "shade-kit-new")]
    [InlineData("\"shade-kit-new\":", "\"other-new\":", "other-new")]
    [InlineData("\"shade-kit-new\":", "\"Shade-Kit-new\":", "Shade-Kit-new")]
    [InlineData("\"shade-kit-new\":", "\"shade-kit-New\":", "skill name 'shade-kit-New'")]
    [InlineData("\"shade-kit-new\":", "\"shade-kit-New\":[],\"shade-kit-new\":", "skill name 'shade-kit-New'")]
    [InlineData("\"shade-kit-new\":", "\"shade-kit-n\u00e9w\":", "skill name 'shade-kit-n\u00e9w'")]
    [InlineData("\"shade-kit-new\":", "\"shade-kit-new.\":", "skill name 'shade-kit-new.'")]
    [InlineData("\"shade-kit-new\":", "\"shade-kit-\":", "skill name 'shade-kit-'")]
    [InlineData("\"shade-kit-new\":", "\"shade-kit-/../../new\":", "shade-kit-/../../new")]
    [InlineData("\"shade-kit-new\":", "\"shade-kit-\\\\new\":", "shade-kit-\\new")]
    // directory
    [InlineData("\"directory\":\"<DIR>\",", "", "directory")]
    [InlineData("\"directory\":\"<DIR>\"", "\"directory\":1", "directory")]
    [InlineData("\"directory\":\"<DIR>\"", "\"directory\":null", "directory")]
    [InlineData("\"directory\":\"<DIR>\"", "\"directory\":\"\"", "directory")]
    [InlineData("\"directory\":\"<DIR>\"", "\"directory\":\"skills/shade-kit-new\"", "directory")]
    [InlineData("\"directory\":\"<DIR>\"", "\"directory\":\"<SKILLS>\\u0000/shade-kit-new\"", "directory")]
    // agents of an entry
    [InlineData("\"agents\":[\"claude\"],", "", "agents")]
    [InlineData("\"agents\":[\"claude\"]", "\"agents\":[]", "agents")]
    [InlineData("\"agents\":[\"claude\"]", "\"agents\":[null]", "agents")]
    [InlineData("\"agents\":[\"claude\"]", "\"agents\":\"claude\"", "agents")]
    [InlineData("\"agents\":[\"claude\"]", "\"agents\":[\"cursor\"]", "cursor")]
    [InlineData("\"agents\":[\"claude\"]", "\"agents\":[\"claude\",\"copilot\"]", "copilot")]
    // version
    [InlineData("\"version\":\"1.2.0\",", "", "version")]
    [InlineData("\"version\":\"1.2.0\"", "\"version\":\"\"", "version")]
    [InlineData("\"version\":\"1.2.0\"", "\"version\":1", "version")]
    // hash
    [InlineData("\"hash\":\"" + Hash + "\",", "", "hash")]
    [InlineData("\"hash\":\"sha256:", "\"hash\":\"sha512:", "hash")]
    [InlineData("\"hash\":\"sha256:0123", "\"hash\":\"sha256:012", "hash")]
    [InlineData("\"hash\":\"sha256:0123", "\"hash\":\"sha256:01234", "hash")]
    [InlineData("\"hash\":\"sha256:0123456789abcdef", "\"hash\":\"sha256:0123456789ABCDEF", "hash")]
    [InlineData("abcdef\",\"files\"", "abcdef\\n\",\"files\"", "hash")]
    // files
    [InlineData(",\"files\":[\"SKILL.md\"]", "", "files")]
    [InlineData("\"files\":[\"SKILL.md\"]", "\"files\":[]", "files")]
    [InlineData("\"files\":[\"SKILL.md\"]", "\"files\":[null]", "files")]
    [InlineData("\"files\":[\"SKILL.md\"]", "\"files\":[\"\"]", "files")]
    [InlineData("\"files\":[\"SKILL.md\"]", "\"files\":[\"/SKILL.md\"]", "files")]
    [InlineData("\"files\":[\"SKILL.md\"]", "\"files\":[\"references/\"]", "files")]
    [InlineData("\"files\":[\"SKILL.md\"]", "\"files\":[\"references//a.md\"]", "files")]
    [InlineData("\"files\":[\"SKILL.md\"]", "\"files\":[\"./SKILL.md\"]", "files")]
    [InlineData("\"files\":[\"SKILL.md\"]", "\"files\":[\"SKILL.md\",\"../other/SKILL.md\"]", "files")]
    [InlineData("\"files\":[\"SKILL.md\"]", "\"files\":[\"references\\\\..\\\\..\\\\a.md\"]", "files")]
    [InlineData("\"files\":[\"SKILL.md\"]", "\"files\":[\"SKILL.md\\u0000\"]", "files")]
    [Trait("Requirement", "cli-skill-install:FR-24")]
    public void Load_InvalidManifest_ReturnsManifestInvalid(string validPart, string invalidPart, string expectedReason)
    {
        // Arrange — every row breaks one rule of the valid manifest
        ValidJson.Should().Contain(validPart);
        var fileSystem = CreateFileSystem(ValidJson.Replace(validPart, invalidPart, StringComparison.Ordinal));
        var before = FileSystemSnapshot.Capture(fileSystem);
        var sut = new SkillManifestStore(fileSystem, UserFolderPath);

        // Act
        var result = sut.Load();

        // Assert
        result.Manifest.Should().BeNull();
        result.Error!.Code.Should().Be(ShadeKitCodes.ManifestInvalid);
        result.Error.Message.Should().StartWith($"{ManifestPath} is invalid: ");
        result.Error.Message[ManifestPath.Length..].Should().Contain(expectedReason);
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-24")]
    public void Load_ManifestWithEveryShippedSkill_ReturnsManifest()
    {
        // Arrange — a shipped skill whose name breaks the rule for names would make every later run fail
        var names = new EmbeddedSkillSource().GetSkills().Select(skill => skill.Name).Append("shade-kit-oauth2")
            .ToList();
        var sut = new SkillManifestStore(CreateFileSystem(), UserFolderPath);
        sut.Save(new SkillManifest(["claude"], names.ToDictionary(
            name => name,
            IReadOnlyList<SkillManifestEntry> (name) =>
                [new SkillManifestEntry(Path.Combine(ClaudeSkills, name), ["claude"], "1.2.0", Hash, ["SKILL.md"])])));

        // Act
        var result = sut.Load();

        // Assert
        result.Error.Should().BeNull();
        result.Manifest!.Skills.Keys.Should().BeEquivalentTo(names);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-24")]
    public void Load_ValidJsonOfTheInvalidRows_ReturnsManifest()
    {
        // Arrange — proves that the rows of the theory fail for the part they replace and for nothing else
        var sut = new SkillManifestStore(CreateFileSystem(ValidJson), UserFolderPath);

        // Act
        var result = sut.Load();

        // Assert
        result.Error.Should().BeNull();
        var entry = result.Manifest!.Skills["shade-kit-new"].Should().ContainSingle().Subject;
        entry.Directory.Should().Be(Path.Combine(ClaudeSkills, "shade-kit-new"));
        entry.Agents.Should().Equal("claude");
        entry.Hash.Should().Be(Hash);
        entry.Files.Should().Equal("SKILL.md");
    }

    [Theory]
    [InlineData("<SKILLS>/shade-kit-other")]
    [InlineData("<SKILLS>/shade-kit-New")]
    [InlineData("<SKILLS>")]
    [InlineData("<DIR>/")]
    [InlineData("<DIR>/.")]
    [InlineData("<DIR>/..")]
    [Trait("Requirement", "cli-skill-install:FR-24")]
    public void Load_DirectoryNotNamedLikeSkill_ReturnsManifestInvalid(string directory)
    {
        // Arrange
        var json = ValidJson.Replace("<DIR>", directory, StringComparison.Ordinal);
        var sut = new SkillManifestStore(CreateFileSystem(json), UserFolderPath);

        // Act
        var result = sut.Load();

        // Assert
        result.Manifest.Should().BeNull();
        result.Error!.Code.Should().Be(ShadeKitCodes.ManifestInvalid);
        result.Error.Message.Should().Contain("directory").And.Contain("shade-kit-new");
    }

    [Theory]
    [InlineData("<DIR>")]
    [InlineData("<SKILLS>/../skills/shade-kit-new")]
    [Trait("Requirement", "cli-skill-install:FR-24")]
    public void Load_DirectoryTwiceInOneSkill_ReturnsManifestInvalid(string secondDirectory)
    {
        // Arrange
        var entry = ValidJson[ValidJson.IndexOf("{\"directory\"", StringComparison.Ordinal)..^3];
        var json = ValidJson.Replace(entry,
            entry + "," + entry.Replace("<DIR>", secondDirectory, StringComparison.Ordinal), StringComparison.Ordinal);
        var sut = new SkillManifestStore(CreateFileSystem(json), UserFolderPath);

        // Act
        var result = sut.Load();

        // Assert
        result.Error!.Code.Should().Be(ShadeKitCodes.ManifestInvalid);
        result.Error.Message.Should().Contain("directory").And.Contain("more than once");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-24")]
    public void Load_InvalidUtf8_ReturnsManifestInvalid()
    {
        // Arrange
        var fileSystem = CreateFileSystem();
        fileSystem.AddFile(ManifestPath, new MockFileData([(byte)'"', 0xFF, (byte)'"']));
        var sut = new SkillManifestStore(fileSystem, UserFolderPath);

        // Act
        var result = sut.Load();

        // Assert
        result.Error!.Code.Should().Be(ShadeKitCodes.ManifestInvalid);
        result.Error.Message.Should().Contain("UTF-8");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-24")]
    public void Load_UnreadableFile_ThrowsFileOperationExceptionNamingFile()
    {
        // Arrange
        var inner = CreateFileSystem(ValidJson);
        var sut = new SkillManifestStore(FaultyFileSystem.FailOnReadOf(inner, ManifestPath), UserFolderPath);

        // Act
        var act = () => sut.Load();

        // Assert
        act.Should().Throw<FileOperationException>().WithMessage($"*{ManifestPath}*");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-24")]
    public void Load_ManifestIsFolder_ThrowsFileOperationExceptionNamingFile()
    {
        // Arrange
        var fileSystem = CreateFileSystem();
        fileSystem.AddDirectory(ManifestPath);
        var sut = new SkillManifestStore(fileSystem, UserFolderPath);

        // Act
        var act = () => sut.Load();

        // Assert
        act.Should().Throw<FileOperationException>().WithMessage($"*{ManifestPath}*");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-24")]
    public void LoadAndSave_ManifestIsLink_ThrowAndKeepLinkAndTarget()
    {
        // Arrange — a manifest that counted as missing would be replaced by the next save
        var fileSystem = CreateFileSystem();
        var target = MockUnixSupport.Path(@"C:\dotfiles\skills-manifest.json");
        fileSystem.AddFile(target, new MockFileData(ToPlatformJson(ValidJson)));
        fileSystem.AddDirectory(Path.GetDirectoryName(ManifestPath)!);
        fileSystem.File.CreateSymbolicLink(ManifestPath, target);
        var sut = new SkillManifestStore(fileSystem, UserFolderPath);

        // Act
        var load = () => sut.Load();
        var save = () => sut.Save(SkillManifest.Empty);

        // Assert
        load.Should().Throw<FileOperationException>().WithMessage($"*{ManifestPath}*");
        save.Should().Throw<FileOperationException>().WithMessage($"*{ManifestPath}*");
        fileSystem.FileInfo.New(ManifestPath).LinkTarget.Should().Be(target);
        fileSystem.File.ReadAllText(target).Should().Be(ToPlatformJson(ValidJson));
    }

    private static MockFileSystem CreateFileSystem(string? manifestJson = null)
    {
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(UserFolderPath);

        if (manifestJson is not null)
        {
            fileSystem.AddFile(ManifestPath, new MockFileData(ToPlatformJson(manifestJson)));
        }

        return fileSystem;
    }

    private static string ToPlatformJson(string json)
    {
        return json
            .Replace("<DIR>", ToJson(Path.Combine(ClaudeSkills, "shade-kit-new")), StringComparison.Ordinal)
            .Replace("<SKILLS>", ToJson(ClaudeSkills), StringComparison.Ordinal);
    }

    private static string ToJson(string path)
    {
        return path.Replace(@"\", @"\\", StringComparison.Ordinal);
    }
}
