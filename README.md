# The Marquee

Mr. Poopybutthole is a movie and series clerk you can talk to in the browser. He recommends by mood, genre, era, and runtime, finds something more like a title you name, and only tells trivia he can source. Ask him to drop a meme for a real line attributed to its title.

Live site: https://alexander-e-relano.github.io/AR_Movie_Series_Chatbot/

## What v1 is

A .NET 10 Blazor WebAssembly app. The rules live in `src/Marquee.Domain` (`IChatBrain`, catalog search, similarity, spoiler, off-topic, and adult-rating guards). The Razor UI is `src/Marquee.App`. There is no language model and no API key.

`src/Marquee.CatalogBuilder` is the console that builds `wwwroot/data/catalog.json` from Wikipedia, Wikidata, and TVmaze. The site ships that file. It does not call those APIs on every page view, except an optional TVmaze lookup when you ask about a series that is not on the shelf.

## Build and test

```bash
dotnet test Marquee.slnx
dotnet publish src/Marquee.App/Marquee.App.csproj -c Release -o publish
```

The publish step copies `index.html` to `404.html` and adds `.nojekyll` so GitHub Pages can host the Blazor app and deep links. The base path is `/AR_Movie_Series_Chatbot/`.

## Regenerate the catalog

```bash
dotnet run --project src/Marquee.CatalogBuilder -c Release -- src/Marquee.App/wwwroot/data/catalog.json
```

The builder sends a descriptive User-Agent and waits between requests. HTTP responses are cached under `src/Marquee.CatalogBuilder/.cache` (not committed). Trivia is taken from Wikipedia lead sentences or from Wikidata statements, each with a source URL. The catalog test fails the build if a fact has no source or a required field is missing.

## Credits

- Series data and images: [TVmaze](https://www.tvmaze.com/api), [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/).
- Structured facts: [Wikidata](https://www.wikidata.org/wiki/Wikidata:Licensing), [CC0](https://creativecommons.org/publicdomain/zero/1.0/).
- Quoted text: [Wikipedia](https://en.wikipedia.org/wiki/Wikipedia:Text_of_the_Creative_Commons_Attribution-ShareAlike_4.0_International_License), CC BY-SA 4.0.
- Meme clips: [GIPHY](https://giphy.com/), loaded by a fixed GIF id with [Powered by GIPHY](https://support.giphy.com/hc/en-us/articles/360028134111-GIPHY-API-Terms-of-Service) attribution. The files are not stored in this repository.

Movie posters in the UI are generated title cards. Studio poster art is not included.
