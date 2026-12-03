using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using System.Text;
using System.Text.Json.Nodes;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Features.Sources;
using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;
using FakeItEasy;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Features;

public class FeatureStoreTests
{
    private const string NewId = "20261129-1415-csv-export";

    private static readonly string Root = MockUnixSupport.Path(@"C:\repo");

    private static readonly byte[] RequestWithBomAndCrLf = [0xEF, 0xBB, 0xBF, (byte)'A', (byte)'\r', (byte)'\n'];

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-22")]
    public void Create_NewFeature_WritesRequestAndFeatureJsonBelowFeatureFolder()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        var before = FileSystemSnapshot.Capture(fileSystem);
        var document = CreateDocument("CSV export");
        var sut = new FeatureStore(new RepositoryFiles(fileSystem, Root));

        // Act
        var writtenFiles = sut.Create(document, RequestWithBomAndCrLf);

        // Assert
        writtenFiles.Should().Equal(
            $".shadekit/features/{NewId}/request.md",
            $".shadekit/features/{NewId}/feature.json");
        fileSystem.File.ReadAllBytes(FullPath($".shadekit/features/{NewId}/request.md")).Should()
            .Equal(RequestWithBomAndCrLf);
        fileSystem.File.ReadAllBytes(FullPath($".shadekit/features/{NewId}/feature.json")).Should()
            .Equal(Utf8.StrictWithoutBom.GetBytes(ShadeKitJson.Serialize(document)));
        var after = FileSystemSnapshot.Capture(fileSystem);
        after.Keys.Except(before.Keys).Should().BeEquivalentTo(
            FullPath($".shadekit/features/{NewId}"),
            FullPath($".shadekit/features/{NewId}/request.md"),
            FullPath($".shadekit/features/{NewId}/feature.json"));
        before.Should().AllSatisfy(entry => after[entry.Key].Should().Equal(entry.Value, entry.Key));
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:NFR-4")]
    public void Create_NewFeature_WritesJsonUtf8WithoutBomIndentedWithLf()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        var sut = new FeatureStore(new RepositoryFiles(fileSystem, Root));

        // Act
        sut.Create(CreateDocument("Überblick"), RequestWithBomAndCrLf);

        // Assert
        var bytes = fileSystem.File.ReadAllBytes(FullPath($".shadekit/features/{NewId}/feature.json"));
        bytes.AsSpan().StartsWith(Encoding.UTF8.Preamble).Should().BeFalse();
        bytes.Should().NotContain((byte)'\r');
        var text = Utf8.StrictWithoutBom.GetString(bytes);
        text.Should().Contain("\"title\": \"Überblick\"");
        text.Should().StartWith("{\n  \"schemaVersion\": 1,\n");
        text.Should().Contain("\n  \"source\": {\n    \"kind\": \"text\",\n    \"value\": null\n  },\n");
        text.Should().EndWith("\n}\n").And.NotEndWith("\n\n");
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-50")]
    [InlineData(1, "request.md")]
    [InlineData(2, "feature.json")]
    public void Create_WriteFails_RemovesFolderCreatedInThisRun(int failingWriteNumber, string failingFile)
    {
        // Arrange
        var mockFileSystem = CreateInitializedRoot();
        var before = FileSystemSnapshot.Capture(mockFileSystem);
        var fileSystem = FaultyFileSystem.FailOnWrite(mockFileSystem, failingWriteNumber);
        var sut = new FeatureStore(new RepositoryFiles(fileSystem, Root));

        // Act
        var act = () => sut.Create(CreateDocument("CSV export"), RequestWithBomAndCrLf);

        // Assert
        act.Should().Throw<FileOperationException>()
            .Which.RelativePath.Should().Be($".shadekit/features/{NewId}/{failingFile}");
        mockFileSystem.Directory.Exists(FullPath($".shadekit/features/{NewId}")).Should().BeFalse();
        FileSystemSnapshot.Capture(mockFileSystem).Should().BeEquivalentTo(before);
    }

    [Fact]
    public void Create_WriteFailsInFolderThatExistedBefore_KeepsFolder()
    {
        // Arrange
        var mockFileSystem = CreateInitializedRoot();
        mockFileSystem.AddFile(FullPath($".shadekit/features/{NewId}/notes.md"), new MockFileData("notes"));
        var before = FileSystemSnapshot.Capture(mockFileSystem);
        var fileSystem = FaultyFileSystem.FailOnWrite(mockFileSystem, failingWriteNumber: 2);
        var sut = new FeatureStore(new RepositoryFiles(fileSystem, Root));

        // Act
        var act = () => sut.Create(CreateDocument("CSV export"), RequestWithBomAndCrLf);

        // Assert
        act.Should().Throw<FileOperationException>();
        mockFileSystem.File.Exists(FullPath($".shadekit/features/{NewId}/notes.md")).Should().BeTrue();
        mockFileSystem.File.Exists(FullPath($".shadekit/features/{NewId}/request.md")).Should().BeTrue();
        before.Keys.Should().AllSatisfy(path => mockFileSystem.FileExists(path).Should()
            .Be(before[path] is not null, path));
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-41")]
    [InlineData("no-feature-json", "a-1", "feature.json is missing")]
    [InlineData("broken-json", "a-1", "not valid JSON")]
    [InlineData("invalid-utf8", "a-1", "not valid UTF-8")]
    [InlineData("not-an-object", "a-1", "not a JSON object")]
    [InlineData("duplicate-field", "a-1", "not valid JSON")]
    [InlineData("schema-version-2", "a-1", "'schemaVersion'")]
    [InlineData("schema-version-string", "a-1", "'schemaVersion'")]
    [InlineData("schema-version-overflow", "a-1", "'schemaVersion'")]
    [InlineData("missing-id", "a-1", "'id' is missing")]
    [InlineData("missing-title", "a-1", "'title'")]
    [InlineData("missing-profile", "a-1", "'profile'")]
    [InlineData("missing-phase", "a-1", "'phase'")]
    [InlineData("missing-created-at", "a-1", "'createdAt' is missing")]
    [InlineData("title-not-string", "a-1", "'title'")]
    [InlineData("id-differs-from-folder", "a-1", "'id'")]
    [InlineData("unparseable-created-at", "a-1", "'createdAt' is not an ISO 8601")]
    [InlineData("folder-name-outside-id-pattern", "Bad_Name", "ID pattern")]
    [InlineData("hidden-folder", ".hidden", "ID pattern")]
    public void List_InvalidFolders_SkipsThemWithFeatureInvalidWarning(string scenario, string folder,
        string expectedReason)
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WritePointer(fileSystem, Root, """{ "schemaVersion": 1, "id": "b-2" }""");
        FeatureFolders.WriteFeature(fileSystem, Root, "b-2");
        WriteInvalidFolder(fileSystem, scenario, folder);
        var sut = new FeatureStore(new RepositoryFiles(fileSystem, Root));

        // Act
        var listing = sut.List();

        // Assert
        listing.Features.Select(feature => feature.Id).Should().Equal("b-2");
        listing.Warnings.Should().ContainSingle();
        listing.Warnings[0].Code.Should().Be(ShadeKitCodes.FeatureInvalid);
        listing.Warnings[0].Message.Should().StartWith($".shadekit/features/{folder} is not a valid feature: ")
            .And.Contain(expectedReason);
    }

    [Fact]
    public void List_ValidFeatures_ReturnsEveryFeatureWithStoredValues()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1", phase: "spec",
            issueUrl: "https://github.com/acme/shop/issues/1");
        FeatureFolders.WriteRaw(fileSystem, Root, "b-2", """
                                                          {
                                                            "schemaVersion": 1,
                                                            "id": "b-2",
                                                            "title": "B",
                                                            "profile": "bugfix",
                                                            "phase": "done",
                                                            "createdAt": "2026-11-30T08:00:00Z",
                                                            "custom": { "kept": true }
                                                          }
                                                          """);
        var sut = new FeatureStore(new RepositoryFiles(fileSystem, Root));

        // Act
        var listing = sut.List();

        // Assert
        listing.Warnings.Should().BeEmpty();
        listing.Features.Should().HaveCount(2);
        var first = listing.Features.Single(feature => feature.Id == "a-1");
        first.Title.Should().Be("Title of a-1");
        first.Profile.Should().Be("feature");
        first.Phase.Should().Be("spec");
        first.CreatedAt.Should().Be("2026-11-29T14:15:00+01:00");
        first.CreatedAtInstant.Should().Be(new DateTimeOffset(2026, 11, 29, 14, 15, 0, TimeSpan.FromHours(1)));
        first.Source.Should().Be(new FeatureSourceRecord("issue", "https://github.com/acme/shop/issues/1"));
        var second = listing.Features.Single(feature => feature.Id == "b-2");
        second.CreatedAt.Should().Be("2026-11-30T08:00:00Z");
        second.CreatedAtInstant.Should().Be(new DateTimeOffset(2026, 11, 30, 8, 0, 0, TimeSpan.Zero));
        second.Source.Should().BeNull();
        second.Content["custom"]!["kept"]!.GetValue<bool>().Should().BeTrue();
    }

    [Fact]
    public void List_FeaturesDirectoryMissing_ReturnsNoFeaturesAndNoWarnings()
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(Root);
        var sut = new FeatureStore(new RepositoryFiles(fileSystem, Root));

        // Act
        var listing = sut.List();

        // Assert
        listing.Features.Should().BeEmpty();
        listing.Warnings.Should().BeEmpty();
    }

    [Fact]
    public void Find_ValidFeature_ReturnsFound()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        var sut = new FeatureStore(new RepositoryFiles(fileSystem, Root));

        // Act
        var lookup = sut.Find("a-1");

        // Assert
        lookup.Status.Should().Be(FeatureLookupStatus.Found);
        lookup.Feature.Should().NotBeNull();
        lookup.Feature.Id.Should().Be("a-1");
    }

    [Theory]
    [InlineData("missing-1")]
    [InlineData("../x")]
    [InlineData("current-feature.json")]
    public void Find_NoFeatureFolder_ReturnsNotFound(string id)
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WritePointer(fileSystem, Root, """{ "schemaVersion": 1, "id": "a-1" }""");
        var sut = new FeatureStore(new RepositoryFiles(fileSystem, Root));

        // Act
        var lookup = sut.Find(id);

        // Assert
        lookup.Should().Be(new FeatureLookup(null, FeatureLookupStatus.NotFound));
    }

    [Fact]
    public void Find_FolderWithInvalidFeature_ReturnsInvalid()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteRaw(fileSystem, Root, "a-1", "{ broken");
        var sut = new FeatureStore(new RepositoryFiles(fileSystem, Root));

        // Act
        var lookup = sut.Find("a-1");

        // Assert
        lookup.Should().Be(new FeatureLookup(null, FeatureLookupStatus.Invalid));
    }

    [Theory]
    [InlineData("valid", true)]
    [InlineData("invalid", true)]
    [InlineData("missing", false)]
    public void FolderExists_Folder_ReturnsWhetherFolderExists(string scenario, bool expected)
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        if (scenario == "valid")
        {
            FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        }
        else if (scenario == "invalid")
        {
            fileSystem.AddDirectory(FullPath(".shadekit/features/a-1"));
        }

        var sut = new FeatureStore(new RepositoryFiles(fileSystem, Root));

        // Act
        var exists = sut.FolderExists("a-1");

        // Assert
        exists.Should().Be(expected);
    }

    [Fact]
    public void Create_ContentWriteFailsInNewFolder_RemovesFolder()
    {
        // Arrange
        var mockFileSystem = CreateInitializedRoot();
        var before = FileSystemSnapshot.Capture(mockFileSystem);
        var fileSystem = FaultyFileSystem.FailOnContentWrite(mockFileSystem,
            FullPath($".shadekit/features/{NewId}/feature.json"));
        var sut = new FeatureStore(new RepositoryFiles(fileSystem, Root));

        // Act
        var act = () => sut.Create(CreateDocument("CSV export"), RequestWithBomAndCrLf);

        // Assert
        act.Should().Throw<FileOperationException>()
            .Which.RelativePath.Should().Be($".shadekit/features/{NewId}/feature.json");
        FileSystemSnapshot.Capture(mockFileSystem).Should().BeEquivalentTo(before);
    }

    [Fact]
    public void Create_DeleteAfterFailedWriteFails_RethrowsWriteFailure()
    {
        // Arrange
        var mockFileSystem = CreateInitializedRoot();
        var failingWrites = FaultyFileSystem.FailOnWrite(mockFileSystem, failingWriteNumber: 2);
        var directory = A.Fake<IDirectory>(options => options.Wrapping(mockFileSystem.Directory));
        A.CallTo(() => directory.Delete(A<string>._, A<bool>._)).Throws(new IOException("Simulated delete failure."));
        var fileSystem = A.Fake<IFileSystem>(options => options.Wrapping(failingWrites));
        A.CallTo(() => fileSystem.Directory).Returns(directory);
        var sut = new FeatureStore(new RepositoryFiles(fileSystem, Root));

        // Act
        var act = () => sut.Create(CreateDocument("CSV export"), RequestWithBomAndCrLf);

        // Assert
        var exception = act.Should().Throw<FileOperationException>().Which;
        exception.RelativePath.Should().Be($".shadekit/features/{NewId}/feature.json");
        exception.InnerException!.Message.Should().Be(FaultyFileSystem.FailureMessage);
    }

    [Fact]
    public void Create_CalledTwiceForSameFeature_ThrowsAndKeepsFirstFeature()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        var sut = new FeatureStore(new RepositoryFiles(fileSystem, Root));
        sut.Create(CreateDocument("CSV export"), RequestWithBomAndCrLf);
        var afterFirst = FileSystemSnapshot.Capture(fileSystem);

        // Act
        var act = () => sut.Create(CreateDocument("Other title"), "other"u8.ToArray());

        // Assert
        act.Should().Throw<FileOperationException>()
            .Which.RelativePath.Should().Be($".shadekit/features/{NewId}/request.md");
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(afterFirst);
    }

    [Fact]
    public void Create_FileAtFolderPath_ThrowsAndKeepsFile()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        fileSystem.AddFile(FullPath($".shadekit/features/{NewId}"), new MockFileData("not a folder"));
        var before = FileSystemSnapshot.Capture(fileSystem);
        var sut = new FeatureStore(new RepositoryFiles(fileSystem, Root));

        // Act
        var act = () => sut.Create(CreateDocument("CSV export"), RequestWithBomAndCrLf);

        // Assert
        act.Should().Throw<FileOperationException>();
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
    }

    [Fact]
    public void List_SeveralInvalidFolders_ReturnsOneWarningPerFolder()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "b-2");
        FeatureFolders.WriteRaw(fileSystem, Root, "a-1", "{ broken");
        fileSystem.AddDirectory(FullPath(".shadekit/features/c-3"));
        var sut = new FeatureStore(new RepositoryFiles(fileSystem, Root));

        // Act
        var listing = sut.List();

        // Assert
        listing.Features.Select(feature => feature.Id).Should().Equal("b-2");
        listing.Warnings.Select(warning => warning.Message[..warning.Message.IndexOf(' ', StringComparison.Ordinal)])
            .Should().BeEquivalentTo(".shadekit/features/a-1", ".shadekit/features/c-3");
    }

    [Theory]
    [InlineData("2026-11-29T14:15:00")]
    [InlineData("2026-11-29T14:15:00.5+01:00")]
    [InlineData("2026-11-29T13:15:00Z")]
    public void List_CreatedAtInOtherIso8601Forms_AcceptsFeatureAndKeepsOriginalText(string createdAt)
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1", createdAt: createdAt);
        var sut = new FeatureStore(new RepositoryFiles(fileSystem, Root));

        // Act
        var listing = sut.List();

        // Assert
        listing.Warnings.Should().BeEmpty();
        listing.Features.Should().ContainSingle().Which.CreatedAt.Should().Be(createdAt);
    }

    [Theory]
    [InlineData("""{ "kind": "text", "value": null }""", "text", null)]
    [InlineData("""{ "kind": "file", "value": "docs/a.md" }""", "file", "docs/a.md")]
    [InlineData("""{ "kind": "text" }""", "text", null)]
    [InlineData("""{ "kind": "file", "value": 5 }""", null, null)]
    [InlineData("""{ "kind": 5, "value": null }""", null, null)]
    [InlineData("\"text\"", null, null)]
    public void List_SourceShapes_ReadsSourceOrNull(string source, string? expectedKind, string? expectedValue)
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        var json = ValidJson("a-1");
        json["source"] = JsonNode.Parse(source);
        FeatureFolders.WriteRaw(fileSystem, Root, "a-1", ShadeKitJson.Serialize(json));
        var sut = new FeatureStore(new RepositoryFiles(fileSystem, Root));

        // Act
        var listing = sut.List();

        // Assert
        var feature = listing.Features.Should().ContainSingle().Which;
        feature.Source.Should().Be(expectedKind is null ? null : new FeatureSourceRecord(expectedKind, expectedValue));
    }

    [Fact]
    public void Find_FolderWithoutFeatureJson_ReturnsInvalid()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        fileSystem.AddDirectory(FullPath(".shadekit/features/a-1"));
        var sut = new FeatureStore(new RepositoryFiles(fileSystem, Root));

        // Act
        var lookup = sut.Find("a-1");

        // Assert
        lookup.Should().Be(new FeatureLookup(null, FeatureLookupStatus.Invalid));
    }

    [Theory]
    [InlineData("../x")]
    [InlineData("")]
    public void FolderExists_IdOutsideIdPattern_ThrowsArgumentException(string invalidId)
    {
        // Arrange
        var sut = new FeatureStore(new RepositoryFiles(CreateInitializedRoot(), Root));

        // Act
        var act = () => sut.FolderExists(invalidId);

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    [Trait("Requirement", "cli-phase-commands:NFR-4")]
    public void Replace_Content_WritesUtf8WithoutBomTwoSpaceIndentAndTrailingNewline()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        var featureFile = FullPath($".shadekit/features/{NewId}/feature.json");
        fileSystem.AddFile(featureFile, new MockFileData(new string('x', 1000)));
        var content = new JsonObject
        {
            ["schemaVersion"] = 1,
            ["id"] = NewId,
            ["title"] = "Überblick",
            ["x-team"] = new JsonObject { ["name"] = "core" },
            ["completedSteps"] = new JsonArray("research", "refine"),
            ["planApproved"] = false,
            ["history"] = new JsonArray()
        };
        const string expectedText =
            "{\n" +
            "  \"schemaVersion\": 1,\n" +
            $"  \"id\": \"{NewId}\",\n" +
            "  \"title\": \"Überblick\",\n" +
            "  \"x-team\": {\n" +
            "    \"name\": \"core\"\n" +
            "  },\n" +
            "  \"completedSteps\": [\n" +
            "    \"research\",\n" +
            "    \"refine\"\n" +
            "  ],\n" +
            "  \"planApproved\": false,\n" +
            "  \"history\": []\n" +
            "}\n";
        var sut = new FeatureStore(new RepositoryFiles(fileSystem, Root));

        // Act
        sut.Replace(NewId, content);

        // Assert
        fileSystem.File.ReadAllBytes(featureFile).Should().Equal(new UTF8Encoding(false).GetBytes(expectedText));
    }

    [Fact]
    [Trait("Requirement", "cli-phase-commands:FR-11")]
    public void Replace_WriteFails_ThrowsFileOperationExceptionNamingPath()
    {
        // Arrange
        var mockFileSystem = CreateInitializedRoot();
        var featureFile = $".shadekit/features/{NewId}/feature.json";
        mockFileSystem.AddFile(FullPath(featureFile), new MockFileData("{}\n"));
        var fileSystem = FaultyFileSystem.FailOnWriteTo(mockFileSystem, FullPath(featureFile));
        var sut = new FeatureStore(new RepositoryFiles(fileSystem, Root));

        // Act
        var act = () => sut.Replace(NewId, ValidJson(NewId));

        // Assert
        var exception = act.Should().Throw<FileOperationException>().Which;
        exception.RelativePath.Should().Be(featureFile);
        exception.Message.Should().Be($"{FaultyFileSystem.FailureMessage} ({featureFile})");
        mockFileSystem.GetFile(FullPath(featureFile)).TextContents.Should().Be("{}\n");
    }

    [Fact]
    public void Replace_FeatureJsonLinkOutsideRoot_ThrowsAndKeepsTarget()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        var outsideFile = MockUnixSupport.Path(@"C:\outside\feature.json");
        fileSystem.AddFile(outsideFile, new MockFileData("outside\n"));
        fileSystem.AddDirectory(FullPath($".shadekit/features/{NewId}"));
        fileSystem.File.CreateSymbolicLink(FullPath($".shadekit/features/{NewId}/feature.json"), outsideFile);
        var sut = new FeatureStore(new RepositoryFiles(fileSystem, Root));

        // Act
        var act = () => sut.Replace(NewId, ValidJson(NewId));

        // Assert
        act.Should().Throw<FileOperationException>()
            .Which.RelativePath.Should().Be($".shadekit/features/{NewId}/feature.json");
        fileSystem.GetFile(outsideFile).TextContents.Should().Be("outside\n");
    }

    [Fact]
    public void Replace_FeatureFolderMissing_ThrowsFileOperationExceptionAndCreatesNothing()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        var before = FileSystemSnapshot.Capture(fileSystem);
        var sut = new FeatureStore(new RepositoryFiles(fileSystem, Root));

        // Act
        var act = () => sut.Replace(NewId, ValidJson(NewId));

        // Assert
        act.Should().Throw<FileOperationException>()
            .Which.RelativePath.Should().Be($".shadekit/features/{NewId}/feature.json");
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
    }

    [Theory]
    [InlineData("../x")]
    [InlineData("")]
    public void Replace_IdOutsideIdPattern_ThrowsArgumentException(string invalidId)
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        var before = FileSystemSnapshot.Capture(fileSystem);
        var sut = new FeatureStore(new RepositoryFiles(fileSystem, Root));

        // Act
        var act = () => sut.Replace(invalidId, ValidJson("a-1"));

        // Assert
        act.Should().Throw<ArgumentException>();
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
    }

    private static FeatureDocument CreateDocument(string title)
    {
        return FeatureDocument.CreateNew(NewId, title, "feature", FeatureSourceKind.Text, sourceValue: null,
            new DateTimeOffset(2026, 11, 29, 14, 15, 0, TimeSpan.FromHours(1)),
            new FeatureActor("Jane Doe", "jane@example.com"));
    }

    private static void WriteInvalidFolder(MockFileSystem fileSystem, string scenario, string folder)
    {
        switch (scenario)
        {
            case "no-feature-json":
                fileSystem.AddFile(FullPath($".shadekit/features/{folder}/request.md"), new MockFileData("A\n"));
                return;
            case "broken-json":
                FeatureFolders.WriteRaw(fileSystem, Root, folder, "{ \"schemaVersion\": 1, ");
                return;
            case "invalid-utf8":
                var parts = ValidJson(folder).ToJsonString().Split("\"A\"");
                fileSystem.AddFile(FullPath($".shadekit/features/{folder}/feature.json"),
                    new MockFileData([
                        .. Encoding.UTF8.GetBytes(parts[0] + "\""), 0xC3, 0x28,
                        .. Encoding.UTF8.GetBytes("\"" + parts[1])
                    ]));
                return;
            case "not-an-object":
                FeatureFolders.WriteRaw(fileSystem, Root, folder, "[]");
                return;
            case "duplicate-field":
                FeatureFolders.WriteRaw(fileSystem, Root, folder,
                    ValidJson(folder).ToJsonString().Replace("{", "{\"id\":\"a-1\",", StringComparison.Ordinal));
                return;
        }

        var json = ValidJson(folder);
        switch (scenario)
        {
            case "schema-version-2":
                json["schemaVersion"] = 2;
                break;
            case "schema-version-string":
                json["schemaVersion"] = "1";
                break;
            case "schema-version-overflow":
                json["schemaVersion"] = 4294967297L;
                break;
            case "missing-id":
                json.Remove("id");
                break;
            case "missing-title":
                json.Remove("title");
                break;
            case "missing-profile":
                json.Remove("profile");
                break;
            case "missing-phase":
                json.Remove("phase");
                break;
            case "missing-created-at":
                json.Remove("createdAt");
                break;
            case "title-not-string":
                json["title"] = 5;
                break;
            case "id-differs-from-folder":
                json["id"] = "b-2";
                break;
            case "unparseable-created-at":
                json["createdAt"] = "yesterday";
                break;
        }

        FeatureFolders.WriteRaw(fileSystem, Root, folder, ShadeKitJson.Serialize(json));
    }

    private static JsonObject ValidJson(string id)
    {
        return new JsonObject
        {
            ["schemaVersion"] = 1,
            ["id"] = id,
            ["title"] = "A",
            ["profile"] = "feature",
            ["phase"] = "new",
            ["createdAt"] = "2026-11-29T14:15:00+01:00"
        };
    }

    private static MockFileSystem CreateInitializedRoot()
    {
        var fileSystem = new MockFileSystem();
        fileSystem.AddFile(FullPath(".shadekit/config.json"), new MockFileData("{ \"schemaVersion\": 1 }\n"));
        fileSystem.AddFile(FullPath(".shadekit/features/.gitkeep"), new MockFileData([]));

        return fileSystem;
    }

    private static string FullPath(string relativePath)
    {
        return Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));
    }
}
