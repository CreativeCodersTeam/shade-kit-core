using System.Globalization;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Features;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Features;

public class SlugsTests
{
    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-16")]
    // Rule 1: lower case
    [InlineData("Export CSV", "export-csv")]
    // Rule 2: umlauts (also upper case) and sharp s mapped, other diacritics removed
    [InlineData("Ärger ÖL Über Maße Crème brûlée", "aerger-oel-ueber-masse-creme-brulee")]
    [InlineData("Gro\u0308\u00dfe U\u0308bersicht", "groesse-uebersicht")] // decomposed, as in macOS file names
    [InlineData("STRA\u1e9eE", "strasse")] // upper-case sharp s
    [InlineData("Ñandú Ångström", "nandu-angstroem")]
    // Rule 3: runs of other characters become one '-', leading and trailing '-' removed
    [InlineData("  --Hello,   World!! _v2_ ", "hello-world-v2")]
    [InlineData("Login \U0001F600 SSO", "login-sso")]
    // Rule 4: cut at 40 inside a word moves back to the last '-' before it
    [InlineData("abcdefghij abcdefghij abcdefghij abcdefghij", "abcdefghij-abcdefghij-abcdefghij")]
    // Rule 5: an empty result becomes 'feature'
    [InlineData("!!!", "feature")]
    [InlineData("Привет мир", "feature")]
    [InlineData("", "feature")]
    [InlineData("   ", "feature")]
    public void FromTitle_Title_AppliesSlugRules(string title, string expected)
    {
        // Act
        var result = Slugs.FromTitle(title);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:AC-9")]
    [InlineData("Größe & Übersicht: Kunden-Export (v2)", "groesse-uebersicht-kunden-export-v2")]
    [InlineData("!!!", "feature")]
    [InlineData("Export all customer records as CSV including full address data",
        "export-all-customer-records-as-csv")]
    public void FromTitle_UmlautsPunctuationAndLongTitles_ReturnExpectedSlugs(string title, string expected)
    {
        // Act
        var result = Slugs.FromTitle(title);

        // Assert
        result.Should().Be(expected);
        Slugs.IsValid(result).Should().BeTrue();
    }

    [Theory]
    // The cut falls exactly before a '-': the word is complete and stays.
    [InlineData("aaaaaaaaa bbbbbbbbb ccccccccc dddddddddd eeee", "aaaaaaaaa-bbbbbbbbb-ccccccccc-dddddddddd")]
    // The cut falls exactly after a '-': the trailing '-' is removed.
    [InlineData("Export all customer records as CSV with full address data",
        "export-all-customer-records-as-csv-with")]
    // One word longer than 40 characters has no '-' to move back to.
    [InlineData("abcdefghijabcdefghijabcdefghijabcdefghijabcdefghij", "abcdefghijabcdefghijabcdefghijabcdefghij")]
    // The title has 40 characters, but the umlaut mapping makes the slug longer than 40.
    [InlineData("Übergröße für Außenmaße der Kühlschränke", "uebergroesse-fuer-aussenmasse-der")]
    // Exactly 40 characters stay unchanged.
    [InlineData("abcdefghij abcdefghij abcdefghij abcdefg", "abcdefghij-abcdefghij-abcdefghij-abcdefg")]
    public void FromTitle_LongTitleAtWordBoundaries_CutsAsSpecified(string title, string expected)
    {
        // Act
        var result = Slugs.FromTitle(title);

        // Assert
        result.Should().Be(expected);
        result.Length.Should().BeLessThanOrEqualTo(Slugs.MaxLength);
    }

    [Fact]
    public void FromTitle_TurkishCurrentCulture_LowersInvariantly()
    {
        // Arrange
        var originalCulture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("tr-TR");

        try
        {
            // Act
            var result = Slugs.FromTitle("INFO Liste");

            // Assert
            result.Should().Be("info-liste");
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Fact]
    public void FromTitle_Null_ThrowsArgumentNullException()
    {
        // Act
        var act = () => Slugs.FromTitle(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("title");
    }

    [Theory]
    [InlineData("sso-login", true)]
    [InlineData("abcdefghij-abcdefghij-abcdefghij-abcdefg", true)]
    [InlineData("abcdefghij-abcdefghij-abcdefghij-abcdefgh", false)]
    [InlineData("SSO Login", false)]
    [InlineData("../x", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsValid_Value_ChecksIdPatternAndMaxLength(string? slug, bool expected)
    {
        // Act
        var result = Slugs.IsValid(slug);

        // Assert
        result.Should().Be(expected);
    }
}
