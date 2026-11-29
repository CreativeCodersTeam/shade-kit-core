using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Output;

public class EnvelopeTests
{
    [Fact]
    [Trait("Requirement", "IF-4")]
    public void Serialize_SuccessAndFailure_MatchesEnvelopeContract()
    {
        // Arrange
        var success = Envelope<SampleData>.Success(
            new SampleData("sample"),
            [new ShadeKitWarning(ShadeKitCodes.ManagedSectionMalformed, "AGENTS.md: managed section is malformed")]);
        var failure = Envelope<SampleData>.Failure(
            new ShadeKitError(ShadeKitCodes.NotAGitRepo, "Not inside a git repository."),
            []);

        // Act
        var successJson = ShadeKitJson.Serialize(success);
        var failureJson = ShadeKitJson.Serialize(failure);

        // Assert
        successJson.Should().Be(Lf("""
            {
              "ok": true,
              "data": {
                "name": "sample"
              },
              "warnings": [
                {
                  "code": "managed-section-malformed",
                  "message": "AGENTS.md: managed section is malformed"
                }
              ],
              "error": null
            }
            """));
        failureJson.Should().Be(Lf("""
            {
              "ok": false,
              "data": null,
              "warnings": [],
              "error": {
                "code": "not-a-git-repo",
                "message": "Not inside a git repository."
              }
            }
            """));
    }

    [Fact]
    public void Success_DataAndWarnings_SetsOkAndClearsError()
    {
        // Arrange
        var data = new SampleData("sample");
        IReadOnlyList<ShadeKitWarning> warnings = [new ShadeKitWarning(ShadeKitCodes.ManagedSectionMalformed, "m")];

        // Act
        var envelope = Envelope<SampleData>.Success(data, warnings);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data.Should().BeSameAs(data);
        envelope.Warnings.Should().BeSameAs(warnings);
        envelope.Error.Should().BeNull();
    }

    [Fact]
    public void Failure_ErrorAndWarnings_ClearsOkAndData()
    {
        // Arrange
        var error = new ShadeKitError(ShadeKitCodes.IoError, "Cannot write '.shadekit/config.json'.");
        IReadOnlyList<ShadeKitWarning> warnings = [new ShadeKitWarning(ShadeKitCodes.ManagedSectionMalformed, "m")];

        // Act
        var envelope = Envelope<SampleData>.Failure(error, warnings);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Warnings.Should().BeSameAs(warnings);
        envelope.Error.Should().Be(error);
    }

    [Fact]
    public void Serialize_ObjectEnvelopeFailure_WritesNullDataAndError()
    {
        // Arrange
        var failure = Envelope<object>.Failure(new ShadeKitError(ShadeKitCodes.UsageError, "Unknown option '--x'."), []);

        // Act
        var json = ShadeKitJson.Serialize(failure);

        // Assert
        json.Should().Be(Lf("""
            {
              "ok": false,
              "data": null,
              "warnings": [],
              "error": {
                "code": "usage-error",
                "message": "Unknown option '--x'."
              }
            }
            """));
    }

    [Fact]
    public void Serialize_ObjectEnvelopeSuccess_WritesRuntimeTypeOfData()
    {
        // Arrange
        var success = Envelope<object>.Success(new SampleData("sample"), []);

        // Act
        var json = ShadeKitJson.Serialize(success);

        // Assert
        json.Should().Be(Lf("""
            {
              "ok": true,
              "data": {
                "name": "sample"
              },
              "warnings": [],
              "error": null
            }
            """));
    }

    [Fact]
    public void Success_NullData_ThrowsArgumentNullException()
    {
        // Arrange
        SampleData? data = null;

        // Act
        var act = () => Envelope<SampleData>.Success(data!, []);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("data");
    }

    [Fact]
    public void Success_NullWarnings_ThrowsArgumentNullException()
    {
        // Arrange
        IReadOnlyList<ShadeKitWarning>? warnings = null;

        // Act
        var act = () => Envelope<SampleData>.Success(new SampleData("sample"), warnings!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("warnings");
    }

    [Fact]
    public void Failure_NullError_ThrowsArgumentNullException()
    {
        // Arrange
        ShadeKitError? error = null;

        // Act
        var act = () => Envelope<SampleData>.Failure(error!, []);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("error");
    }

    [Fact]
    public void Failure_NullWarnings_ThrowsArgumentNullException()
    {
        // Arrange
        IReadOnlyList<ShadeKitWarning>? warnings = null;

        // Act
        var act = () => Envelope<SampleData>.Failure(new ShadeKitError(ShadeKitCodes.IoError, "m"), warnings!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("warnings");
    }

    private static string Lf(string expectedWithoutTrailingNewline) =>
        expectedWithoutTrailingNewline.ReplaceLineEndings("\n") + "\n";

    private sealed record SampleData(string Name);
}
