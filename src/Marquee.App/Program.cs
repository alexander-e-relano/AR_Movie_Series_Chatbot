using Marquee.App;
using Marquee.App.Services;
using Marquee.Domain.Catalog;
using Marquee.Domain.Chat;
using Marquee.Domain.Recommend;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddSingleton<CatalogState>();
builder.Services.AddSingleton<ITitleCatalog>(sp => sp.GetRequiredService<CatalogState>());
builder.Services.AddSingleton<SimilarityRanker>();
builder.Services.AddSingleton<IRecommendationEngine, RecommendationEngine>();
builder.Services.AddSingleton<IntentParser>();
builder.Services.AddSingleton<RulesChatBrain>();
builder.Services.AddSingleton<IChatBrain>(sp => new SwitchingChatBrain(
    sp.GetRequiredService<RulesChatBrain>(),
    new HttpClient { Timeout = TimeSpan.FromSeconds(20) }));
builder.Services.AddScoped<ViewerPreferences>();
builder.Services.AddScoped<WatchlistStore>();
builder.Services.AddScoped<ChatSession>();
builder.Services.AddScoped<TvmazeLookup>();

await builder.Build().RunAsync();
