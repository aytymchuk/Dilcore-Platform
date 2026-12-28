namespace Dilcore.WebApp.Bff.Features.Identity.Session;

/// <summary>What the browser may know about the signed-in user. It never holds a token.</summary>
internal sealed record SessionResponse(string Name, string Email, string FirstName, string LastName);