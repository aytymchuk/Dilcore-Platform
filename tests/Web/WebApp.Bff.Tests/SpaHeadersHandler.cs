namespace Dilcore.WebApp.Bff.Tests;

/// <summary>Adds what the React app and the browser send with every API call.</summary>
internal sealed class SpaHeadersHandler : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        request.Headers.Add("Sec-Fetch-Site", "same-origin");
        request.Headers.Add("X-CSRF", "1");

        return base.SendAsync(request, cancellationToken);
    }
}