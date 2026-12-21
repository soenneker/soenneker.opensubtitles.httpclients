using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Soenneker.Dtos.HttpClientOptions;
using Soenneker.Extensions.Configuration;
using Soenneker.OpenSubtitles.HttpClients.Abstract;
using Soenneker.Utils.HttpClientCache.Abstract;

namespace Soenneker.OpenSubtitles.HttpClients;

/// <inheritdoc cref="IOpenSubtitlesOpenApiHttpClient" />
public sealed class OpenSubtitlesOpenApiHttpClient : IOpenSubtitlesOpenApiHttpClient
{
    private readonly IHttpClientCache _httpClientCache;
    private readonly IConfiguration _config;
    private readonly string _clientId = CreateCacheKey();

    private static readonly Uri _prodBaseAddress = new("https://api.opensubtitles.com/api/v1/");

    public OpenSubtitlesOpenApiHttpClient(IHttpClientCache httpClientCache, IConfiguration config)
    {
        _httpClientCache = httpClientCache;
        _config = config;
    }

    public ValueTask<HttpClient> Get(CancellationToken cancellationToken = default)
    {
        return _httpClientCache.Get(_clientId, _config, static config =>
        {
            string? baseUrl = config["OpenSubtitles:ClientBaseUrl"];
            var apiKey = config.GetStringStrict("OpenSubtitles:ApiKey");
            string apiKeyHeaderName = config["OpenSubtitles:ApiKeyHeaderName"] ?? "Api-Key";
            string? token = config["OpenSubtitles:Token"];

            var headers = new Dictionary<string, string>
            {
                {apiKeyHeaderName, apiKey},
            };

            if (!string.IsNullOrWhiteSpace(token))
            {
                string authHeaderName = config["OpenSubtitles:AuthHeaderName"] ?? "Authorization";
                string? template = config["OpenSubtitles:AuthHeaderValueTemplate"];
                headers.Add(authHeaderName, template is null ? "Bearer " + token : template.Replace("{token}", token, StringComparison.Ordinal));
            }

            return new HttpClientOptions
            {
                BaseAddress = baseUrl is null ? _prodBaseAddress : new Uri(baseUrl),
                DefaultRequestHeaders = headers
            };
        }, cancellationToken);
    }

    private static string CreateCacheKey()
    {
        Span<byte> bytes = stackalloc byte[16];
        Guid.NewGuid().TryWriteBytes(bytes);
        return System.Buffers.Text.Base64Url.EncodeToString(bytes);
    }

    public void Dispose()
    {
        _httpClientCache.RemoveSync(_clientId);
    }

    public ValueTask DisposeAsync()
    {
        return _httpClientCache.Remove(_clientId);
    }
}
