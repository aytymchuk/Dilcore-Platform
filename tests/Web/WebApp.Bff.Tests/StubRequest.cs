namespace Dilcore.WebApp.Bff.Tests;

/// <summary>What the stub API received.</summary>
internal sealed record StubRequest(
    string Method,
    string Path,
    string Query,
    IReadOnlyDictionary<string, string> Headers,
    string Body);