using Marquee.Domain.Chat;

namespace Marquee.Domain.Tests;

public class RailPreferenceTests
{
    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("expanded", false)]
    [InlineData("open", false)]
    [InlineData("Collapsed", false)]
    [InlineData("collapsed", true)]
    public void OnlyAnExplicitCollapsedValueClosesTheRail(string? stored, bool collapsed)
    {
        Assert.Equal(collapsed, RailPreference.IsCollapsed(stored));
    }
}
