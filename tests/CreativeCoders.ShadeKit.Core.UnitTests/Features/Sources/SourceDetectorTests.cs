using System.IO.Abstractions.TestingHelpers;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Features.Sources;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Features.Sources;

public class SourceDetectorTests
{
    private const string IssueUrl = "https://github.com/acme/shop/issues/142";

    private static readonly string CurrentDirectory = MockUnixSupport.Path(@"C:\work");

    private static readonly string RelativeFile = MockUnixSupport.Path(@"C:\work\docs\req.md");

    private static readonly string FileWithoutExtension = MockUnixSupport.Path(@"C:\work\notes");

    private static readonly string FileWithWhitespace = MockUnixSupport.Path(@"C:\work\my request.md");

    private static readonly string AbsoluteFile = MockUnixSupport.Path(@"C:\abs\req.txt");

    private static readonly string MissingAbsoluteFile = MockUnixSupport.Path(@"C:\abs\missing.md");

    private static readonly string Directory = MockUnixSupport.Path(@"C:\work\docs");

    private static readonly string DirectoryWithMdName = MockUnixSupport.Path(@"C:\work\folder.md");

    public static TheoryData<string, FeatureSourceKind?, string?, string?, string?> OrderCases =>
        new TheoryData<string, FeatureSourceKind?, string?, string?, string?>
        {
            // Step 1: a single-line http:// or https:// value is an issue URL or unsupported.
            { IssueUrl, FeatureSourceKind.Issue, null, IssueUrl, null },
            { IssueUrl + "#issuecomment-1", FeatureSourceKind.Issue, null, IssueUrl, null },
            { "HTTPS://GitHub.com/acme/shop/issues/142/", FeatureSourceKind.Issue, null, IssueUrl, null },
            { "https://example.com/x", null, null, null, ShadeKitCodes.UnsupportedSource },
            { "https://github.com/acme/shop/pull/7", null, null, null, ShadeKitCodes.UnsupportedSource },
            { "http://github.com/acme/shop/issues/142", null, null, null, ShadeKitCodes.UnsupportedSource },
            { "HTTP://example.com/req.md", null, null, null, ShadeKitCodes.UnsupportedSource },
            { "https://example.com/my request", null, null, null, ShadeKitCodes.UnsupportedSource },
            { IssueUrl + " ", null, null, null, ShadeKitCodes.UnsupportedSource },
            { "https://", null, null, null, ShadeKitCodes.UnsupportedSource },
            { "http://", null, null, null, ShadeKitCodes.UnsupportedSource },

            // Step 2: a single-line value that names an existing file or directory.
            { "docs/req.md", FeatureSourceKind.File, RelativeFile, null, null },
            { "./docs/../docs/req.md", FeatureSourceKind.File, RelativeFile, null, null },
            { AbsoluteFile, FeatureSourceKind.File, AbsoluteFile, null, null },
            { "../abs/req.txt", FeatureSourceKind.File, AbsoluteFile, null, null },
            { "notes", FeatureSourceKind.File, FileWithoutExtension, null, null },
            { "my request.md", FeatureSourceKind.File, FileWithWhitespace, null, null },
            { "docs", null, null, null, ShadeKitCodes.SourceInvalid },
            { Directory, null, null, null, ShadeKitCodes.SourceInvalid },
            { "folder.md", null, null, null, ShadeKitCodes.SourceInvalid },

            // Step 3: a single-line value without whitespace that ends in .md or .txt and does not exist.
            { "missing.md", null, null, null, ShadeKitCodes.SourceFileNotFound },
            { "MISSING.TXT", null, null, null, ShadeKitCodes.SourceFileNotFound },
            { "docs/missing.Md", null, null, null, ShadeKitCodes.SourceFileNotFound },
            { MissingAbsoluteFile, null, null, null, ShadeKitCodes.SourceFileNotFound },
            { "~/req.md", null, null, null, ShadeKitCodes.SourceFileNotFound },
            { new string('a', 5000) + ".md", null, null, null, ShadeKitCodes.SourceFileNotFound },

            // Step 4: everything else is text.
            { "missing file.md", FeatureSourceKind.Text, null, null, null },
            { "missing.markdown", FeatureSourceKind.Text, null, null, null },
            { "Login", FeatureSourceKind.Text, null, null, null },
            { "Export customers as CSV\nwith all fields", FeatureSourceKind.Text, null, null, null },
            { "Export customers\r\nas CSV", FeatureSourceKind.Text, null, null, null },
            { IssueUrl + "\nmore", FeatureSourceKind.Text, null, null, null },
            { "https://example.com/x\r\n", FeatureSourceKind.Text, null, null, null },
            { "docs/req.md\nsecond line", FeatureSourceKind.Text, null, null, null },
            { "missing.md\r", FeatureSourceKind.Text, null, null, null },
            { "httpfoo", FeatureSourceKind.Text, null, null, null },
            { "  Login  ", FeatureSourceKind.Text, null, null, null },
            { " " + IssueUrl, FeatureSourceKind.Text, null, null, null },
            { "What? <b>Export</b> | all * \"fields\"", FeatureSourceKind.Text, null, null, null },
            { "C:foo", FeatureSourceKind.Text, null, null, null },
            { string.Join(' ', Enumerable.Repeat("word", 2000)), FeatureSourceKind.Text, null, null, null },
            { new string('a', 5000), FeatureSourceKind.Text, null, null, null }
        };


    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-7")]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    [InlineData("\n")]
    [InlineData(" \r\n \t ")]
    public void Detect_EmptyOrWhitespace_ReturnsUsageError(string value)
    {
        // Arrange
        var fileSystem = CreateFileSystem();

        // Act
        var detection = SourceDetector.Detect(value, fileSystem, CurrentDirectory);

        // Assert
        detection.Error.Should().NotBeNull();
        detection.Error.Code.Should().Be(ShadeKitCodes.UsageError);
        detection.Error.Message.Should().NotBeNullOrWhiteSpace();
        detection.Kind.Should().BeNull();
        detection.FilePath.Should().BeNull();
        detection.IssueUrl.Should().BeNull();
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-7")]
    public void Detect_Null_ReturnsUsageError()
    {
        // Arrange
        var fileSystem = CreateFileSystem();

        // Act
        var detection = SourceDetector.Detect(null!, fileSystem, CurrentDirectory);

        // Assert
        (detection.Error?.Code).Should().Be(ShadeKitCodes.UsageError);
        detection.Kind.Should().BeNull();
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-8")]
    [MemberData(nameof(OrderCases))]
    public void Detect_Value_FollowsSpecifiedOrder(string value, FeatureSourceKind? expectedKind,
        string? expectedFilePath, string? expectedIssueUrl, string? expectedErrorCode)
    {
        // Arrange
        var fileSystem = CreateFileSystem();

        // Act
        var detection = SourceDetector.Detect(value, fileSystem, CurrentDirectory);

        // Assert
        detection.Kind.Should().Be(expectedKind);
        detection.FilePath.Should().Be(expectedFilePath);
        (detection.IssueUrl?.Canonical).Should().Be(expectedIssueUrl);
        (detection.Error?.Code).Should().Be(expectedErrorCode);
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-8")]
    [InlineData("https://example.com/x", "https://example.com/x")]
    [InlineData("missing.md", "missing.md")]
    [InlineData("docs", "docs")]
    public void Detect_ErrorValue_MessageNamesValue(string value, string expectedFragment)
    {
        // Arrange
        var fileSystem = CreateFileSystem();

        // Act
        var detection = SourceDetector.Detect(value, fileSystem, CurrentDirectory);

        // Assert
        detection.Error.Should().NotBeNull();
        detection.Error.Message.Should().Contain(expectedFragment);
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-8")]
    [InlineData("req\0.md", ShadeKitCodes.SourceFileNotFound)]
    [InlineData("a\0b", null)]
    public void Detect_ValueThatIsNoValidPath_DoesNotThrowAndSkipsFileCheck(string value, string? expectedErrorCode)
    {
        // Arrange
        var fileSystem = CreateFileSystem();

        // Act
        var detection = SourceDetector.Detect(value, fileSystem, CurrentDirectory);

        // Assert
        (detection.Error?.Code).Should().Be(expectedErrorCode);
        detection.FilePath.Should().BeNull();
    }

    [Fact]
    public void Detect_NullFileSystemOrCurrentDirectory_ThrowsArgumentNullException()
    {
        // Arrange
        var fileSystem = CreateFileSystem();

        // Act
        var withoutFileSystem = () => SourceDetector.Detect("text", null!, CurrentDirectory);
        var withoutDirectory = () => SourceDetector.Detect("text", fileSystem, null!);

        // Assert
        withoutFileSystem.Should().Throw<ArgumentNullException>();
        withoutDirectory.Should().Throw<ArgumentNullException>();
    }

    private static MockFileSystem CreateFileSystem()
    {
        var fileSystem = new MockFileSystem(new Dictionary<string, MockFileData>
        {
            [RelativeFile] = new MockFileData("# Request"),
            [FileWithoutExtension] = new MockFileData("notes"),
            [FileWithWhitespace] = new MockFileData("# Request"),
            [AbsoluteFile] = new MockFileData("request")
        }, CurrentDirectory);

        fileSystem.AddDirectory(Directory);
        fileSystem.AddDirectory(DirectoryWithMdName);

        return fileSystem;
    }
}
