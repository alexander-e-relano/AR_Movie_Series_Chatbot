namespace Marquee.Domain.Catalog;

public interface ITitleCatalog
{
    IReadOnlyList<TitleEntry> All { get; }

    TitleEntry? FindById(string id);

    TitleEntry? FindBestTitle(string query);

    TriviaFact? RandomFact(Random random, bool includeSpoilers = false);

    (TitleEntry Entry, TriviaFact Fact)? RandomAttributedFact(Random random, bool includeSpoilers = false);
}
