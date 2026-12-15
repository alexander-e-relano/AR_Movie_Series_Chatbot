using Marquee.Domain.Catalog;

namespace Marquee.Domain.Chat;

public static class MemeBank
{
    public static readonly IReadOnlyList<MemeLine> All =
    [
        new("You know, I'm something of a scientist myself.", "Spider-Man (2002)", "Green Goblin"),
        new("With great power comes great responsibility.", "Spider-Man (2002)", "Uncle Ben"),
        new("Here's looking at you, kid.", "Casablanca", "Rick Blaine"),
        new("May the Force be with you.", "Star Wars", null),
        new("I'll be back.", "The Terminator", null),
        new("You can't handle the truth!", "A Few Good Men", "Colonel Jessup"),
        new("To infinity and beyond!", "Toy Story", "Buzz Lightyear"),
        new("Just keep swimming.", "Finding Nemo", "Dory"),
        new("You talkin' to me?", "Taxi Driver", "Travis Bickle"),
        new("Houston, we've had a problem.", "Apollo 13", "Jim Lovell"),
        new("One does not simply walk into Mordor.", "The Lord of the Rings: The Fellowship of the Ring", "Boromir"),
        new("Winter is coming.", "Game of Thrones", null),
        new("How you doin'?", "Friends", "Joey Tribbiani"),
        new("This is the way.", "The Mandalorian", null),
        new("Why so serious?", "The Dark Knight", "The Joker"),
        new("You're gonna need a bigger boat.", "Jaws", "Chief Brody"),
        new("There's no place like home.", "The Wizard of Oz", "Dorothy Gale"),
        new("I'm the king of the world!", "Titanic", "Jack Dawson"),
        new("Life was like a box of chocolates. You never know what you're gonna get.", "Forrest Gump", "Forrest Gump"),
        new("E.T. phone home.", "E.T. the Extra-Terrestrial", "E.T."),
        new("You're killin' me, Smalls.", "The Sandlot", "Ham Porter"),
        new("That's what she said.", "The Office", "Michael Scott"),
        new("D'oh!", "The Simpsons", "Homer Simpson"),
        new("Live long and prosper.", "Star Trek", null),
        new("I feel the need — the need for speed!", "Top Gun", "Maverick and Goose"),
        new("I volunteer as tribute!", "The Hunger Games", "Katniss Everdeen"),
        new("The first rule of Fight Club is you do not talk about Fight Club.", "Fight Club", null),
        new("I am Groot.", "Guardians of the Galaxy", "Groot"),
        new("Wax on, wax off.", "The Karate Kid", "Mr. Miyagi"),
        new("As if!", "Clueless", "Cher Horowitz"),
        new("I'll have what she's having.", "When Harry Met Sally...", null),
        new("I'm gonna make him an offer he can't refuse.", "The Godfather", "Don Vito Corleone"),
        new("You mustn't be afraid to dream a little bigger, darling.", "Inception", "Eames"),
        new("Wubba lubba dub dub!", "Rick and Morty", "Rick Sanchez")
    ];

    public static IReadOnlyList<MemeLine> LinesFor(string? title, IEnumerable<string>? aliases = null)
    {
        var names = new List<string>();
        if (!string.IsNullOrWhiteSpace(title))
        {
            names.Add(title);
        }

        if (aliases is not null)
        {
            names.AddRange(aliases.Where(alias => !string.IsNullOrWhiteSpace(alias)));
        }

        return All.Where(line => names.Any(name => Matches(name, line.Work))).ToArray();
    }

    public static MemeLine? ForWork(string? query) =>
        string.IsNullOrWhiteSpace(query) ? null : LinesFor(query).FirstOrDefault();

    public static MemeLine Pick(Random random) => All[random.Next(All.Count)];

    public static string Format(MemeLine line)
    {
        var speaker = string.IsNullOrWhiteSpace(line.Speaker) ? "" : $"{line.Speaker}, ";
        return $"\"{line.Quote}\" — {speaker}{line.Work}.";
    }

    private static bool Matches(string query, string work)
    {
        var left = TitleSearch.Key(query);
        var right = TitleSearch.Key(work);
        if (left.Length < 2 || right.Length == 0)
        {
            return false;
        }

        return left == right || right.StartsWith(left + " ", StringComparison.Ordinal) || left.StartsWith(right + " ", StringComparison.Ordinal);
    }
}
