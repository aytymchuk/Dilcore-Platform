using Microsoft.AspNetCore.Http;

namespace Dilcore.WebApp.Bff.Tests;

/// <summary>An API call that is never answered, and tells when it arrived and when it was given up.</summary>
internal sealed class PendingApiCall(TaskCompletionSource arrived, TaskCompletionSource aborted, TimeSpan patience)
{
    public async Task HandleAsync(HttpContext context)
    {
        using var registration = context.RequestAborted.Register(aborted.SetResult);
        arrived.SetResult();
        await aborted.Task.WaitAsync(patience);
    }
}