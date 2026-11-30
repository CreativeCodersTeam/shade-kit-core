using System.IO.Abstractions.TestingHelpers;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;
using Microsoft.Extensions.Time.Testing;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Features;

public class FeaturePointerIoErrorTests
{
    // The ID of the feature that "Export customers" gives at the clock of CreateTime.
    private const string NewId = "20261129-1415-export-customers";

    private const string FeatureFolder = $".shadekit/features/{NewId}";

    private const string PointerFile = ".shadekit/features/current-feature.json";

    private static readonly string Root = MockUnixSupport.Path(@"C:\repo");

    private static readonly TimeZoneInfo PlusOneHour =
        TimeZoneInfo.CreateCustomTimeZone("ShadeKit+01:00", TimeSpan.FromHours(1), "UTC+01:00", "UTC+01:00");

    [Fact]
    [Trait("Requirement", "cli-feature-commands:AC-28")]
    [Trait("Requirement", "cli-feature-commands:FR-51")]
    public async Task NewAndSet_PointerWriteFails_NewWarnsAndSetFailsWithIoError()
    {
        // Arrange
        var mockFileSystem = CreateInitializedRepository();
        var fileSystem = FaultyFileSystem.FailOnWriteTo(mockFileSystem, FullPath(PointerFile));
        var git = FakeGit.InWorkTree(Root, "main");
        var newService = new FeatureNewService(git, fileSystem, FakeIssueReader.NotCalled(), CreateTime());
        var setService = new FeatureCurrentService(git, fileSystem);

        // Act
        var created = await newService.CreateAsync(
            new FeatureNewRequest(Root, "Export customers", Title: null, Slug: null, Profile: null),
            TestContext.Current.CancellationToken);
        var afterNew = FileSystemSnapshot.Capture(mockFileSystem);
        var set = await setService.SetAsync(new FeatureSetRequest(Root, NewId), TestContext.Current.CancellationToken);

        // Assert
        created.Ok.Should().BeTrue();
        created.Error.Should().BeNull();
        created.Data.Should().NotBeNull();
        created.Data.Id.Should().Be(NewId);
        created.Data.Files.Should().Equal($"{FeatureFolder}/request.md", $"{FeatureFolder}/feature.json");
        created.Warnings.Select(warning => warning.Code).Should().Equal(ShadeKitCodes.PointerNotSet);
        mockFileSystem.GetFile(FullPath($"{FeatureFolder}/request.md")).TextContents
            .Should().Be("Export customers\n");
        mockFileSystem.GetFile(FullPath($"{FeatureFolder}/feature.json")).TextContents
            .Should().Contain($"\"id\": \"{NewId}\"").And.EndWith("}\n");
        mockFileSystem.FileExists(FullPath(PointerFile)).Should().BeFalse();
        set.Ok.Should().BeFalse();
        set.Data.Should().BeNull();
        set.Warnings.Should().BeEmpty();
        set.Error.Should().Be(new ShadeKitError(ShadeKitCodes.IoError,
            $"{FaultyFileSystem.FailureMessage} ({PointerFile})"));
        FileSystemSnapshot.Capture(mockFileSystem).Should().BeEquivalentTo(afterNew);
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

    private static string FullPath(string relativePath)
    {
        return Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));
    }
}
