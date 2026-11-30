using System.IO.Abstractions.TestingHelpers;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Features;

public class CurrentFeaturePointerTests
{
    private static readonly string Root = MockUnixSupport.Path(@"C:\repo");

    private static readonly string PointerPath =
        MockUnixSupport.Path(@"C:\repo\.shadekit\features\current-feature.json");

    [Fact]
    public void Read_NoPointerFile_ReturnsNoIdAndNoWarning()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();

        // Act
        var pointer = CurrentFeaturePointer.Read(new RepositoryFiles(fileSystem, Root));

        // Assert
        pointer.Should().Be(new PointerRead(null, null));
    }

    [Fact]
    public void Read_ValidPointerToMissingFeature_ReturnsIdWithoutWarning()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WritePointer(fileSystem, Root, """{ "schemaVersion": 1, "id": "gh-142-login-sso" }""");

        // Act
        var pointer = CurrentFeaturePointer.Read(new RepositoryFiles(fileSystem, Root));

        // Assert
        pointer.Should().Be(new PointerRead("gh-142-login-sso", null));
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ broken")]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("""{ "id": "a-1" }""")]
    [InlineData("""{ "schemaVersion": 2, "id": "a-1" }""")]
    [InlineData("""{ "schemaVersion": "1", "id": "a-1" }""")]
    [InlineData("""{ "schemaVersion": 1 }""")]
    [InlineData("""{ "schemaVersion": 1, "id": 5 }""")]
    [InlineData("""{ "schemaVersion": 1, "id": "../x" }""")]
    [InlineData("""{ "schemaVersion": 1, "id": "Upper" }""")]
    [InlineData("""{ "schemaVersion": 1, "id": "a-1", "id": "b-2" }""")]
    public void Read_InvalidPointer_ReturnsPointerInvalidWarning(string content)
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WritePointer(fileSystem, Root, content);

        // Act
        var pointer = CurrentFeaturePointer.Read(new RepositoryFiles(fileSystem, Root));

        // Assert
        pointer.Id.Should().BeNull();
        pointer.Warning.Should().NotBeNull();
        pointer.Warning.Code.Should().Be(ShadeKitCodes.PointerInvalid);
        pointer.Warning.Message.Should().Contain(".shadekit/features/current-feature.json");
    }

    [Fact]
    public void Read_InvalidUtf8_ReturnsPointerInvalidWarning()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        fileSystem.AddFile(PointerPath,
            new MockFileData([.. "{ \"schemaVersion\": 1, \"id\": \"a"u8, 0xC3, 0x28, .. "\" }"u8]));

        // Act
        var pointer = CurrentFeaturePointer.Read(new RepositoryFiles(fileSystem, Root));

        // Assert
        pointer.Id.Should().BeNull();
        pointer.Warning.Should().NotBeNull();
        pointer.Warning.Code.Should().Be(ShadeKitCodes.PointerInvalid);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Write_Id_WritesPointerJson(bool pointerExists)
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        if (pointerExists)
        {
            FeatureFolders.WritePointer(fileSystem, Root, """{ "schemaVersion": 1, "id": "old-1" }""");
        }

        var files = new RepositoryFiles(fileSystem, Root);

        // Act
        CurrentFeaturePointer.Write(files, "a-1");

        // Assert
        fileSystem.File.ReadAllBytes(PointerPath).Should()
            .Equal("{\n  \"schemaVersion\": 1,\n  \"id\": \"a-1\"\n}\n"u8.ToArray());
        CurrentFeaturePointer.Read(files).Should().Be(new PointerRead("a-1", null));
    }

    [Theory]
    [InlineData("../x")]
    [InlineData("")]
    public void Write_IdOutsideIdPattern_ThrowsArgumentException(string invalidId)
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();

        // Act
        var act = () => CurrentFeaturePointer.Write(new RepositoryFiles(fileSystem, Root), invalidId);

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("id");
        fileSystem.File.Exists(PointerPath).Should().BeFalse();
    }

    [Fact]
    public void Write_PointerIsLinkOutsideRoot_ThrowsAndLeavesTargetUnchanged()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        var outsideFile = MockUnixSupport.Path(@"C:\outside\pointer.json");
        fileSystem.AddFile(outsideFile, new MockFileData("outside"));
        fileSystem.File.CreateSymbolicLink(PointerPath, outsideFile);

        // Act
        var act = () => CurrentFeaturePointer.Write(new RepositoryFiles(fileSystem, Root), "a-1");

        // Assert
        act.Should().Throw<FileOperationException>()
            .Which.RelativePath.Should().Be(".shadekit/features/current-feature.json");
        fileSystem.File.ReadAllText(outsideFile).Should().Be("outside");
    }

    [Fact]
    public void Write_WriteFails_ThrowsFileOperationExceptionNamingPointer()
    {
        // Arrange
        var fileSystem = FaultyFileSystem.FailOnWrite(CreateInitializedRoot(), failingWriteNumber: 1);

        // Act
        var act = () => CurrentFeaturePointer.Write(new RepositoryFiles(fileSystem, Root), "a-1");

        // Assert
        act.Should().Throw<FileOperationException>()
            .Which.RelativePath.Should().Be(".shadekit/features/current-feature.json");
    }

    private static MockFileSystem CreateInitializedRoot()
    {
        var fileSystem = new MockFileSystem();
        fileSystem.AddFile(MockUnixSupport.Path(@"C:\repo\.shadekit\features\.gitkeep"), new MockFileData([]));

        return fileSystem;
    }
}
