using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using System.Text;
using AwesomeAssertions;
using FakeItEasy;
using CreativeCoders.ShadeKit.Core.Features.Sources;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Features.Sources;

public class FileSourceReaderTests
{
    private const int OneMebibyte = 1024 * 1024;

    private static readonly string SourcePath = MockUnixSupport.Path(@"C:\work\docs\req.md");

    private static readonly byte[] Bom = [0xEF, 0xBB, 0xBF];

    public static TheoryData<byte[]> InvalidContents => new TheoryData<byte[]>
    {
        // One byte above the limit.
        Enumerable.Repeat((byte)'a', OneMebibyte + 1).ToArray(),
        // A byte that never occurs in UTF-8.
        Bytes(0x61, 0xFF, 0x62),
        // A truncated multi-byte sequence at the end.
        Bytes(0x61, 0xE2, 0x82),
        // An overlong encoding of '/'.
        Bytes(0xC0, 0xAF),
        // An encoded surrogate (CESU-8), which UTF-8 does not allow.
        Bytes(0xED, 0xA0, 0x80),
        // A valid BOM does not make invalid content valid.
        Bytes(0xEF, 0xBB, 0xBF, 0x61, 0xFF)
    };

    public static TheoryData<byte[], string> ValidContents => new TheoryData<byte[], string>
    {
        { Encoding.UTF8.GetBytes("# Login with SSO\nbody\n"), "# Login with SSO\nbody\n" },
        { [..Bom, ..Encoding.UTF8.GetBytes("# Login with SSO\r\nbody")], "# Login with SSO\r\nbody" },
        { Encoding.UTF8.GetBytes("Grüße 😀\r\n"), "Grüße 😀\r\n" },
        { Bom, "" },
        { Bytes(), "" }
    };

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-9")]
    [MemberData(nameof(InvalidContents))]
    public void Read_TooLargeOrInvalidUtf8_ReturnsSourceInvalid(byte[] content)
    {
        // Arrange
        var fileSystem = CreateFileSystem(content);

        // Act
        var result = FileSourceReader.Read(fileSystem, SourcePath);

        // Assert
        result.Error.Should().NotBeNull();
        result.Error.Code.Should().Be(ShadeKitCodes.SourceInvalid);
        result.Error.Message.Should().Contain(SourcePath);
        result.Content.Should().BeNull();
        result.Text.Should().BeNull();
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-9")]
    public void Read_ExactlyMaxSize_ReturnsContent()
    {
        // Arrange
        var content = Enumerable.Repeat((byte)'a', OneMebibyte).ToArray();
        var fileSystem = CreateFileSystem(content);

        // Act
        var result = FileSourceReader.Read(fileSystem, SourcePath);

        // Assert
        FileSourceReader.MaxSize.Should().Be(OneMebibyte);
        result.Error.Should().BeNull();
        result.Content.Should().Equal(content);
        result.Text.Should().HaveLength(OneMebibyte);
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-12")]
    [MemberData(nameof(ValidContents))]
    public void Read_ValidFile_ReturnsExactBytesIncludingBom(byte[] content, string expectedText)
    {
        // Arrange
        var fileSystem = CreateFileSystem(content);

        // Act
        var result = FileSourceReader.Read(fileSystem, SourcePath);

        // Assert
        result.Error.Should().BeNull();
        result.Content.Should().Equal(content);
        result.Text.Should().Be(expectedText);
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-9")]
    public void Read_MaxSizeIncludingBom_ReturnsContent()
    {
        // Arrange
        byte[] content = [..Bom, ..Enumerable.Repeat((byte)'a', OneMebibyte - Bom.Length)];
        var fileSystem = CreateFileSystem(content);

        // Act
        var result = FileSourceReader.Read(fileSystem, SourcePath);

        // Assert
        result.Error.Should().BeNull();
        result.Content.Should().Equal(content);
        result.Text.Should().HaveLength(OneMebibyte - Bom.Length);
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-9")]
    [InlineData(OneMebibyte - 2)]
    [InlineData(2 * OneMebibyte)]
    public void Read_BomOrFarAboveLimit_ReturnsSizeErrorBeforeEncodingCheck(int contentLength)
    {
        // Arrange: the BOM counts toward the limit, and the last byte is invalid UTF-8.
        byte[] content = [..Bom, ..Enumerable.Repeat((byte)'a', contentLength - 1), 0xFF];
        var fileSystem = CreateFileSystem(content);

        // Act
        var result = FileSourceReader.Read(fileSystem, SourcePath);

        // Assert
        result.Error.Should().NotBeNull();
        result.Error.Code.Should().Be(ShadeKitCodes.SourceInvalid);
        result.Error.Message.Should().Contain("larger than");
    }

    [Fact]
    public void Read_AccessDenied_ReturnsIoErrorNamingPath()
    {
        // Arrange: MockFileSystem opens a directory as an empty stream, the real file system denies access.
        var fileSystem = A.Fake<IFileSystem>();
        A.CallTo(() => fileSystem.File.OpenRead(SourcePath)).Throws(new UnauthorizedAccessException("Access denied."));

        // Act
        var result = FileSourceReader.Read(fileSystem, SourcePath);

        // Assert
        (result.Error?.Code).Should().Be(ShadeKitCodes.IoError);
        result.Error?.Message.Should().Contain(SourcePath);
    }

    [Fact]
    public void Read_FileCannotBeRead_ReturnsIoErrorNamingPath()
    {
        // Arrange
        var fileSystem = new MockFileSystem();

        // Act
        var result = FileSourceReader.Read(fileSystem, SourcePath);

        // Assert
        result.Error.Should().NotBeNull();
        result.Error.Code.Should().Be(ShadeKitCodes.IoError);
        result.Error.Message.Should().Contain(SourcePath);
        result.Content.Should().BeNull();
        result.Text.Should().BeNull();
    }

    [Fact]
    public void Read_NullArgument_ThrowsArgumentNullException()
    {
        // Arrange
        var fileSystem = new MockFileSystem();

        // Act
        var withoutFileSystem = () => FileSourceReader.Read(null!, SourcePath);
        var withoutPath = () => FileSourceReader.Read(fileSystem, null!);

        // Assert
        withoutFileSystem.Should().Throw<ArgumentNullException>();
        withoutPath.Should().Throw<ArgumentNullException>();
    }

    private static byte[] Bytes(params byte[] values)
    {
        return values;
    }

    private static MockFileSystem CreateFileSystem(byte[] content)
    {
        return new MockFileSystem(new Dictionary<string, MockFileData>
        {
            [SourcePath] = new MockFileData(content)
        });
    }
}
