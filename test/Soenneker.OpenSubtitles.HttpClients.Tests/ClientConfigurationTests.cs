using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Soenneker.Utils.HttpClientCache;

namespace Soenneker.OpenSubtitles.HttpClients.Tests;

public sealed class ClientConfigurationTests
{
    [Test]
    public async Task CachedClientAndNewProviderUseIndependentSettings(CancellationToken cancellationToken)
    {
        using var cache = new HttpClientCache();
        IConfiguration config = new ConfigurationBuilder().AddInMemoryCollection().Build();
        config["OpenSubtitles:ApiKey"] = "sample";

        await using var first = new OpenSubtitlesOpenApiHttpClient(cache, config);
        var original = await first.Get(cancellationToken);
        if (original.BaseAddress != new Uri("https://api.opensubtitles.com/api/v1/"))
            throw new InvalidOperationException("Unexpected initial endpoint.");
        if (original.DefaultRequestHeaders.GetValues("Api-Key").Single() != "sample")
            throw new InvalidOperationException("Unexpected default header.");

        config["OpenSubtitles:ClientBaseUrl"] = "https://override.invalid/api/";
        config["OpenSubtitles:Token"] = "sample";
        config["OpenSubtitles:AuthHeaderName"] = "X-Example";
        config["OpenSubtitles:AuthHeaderValueTemplate"] = "key-{token}-{token}";
        if (!ReferenceEquals(original, await first.Get(cancellationToken)))
            throw new InvalidOperationException("The cached client changed.");

        await using var second = new OpenSubtitlesOpenApiHttpClient(cache, config);
        var client = await second.Get(cancellationToken);
        if (ReferenceEquals(original, client) || client.BaseAddress != new Uri("https://override.invalid/api/"))
            throw new InvalidOperationException("New provider did not use the configured endpoint.");
        if (client.DefaultRequestHeaders.GetValues("X-Example").Single() != "key-sample-sample")
            throw new InvalidOperationException("Custom token substitution failed.");
    }
}
