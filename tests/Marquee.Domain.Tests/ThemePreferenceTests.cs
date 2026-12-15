using Marquee.Domain.Chat;

namespace Marquee.Domain.Tests;

public class ThemePreferenceTests
{
    [Theory]
    [InlineData("dark", true, "dark")]
    [InlineData("dark", false, "dark")]
    [InlineData("light", true, "light")]
    [InlineData("light", false, "light")]
    public void StoredChoiceWins(string stored, bool prefersDark, string expected)
    {
        Assert.Equal(expected, ThemePreference.Resolve(stored, prefersDark));
    }

    [Theory]
    [InlineData(null, true, "dark")]
    [InlineData(null, false, "light")]
    [InlineData("", true, "dark")]
    [InlineData("sepia", false, "light")]
    [InlineData("Dark", true, "dark")]
    public void MissingOrInvalidStoredValueUsesTheSystemScheme(string? stored, bool prefersDark, string expected)
    {
        Assert.Equal(expected, ThemePreference.Resolve(stored, prefersDark));
    }
}
