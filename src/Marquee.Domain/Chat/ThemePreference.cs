namespace Marquee.Domain.Chat;

public static class ThemePreference
{
    public const string Dark = "dark";

    public const string Light = "light";

    public const string StorageKey = "marquee.theme";

    public static string Resolve(string? stored, bool prefersDark)
    {
        if (stored is Dark or Light)
        {
            return stored;
        }

        return prefersDark ? Dark : Light;
    }
}
