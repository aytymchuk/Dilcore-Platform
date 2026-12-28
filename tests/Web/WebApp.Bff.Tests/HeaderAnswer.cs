using Microsoft.AspNetCore.Http;

namespace Dilcore.WebApp.Bff.Tests;

/// <summary>Makes the stub API answer with one header.</summary>
internal sealed record HeaderAnswer(string Name, string Value)
{
    public Task WriteAsync(HttpContext context)
    {
        context.Response.Headers[Name] = Value;

        return Task.CompletedTask;
    }
}