using Marquee.Domain.Catalog;

namespace Marquee.Domain.Chat;

public static class MemeBank
{
    public static readonly IReadOnlyList<MemeLine> All =
    [
        Clip("To infinity and beyond!", "Toy Story", "Buzz Lightyear", "12R2bKfxceemNq"),
        Clip("Here's looking at you, kid.", "Casablanca", "Rick Blaine", "Ba7aZw3OySb3G"),
        Clip("May the Force be with you.", "Star Wars", null, "BbMnUoWV7mR4k"),
        Clip("Just keep swimming.", "Finding Nemo", "Dory", "14cpLJ4enIIXJK"),
        Clip("You're gonna need a bigger boat.", "Jaws", "Chief Brody", "57x4ApyRzkI1y"),
        Clip("E.T. phone home.", "E.T. the Extra-Terrestrial", "E.T.", "gHcPh3ehbRGik"),
        Clip("You're killin' me, Smalls.", "The Sandlot", "Ham Porter", "RirBJ9VyVwVRS"),
        Clip("Wax on, wax off.", "The Karate Kid", "Mr. Miyagi", "J2xkAW1E8kvyE"),
        Clip("D'oh!", "The Simpsons", "Homer Simpson", "xT5LMzIK1AdZJ4cYW4"),
        Clip("I feel the need — the need for speed!", "Top Gun", "Maverick and Goose", "26vUzl3ufQxx9dims"),
        Clip("Live long and prosper.", "Star Trek", null, "OnaeKPINiSX6qBPQ2V"),
        Text("You know, I'm something of a scientist myself.", "Spider-Man (2002)", "Green Goblin"),
        Text("With great power comes great responsibility.", "Spider-Man (2002)", "Uncle Ben"),
        Text("I'll be back.", "The Terminator", null),
        Text("You can't handle the truth!", "A Few Good Men", "Colonel Jessup"),
        Text("You talkin' to me?", "Taxi Driver", "Travis Bickle"),
        Text("Houston, we've had a problem.", "Apollo 13", "Jim Lovell"),
        Text("One does not simply walk into Mordor.", "The Lord of the Rings: The Fellowship of the Ring", "Boromir"),
        Text("Winter is coming.", "Game of Thrones", null),
        Text("How you doin'?", "Friends", "Joey Tribbiani"),
        Text("This is the way.", "The Mandalorian", null),
        Text("Why so serious?", "The Dark Knight", "The Joker"),
        Text("There's no place like home.", "The Wizard of Oz", "Dorothy Gale"),
        Text("I'm the king of the world!", "Titanic", "Jack Dawson"),
        Text("Life was like a box of chocolates. You never know what you're gonna get.", "Forrest Gump", "Forrest Gump"),
        Text("That's what she said.", "The Office", "Michael Scott"),
        Text("I volunteer as tribute!", "The Hunger Games", "Katniss Everdeen"),
        Text("The first rule of Fight Club is you do not talk about Fight Club.", "Fight Club", null),
        Text("I am Groot.", "Guardians of the Galaxy", "Groot"),
        Text("As if!", "Clueless", "Cher Horowitz"),
        Text("I'll have what she's having.", "When Harry Met Sally...", null),
        Text("I'm gonna make him an offer he can't refuse.", "The Godfather", "Don Vito Corleone"),
        Text("You mustn't be afraid to dream a little bigger, darling.", "Inception", "Eames"),
        Text("Wubba lubba dub dub!", "Rick and Morty", "Rick Sanchez", adult: true),
        Clip("Surprise, motherf***er.", "Dexter", "Sgt. James Doakes", "VLljKzBZ2uPfYDpsNV", adult: true),
        Text("I see dead people.", "The Sixth Sense", "Cole Sear"),
        Text("Here's Johnny!", "The Shining", "Jack Torrance", adult: true),
        Text("Say hello to my little friend!", "Scarface", "Tony Montana", adult: true),
        Text("I am the one who knocks.", "Breaking Bad", "Walter White", adult: true),
        Text("I drink your milkshake!", "There Will Be Blood", "Daniel Plainview", adult: true),
        Text("This is Sparta!", "300", "King Leonidas", adult: true),
        Text("Yippee-ki-yay, motherf***er.", "Die Hard", "John McClane", adult: true),
        Text("Bazinga!", "The Big Bang Theory", "Sheldon Cooper"),
        Text("We were on a break!", "Friends", "Ross Geller"),
        Text("Pivot!", "Friends", "Ross Geller"),
        Text("My precious.", "The Lord of the Rings: The Two Towers", "Gollum"),
        Text("Nobody puts Baby in a corner.", "Dirty Dancing", "Johnny Castle"),
        Text("May the odds be ever in your favor.", "The Hunger Games", "Effie Trinket"),
        Text("Keep the change, ya filthy animal.", "Home Alone", "Johnny"),
        Text("Frankly, my dear, I don't give a damn.", "Gone with the Wind", "Rhett Butler"),
        Text("You had me at hello.", "Jerry Maguire", "Dorothy Boyd", adult: true),
        Text("Show me the money!", "Jerry Maguire", "Rod Tidwell", adult: true),
        Text("Hodor.", "Game of Thrones", "Hodor", adult: true)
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

    public static MemeLine Pick(Random random, bool includeAdult = false)
    {
        var pool = includeAdult ? All : All.Where(line => !line.Adult).ToArray();
        return pool[random.Next(pool.Count)];
    }

    public static string Format(MemeLine line)
    {
        var speaker = string.IsNullOrWhiteSpace(line.Speaker) ? "" : $"{line.Speaker}, ";
        return $"\"{line.Quote}\" — {speaker}{line.Work}.";
    }

    private static MemeLine Clip(string quote, string work, string? speaker, string id, bool adult = false) =>
        new(quote, work, speaker, id, GiphyMedia.Provider, GiphyMedia.Attribution, adult);

    private static MemeLine Text(string quote, string work, string? speaker, bool adult = false) =>
        new(quote, work, speaker, Adult: adult);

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
