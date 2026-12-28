namespace Dilcore.WebApp.Bff.Tests;

/// <summary>Loses the first request on the way, as a connection that drops would.</summary>
internal sealed class FailingOnceHandler(AttemptCounter attempts) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (attempts.Next() == 1)
        {
            throw new HttpRequestException("The connection was lost.");
        }

        return base.SendAsync(request, cancellationToken);
    }
}