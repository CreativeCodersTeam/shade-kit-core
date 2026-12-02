using System.IO.Abstractions.TestingHelpers;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;
using FakeItEasy;
using Microsoft.Extensions.Time.Testing;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Features;

public class FeatureNewIoErrorTests
{
    // The ID of the feature that "Export customers" gives at the clock of CreateTime.
    private const string NewId = "20261129-1415-export-customers";

    private const string FeatureFolder = $".shadekit/features/{NewId}";

    private const string PointerFile = ".shadekit/features/current-feature.json";

    // The content of the pointer file that names the new feature.
    private const string NewPointer = $"{{\n  \"schemaVersion\": 1,\n  \"id\": \"{NewId}\"\n}}\n";

    private static readonly string Root = MockUnixSupport.Path(@"C:\repo");

    private static readonly TimeZoneInfo PlusOneHour =
        TimeZoneInfo.CreateCustomTimeZone("ShadeKit+01:00", TimeSpan.FromHours(1), "UTC+01:00", "UTC+01:00");

    [Fact]
    [Trait("Requirement", "cli-feature-commands:AC-27")]
    [Trait("Requirement", "cli-feature-commands:FR-50")]
    public async Task CreateAsync_FeatureJsonWriteFails_ReturnsIoErrorAndRemovesFolder()
    {
        // Arrange
        var mockFileSystem = CreateInitializedRepository();
        var before = FileSystemSnapshot.Capture(mockFileSystem);
        var fileSystem = FaultyFileSystem.FailOnContentWrite(mockFileSystem, FullPath($"{FeatureFolder}/feature.json"));
        var sut = new FeatureNewService(FakeGit.InWorkTree(Root, "main"), fileSystem, FakeIssueReader.NotCalled(),
            CreateTime());

        // Act
        var envelope = await sut.CreateAsync(Request(), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Warnings.Should().BeEmpty();
        envelope.Error.Should().Be(new ShadeKitError(ShadeKitCodes.IoError,
            $"{FaultyFileSystem.FailureMessage} ({FeatureFolder}/feature.json)"));
        mockFileSystem.Directory.Exists(FullPath(FeatureFolder)).Should().BeFalse();
        FileSystemSnapshot.Capture(mockFileSystem).Should().BeEquivalentTo(before);
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-50")]
    public async Task CreateAsync_RequestWriteFails_ReturnsIoErrorAndRemovesFolder()
    {
        // Arrange
        var mockFileSystem = CreateInitializedRepository();
        var before = FileSystemSnapshot.Capture(mockFileSystem);
        var fileSystem = FaultyFileSystem.FailOnContentWrite(mockFileSystem, FullPath($"{FeatureFolder}/request.md"));
        var sut = new FeatureNewService(FakeGit.InWorkTree(Root, "main"), fileSystem, FakeIssueReader.NotCalled(),
            CreateTime());

        // Act
        var envelope = await sut.CreateAsync(Request(), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().Be(new ShadeKitError(ShadeKitCodes.IoError,
            $"{FaultyFileSystem.FailureMessage} ({FeatureFolder}/request.md)"));
        FileSystemSnapshot.Capture(mockFileSystem).Should().BeEquivalentTo(before);
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-50")]
    public async Task CreateAsync_FeatureJsonWriteFailsWithOldPointer_LeavesPointerUnchanged()
    {
        // Arrange
        var mockFileSystem = CreateInitializedRepository();
        FeatureFolders.WriteFeature(mockFileSystem, Root, "a-1");
        FeatureFolders.WritePointer(mockFileSystem, Root, "{ \"schemaVersion\": 1, \"id\": \"a-1\" }\n");
        var before = FileSystemSnapshot.Capture(mockFileSystem);
        var fileSystem = FaultyFileSystem.FailOnContentWrite(mockFileSystem, FullPath($"{FeatureFolder}/feature.json"));
        var sut = new FeatureNewService(FakeGit.InWorkTree(Root, "main"), fileSystem, FakeIssueReader.NotCalled(),
            CreateTime());

        // Act
        var envelope = await sut.CreateAsync(Request(), TestContext.Current.CancellationToken);

        // Assert
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.IoError);
        FileSystemSnapshot.Capture(mockFileSystem).Should().BeEquivalentTo(before);
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-51")]
    [Trait("Requirement", "cli-feature-commands:FR-24")]
    public async Task CreateAsync_PointerWriteAndReadFail_ReturnsOkWithPointerNotSetAndNoCurrentFeature()
    {
        // Arrange
        var mockFileSystem = CreateInitializedRepository();
        FeatureFolders.WriteFeature(mockFileSystem, Root, "a-1");
        const string oldPointer = "{ \"schemaVersion\": 1, \"id\": \"a-1\" }\n";
        FeatureFolders.WritePointer(mockFileSystem, Root, oldPointer);
        var fileSystem = FaultyFileSystem.FailOnReadAndWriteTo(mockFileSystem, FullPath(PointerFile));
        var sut = new FeatureNewService(FakeGit.InWorkTree(Root, "main"), fileSystem, FakeIssueReader.NotCalled(),
            CreateTime());

        // Act
        var envelope = await sut.CreateAsync(Request(), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Error.Should().BeNull();
        envelope.Data.Should().NotBeNull();
        envelope.Data.Id.Should().Be(NewId);
        envelope.Data.Files.Should().Equal($"{FeatureFolder}/request.md", $"{FeatureFolder}/feature.json");
        envelope.Data.Current.Should().Be(new CurrentFeatureRef(Id: null, ResolvedBy.None));
        envelope.Warnings.Should().ContainSingle()
            .Which.Should().Be(new ShadeKitWarning(ShadeKitCodes.PointerNotSet,
                $"The feature '{NewId}' was created, but {PointerFile} could not be written " +
                $"({FaultyFileSystem.FailureMessage}); run 'feature set {NewId}' to make it the current feature."));
        mockFileSystem.GetFile(FullPath($"{FeatureFolder}/request.md")).TextContents.Should().Be("Export customers\n");
        mockFileSystem.GetFile(FullPath($"{FeatureFolder}/feature.json")).TextContents
            .Should().Contain($"\"id\": \"{NewId}\"").And.EndWith("}\n");
        mockFileSystem.GetFile(FullPath(PointerFile)).TextContents.Should().Be(oldPointer);
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-51")]
    [Trait("Requirement", "cli-feature-commands:FR-24")]
    public async Task CreateAsync_BranchReadThrowsGitNotFoundAfterWrite_ReturnsOkWithoutCurrentFeature()
    {
        // Arrange
        var fileSystem = CreateInitializedRepository();
        var git = FakeGit.InWorkTree(Root, "main");
        A.CallTo(() => git.GetCurrentBranchAsync(A<string>._, A<CancellationToken>._))
            .Throws(() => new GitNotFoundException("git cannot be started"));
        var sut = new FeatureNewService(git, fileSystem, FakeIssueReader.NotCalled(), CreateTime());

        // Act
        var envelope = await sut.CreateAsync(Request(), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Error.Should().BeNull();
        envelope.Warnings.Should().BeEmpty();
        envelope.Data.Should().NotBeNull();
        envelope.Data.Id.Should().Be(NewId);
        envelope.Data.Files.Should().Equal($"{FeatureFolder}/request.md", $"{FeatureFolder}/feature.json");
        envelope.Data.Current.Should().Be(new CurrentFeatureRef(Id: null, ResolvedBy.None));
        A.CallTo(() => git.GetCurrentBranchAsync(A<string>._, A<CancellationToken>._)).MustHaveHappened();
        fileSystem.FileExists(FullPath($"{FeatureFolder}/request.md")).Should().BeTrue();
        fileSystem.FileExists(FullPath($"{FeatureFolder}/feature.json")).Should().BeTrue();
        fileSystem.GetFile(FullPath(PointerFile)).TextContents.Should().Be(NewPointer);
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-51")]
    [Trait("Requirement", "cli-feature-commands:FR-24")]
    public async Task CreateAsync_PointerReadFailsAfterWrite_ReturnsOkWithoutCurrentFeature()
    {
        // Arrange
        var mockFileSystem = CreateInitializedRepository();
        var fileSystem = FaultyFileSystem.FailOnReadOf(mockFileSystem, FullPath(PointerFile));
        var sut = new FeatureNewService(FakeGit.InWorkTree(Root, "main"), fileSystem, FakeIssueReader.NotCalled(),
            CreateTime());

        // Act
        var envelope = await sut.CreateAsync(Request(), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Error.Should().BeNull();
        envelope.Warnings.Should().BeEmpty();
        envelope.Data.Should().NotBeNull();
        envelope.Data.Id.Should().Be(NewId);
        envelope.Data.Files.Should().Equal($"{FeatureFolder}/request.md", $"{FeatureFolder}/feature.json");
        envelope.Data.Current.Should().Be(new CurrentFeatureRef(Id: null, ResolvedBy.None));
        mockFileSystem.FileExists(FullPath($"{FeatureFolder}/request.md")).Should().BeTrue();
        mockFileSystem.FileExists(FullPath($"{FeatureFolder}/feature.json")).Should().BeTrue();
        mockFileSystem.GetFile(FullPath(PointerFile)).TextContents.Should().Be(NewPointer);
    }

    private static MockFileSystem CreateInitializedRepository()
    {
        var fileSystem = new MockFileSystem();
        fileSystem.AddFile(FullPath(".shadekit/config.json"), new MockFileData("{ \"schemaVersion\": 1 }\n"));
        fileSystem.AddFile(FullPath(".shadekit/features/.gitkeep"), new MockFileData([]));

        return fileSystem;
    }

    private static FakeTimeProvider CreateTime()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 11, 29, 13, 15, 42, TimeSpan.Zero));
        time.SetLocalTimeZone(PlusOneHour);

        return time;
    }

    private static FeatureNewRequest Request()
    {
        return new FeatureNewRequest(Root, "Export customers", Title: null, Slug: null, Profile: null);
    }

    private static string FullPath(string relativePath)
    {
        return Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));
    }
}
