using System.Text.Json;
using Marquee.Domain.Catalog;

namespace Marquee.Domain.Tests;

public class CatalogValidationTests
{
    [Fact]
    public void ShippedCatalogHasRequiredFieldsAndSourcedTrivia()
    {
        var path = FindCatalog();
        var json = File.ReadAllText(path);
        var document = JsonSerializer.Deserialize(json, CatalogJsonContext.Default.CatalogDocument);

        var errors = CatalogValidator.Validate(document);

        Assert.True(errors.Count == 0, string.Join(Environment.NewLine, errors.Take(30)));
        Assert.NotNull(document);
        Assert.True(document.Entries.Length >= CatalogValidator.MinimumEntries);
        Assert.All(document.Entries, entry =>
        {
            Assert.InRange(entry.Trivia.Length, 2, 5);
            Assert.All(entry.Trivia, fact =>
            {
                Assert.False(string.IsNullOrWhiteSpace(fact.Text));
                Assert.StartsWith("http", fact.SourceUrl, StringComparison.OrdinalIgnoreCase);
            });
        });
    }

    private static string FindCatalog()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "src", "Marquee.App", "wwwroot", "data", "catalog.json");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException("catalog.json was not generated.");
    }
}
