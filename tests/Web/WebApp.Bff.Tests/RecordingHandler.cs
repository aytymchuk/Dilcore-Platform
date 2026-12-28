using System.Collections.Concurrent;

namespace Dilcore.WebApp.Bff.Tests;

/// <summary>Notes the requests that pass through a client of the HTTP client factory.</summary>
internal sealed class RecordingHandler(ConcurrentQueue<string> paths) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        paths.Enqueue(request.RequestUri!.AbsolutePath);

        return base.SendAsync(request, cancellationToken);
    }
}