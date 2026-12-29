using Microsoft.Extensions.Http;

namespace Dilcore.WebApp.Bff.Tests;

/// <summary>Gives every client of the factory a shorter timeout.</summary>
internal sealed class ClientTimeout(TimeSpan timeout)
{
    public void Apply(HttpClientFactoryOptions options) => options.HttpClientActions.Add(Shorten);

    private void Shorten(HttpClient client) => client.Timeout = timeout;
}