using System.Globalization;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Features;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Features;

public class FeatureIdsTests
{
    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-6")]
    [InlineData("a", true)]
    [InlineData("abc", true)]
    [InlineData("a1-b2", true)]
    [InlineData("gh-142-login-sso", true)]
    [InlineData("20261129-1415-export-customers-as-csv", true)]
    [InlineData("-abc", false)]
    [InlineData("abc-", false)]
    [InlineData("a--b", false)]
    [InlineData("SSO-login", false)]
    [InlineData("sso login", false)]
    [InlineData("sso_login", false)]
    [InlineData("sso.login", false)]
    [InlineData("grösse", false)]
    [InlineData("\uff11", false)]
    [InlineData("abc\n", false)]
    [InlineData("\nabc", false)]
    [InlineData(" abc", false)]
    [InlineData(null, false)]
    public void IsValid_Value_MatchesIdPattern(string? value, bool expected)
    {
        // Act
        var result = FeatureIds.IsValid(value);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:NFR-7")]
    [InlineData("..")]
    [InlineData(".")]
    [InlineData("../x")]
    [InlineData("x/../y")]
    [InlineData("a/b")]
    [InlineData(@"a\b")]
    [InlineData("/abs")]
    [InlineData(@"C:\x")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Abc")]
    [InlineData("ABC")]
    public void IsValid_PathTraversalValues_ReturnsFalse(string value)
    {
        // Act
        var result = FeatureIds.IsValid(value);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-17")]
    public void ForIssueAndForTimestamp_Input_ComposeSpecifiedFormat()
    {
        // Arrange
        var localTime = new DateTimeOffset(2026, 11, 29, 14, 15, 59, TimeSpan.FromHours(1));
        var earlyLocalTime = new DateTimeOffset(2026, 1, 5, 9, 7, 0, TimeSpan.FromHours(-8));
        var midnight = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        // Act
        var issueId = FeatureIds.ForIssue("gh", 142, "login-sso");
        var timestampId = FeatureIds.ForTimestamp(localTime, "export-customers-as-csv");
        var paddedTimestampId = FeatureIds.ForTimestamp(earlyLocalTime, "csv-export");
        var midnightId = FeatureIds.ForTimestamp(midnight, "x");
        var firstIssueId = FeatureIds.ForIssue("gh", 1, "x");

        // Assert
        issueId.Should().Be("gh-142-login-sso");
        timestampId.Should().Be("20261129-1415-export-customers-as-csv");
        paddedTimestampId.Should().Be("20260105-0907-csv-export");
        midnightId.Should().Be("20260101-0000-x");
        firstIssueId.Should().Be("gh-1-x");
    }

    [Fact]
    public void ForTimestamp_OffsetOtherThanUtc_UsesClockTimeOfValueWithoutConversion()
    {
        // Arrange
        var localTime = new DateTimeOffset(2026, 11, 29, 23, 45, 0, TimeSpan.FromHours(9));

        // Act
        var result = FeatureIds.ForTimestamp(localTime, "x");

        // Assert
        result.Should().Be("20261129-2345-x");
    }

    [Fact]
    public void ForIssueAndForTimestamp_NonGregorianCurrentCulture_UseInvariantFormat()
    {
        // Arrange
        var originalCulture = CultureInfo.CurrentCulture;
        var localTime = new DateTimeOffset(2026, 11, 29, 14, 15, 0, TimeSpan.Zero);
        // th-TH formats dates with the Thai Buddhist calendar (year 2569 for 2026) by default.
        CultureInfo.CurrentCulture = new CultureInfo("th-TH");

        try
        {
            // Act
            var timestampId = FeatureIds.ForTimestamp(localTime, "x");
            var issueId = FeatureIds.ForIssue("gh", 1234, "x");

            // Assert
            timestampId.Should().Be("20261129-1415-x");
            issueId.Should().Be("gh-1234-x");
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ForIssue_NonPositiveNumber_ThrowsArgumentOutOfRangeException(int number)
    {
        // Act
        var act = () => FeatureIds.ForIssue("gh", number, "x");

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName(nameof(number));
    }

    [Fact]
    public void ForIssue_NullPrefixOrSlug_ThrowsArgumentNullException()
    {
        // Act
        var nullPrefix = () => FeatureIds.ForIssue(null!, 1, "x");
        var nullSlug = () => FeatureIds.ForIssue("gh", 1, null!);

        // Assert
        nullPrefix.Should().Throw<ArgumentNullException>().WithParameterName("prefix");
        nullSlug.Should().Throw<ArgumentNullException>().WithParameterName("slug");
    }

    [Fact]
    public void ForTimestamp_NullSlug_ThrowsArgumentNullException()
    {
        // Act
        var act = () => FeatureIds.ForTimestamp(DateTimeOffset.UnixEpoch, null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("slug");
    }
}
