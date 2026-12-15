using System.Text.RegularExpressions;

namespace Marquee.Domain.Catalog;

public static partial class GenreMap
{
    public const string Action = "Action";
    public const string Adventure = "Adventure";
    public const string Animation = "Animation";
    public const string Biography = "Biography";
    public const string Comedy = "Comedy";
    public const string Crime = "Crime";
    public const string Documentary = "Documentary";
    public const string Drama = "Drama";
    public const string Family = "Family";
    public const string Fantasy = "Fantasy";
    public const string History = "History";
    public const string Horror = "Horror";
    public const string Music = "Music";
    public const string Mystery = "Mystery";
    public const string Reality = "Reality";
    public const string Romance = "Romance";
    public const string ScienceFiction = "Science Fiction";
    public const string Sport = "Sport";
    public const string Supernatural = "Supernatural";
    public const string Thriller = "Thriller";
    public const string War = "War";
    public const string Western = "Western";

    public static readonly IReadOnlyList<string> All =
    [
        Action, Adventure, Animation, Biography, Comedy, Crime, Documentary, Drama,
        Family, Fantasy, History, Horror, Music, Mystery, Reality, Romance,
        ScienceFiction, Sport, Supernatural, Thriller, War, Western
    ];

    private static readonly (string Phrase, string[] Genres)[] Phrases =
    [
        ("science fiction", [ScienceFiction]),
        ("sci-fi", [ScienceFiction]),
        ("sci fi", [ScienceFiction]),
        ("scifi", [ScienceFiction]),
        ("space opera", [ScienceFiction, Adventure]),
        ("cyberpunk", [ScienceFiction]),
        ("dystopian", [ScienceFiction]),
        ("romantic comedy", [Romance, Comedy]),
        ("rom-com", [Romance, Comedy]),
        ("romcom", [Romance, Comedy]),
        ("true crime", [Crime, Documentary]),
        ("film noir", [Crime, Thriller]),
        ("neo-noir", [Crime, Thriller]),
        ("black comedy", [Comedy]),
        ("dark comedy", [Comedy]),
        ("romantic drama", [Romance, Drama]),
        ("period drama", [Drama, History]),
        ("costume drama", [Drama, History]),
        ("coming-of-age", [Drama]),
        ("coming of age", [Drama]),
        ("police procedural", [Crime, Drama]),
        ("legal drama", [Drama]),
        ("medical drama", [Drama]),
        ("crime drama", [Crime, Drama]),
        ("psychological thriller", [Thriller]),
        ("psychological horror", [Horror, Thriller]),
        ("superhero", [Action, Adventure]),
        ("martial arts", [Action]),
        ("heist", [Crime, Thriller]),
        ("whodunit", [Mystery]),
        ("detective", [Mystery, Crime]),
        ("spy", [Thriller, Action]),
        ("slasher", [Horror]),
        ("zombie", [Horror]),
        ("monster", [Horror]),
        ("ghost", [Horror, Supernatural]),
        ("supernatural", [Supernatural]),
        ("biopic", [Biography, Drama]),
        ("biographical", [Biography, Drama]),
        ("biography", [Biography]),
        ("historical", [History]),
        ("history", [History]),
        ("documentary", [Documentary]),
        ("docuseries", [Documentary]),
        ("reality", [Reality]),
        ("sitcom", [Comedy]),
        ("animation", [Animation]),
        ("animated", [Animation]),
        ("anime", [Animation]),
        ("cartoon", [Animation]),
        ("musical", [Music]),
        ("music", [Music]),
        ("western", [Western]),
        ("sport", [Sport]),
        ("sports", [Sport]),
        ("war", [War]),
        ("fantasy", [Fantasy]),
        ("horror", [Horror]),
        ("thriller", [Thriller]),
        ("mystery", [Mystery]),
        ("romance", [Romance]),
        ("romantic", [Romance]),
        ("comedy", [Comedy]),
        ("drama", [Drama]),
        ("crime", [Crime]),
        ("action", [Action]),
        ("adventure", [Adventure]),
        ("family", [Family]),
        ("kids", [Family]),
        ("children", [Family]),
        ("wuxia", [Action, Adventure]),
        ("kaiju", [ScienceFiction, Action]),
        ("mecha", [ScienceFiction]),
        ("satire", [Comedy]),
        ("parody", [Comedy]),
        ("slapstick", [Comedy]),
        ("tragedy", [Drama]),
        ("teen", [Drama])
    ];

    public static IReadOnlyList<string> FromLabel(string? label) =>
        string.IsNullOrWhiteSpace(label) ? [] : Match(label);

    public static IReadOnlyList<string> FindInText(string? text) =>
        string.IsNullOrWhiteSpace(text) ? [] : Match(text);

    private static IReadOnlyList<string> Match(string text)
    {
        var found = new List<string>();
        foreach (var (phrase, genres) in Phrases)
        {
            if (!PhrasePattern(phrase).IsMatch(text))
            {
                continue;
            }

            foreach (var genre in genres)
            {
                if (!found.Contains(genre))
                {
                    found.Add(genre);
                }
            }
        }

        return found;
    }

    private static Regex PhrasePattern(string phrase) =>
        new($@"\b{Regex.Escape(phrase)}\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
}
