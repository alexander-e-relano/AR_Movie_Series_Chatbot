namespace Marquee.Domain.Chat;

public static class RailPreference
{
    public const string Expanded = "expanded";

    public const string Collapsed = "collapsed";

    public const string StorageKey = "marquee.rail";

    public static bool IsCollapsed(string? stored) => stored == Collapsed;
}
