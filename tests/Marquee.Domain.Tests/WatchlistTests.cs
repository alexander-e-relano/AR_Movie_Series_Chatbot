using Marquee.Domain.Catalog;

namespace Marquee.Domain.Tests;

public class WatchlistTests
{
    [Fact]
    public void ToggleAddsRemovesAndDoesNotDuplicate()
    {
        var added = Watchlist.Add([], "quiet-room");
        Assert.Equal(["quiet-room"], added);
        var again = Watchlist.Add(added, "Quiet-Room");
        Assert.Equal(["Quiet-Room"], again);
        var both = Watchlist.Add(again, "other-room");
        Assert.Equal(["other-room", "Quiet-Room"], both);
        Assert.True(Watchlist.Contains(both, "quiet-room"));
        var removed = Watchlist.Toggle(both, "quiet-room");
        Assert.Equal(["other-room"], removed);
        Assert.Equal(["other-room"], Watchlist.Toggle(removed, " "));
    }
}
