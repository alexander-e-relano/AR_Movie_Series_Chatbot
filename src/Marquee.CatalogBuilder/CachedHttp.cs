using System.Security.Cryptography;
using System.Text;

namespace Marquee.CatalogBuilder;

internal sealed class CachedHttp : IDisposable
{
    public const string UserAgent =
        "MarqueeCatalogBuilder/1.0 (+https://github.com/alexander-e-relano/AR_Movie_Series_Chatbot; educational static catalog)";

    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(60) };
    private readonly string _cacheDir;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public CachedHttp(string cacheDir)
    {
        _cacheDir = cacheDir;
        Directory.CreateDirectory(cacheDir);
        _http.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
        _http.DefaultRequestHeaders.Accept.ParseAdd("application/json");
        _http.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en");
    }

    public async Task<string?> GetAsync(string url, int delayMs, CancellationToken cancellationToken)
    {
        var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("GET " + url)));
        return await SendAsync(key, delayMs, () => new HttpRequestMessage(HttpMethod.Get, url), cancellationToken);
    }

    public async Task<string?> PostAsync(string url, IEnumerable<KeyValuePair<string, string>> form, int delayMs, CancellationToken cancellationToken)
    {
        var body = string.Join('&', form.Select(pair => pair.Key + "=" + pair.Value));
        var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("POST " + url + body)));
        return await SendAsync(
            key,
            delayMs,
            () => new HttpRequestMessage(HttpMethod.Post, url) { Content = new FormUrlEncodedContent(form) },
            cancellationToken);
    }

    private async Task<string?> SendAsync(string key, int delayMs, Func<HttpRequestMessage> request, CancellationToken cancellationToken)
    {
        var path = Path.Combine(_cacheDir, key + ".json");
        if (File.Exists(path))
        {
            return await File.ReadAllTextAsync(path, cancellationToken);
        }

        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (File.Exists(path))
            {
                return await File.ReadAllTextAsync(path, cancellationToken);
            }

            await Task.Delay(delayMs, cancellationToken);
            var body = await ReadWithRetryAsync(request, cancellationToken);
            if (body is null)
            {
                return null;
            }

            await File.WriteAllTextAsync(path, body, cancellationToken);
            return body;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<string?> ReadWithRetryAsync(Func<HttpRequestMessage> request, CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 4; attempt++)
        {
            using var message = request();
            using var response = await _http.SendAsync(message, cancellationToken);
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return null;
            }

            if ((int)response.StatusCode == 429 || (int)response.StatusCode >= 500)
            {
                var retryAfter = response.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(2 + attempt * 2);
                Console.WriteLine($"  waiting {retryAfter.TotalSeconds:0}s after {(int)response.StatusCode}");
                await Task.Delay(retryAfter, cancellationToken);
                continue;
            }

            if (!response.IsSuccessStatusCode)
            {
                Console.WriteLine($"  HTTP {(int)response.StatusCode} for {message.RequestUri}");
                return null;
            }

            return await response.Content.ReadAsStringAsync(cancellationToken);
        }

        return null;
    }

    public void Dispose()
    {
        _http.Dispose();
        _gate.Dispose();
    }
}
