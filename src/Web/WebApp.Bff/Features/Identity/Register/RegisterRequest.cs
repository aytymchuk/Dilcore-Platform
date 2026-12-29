namespace Dilcore.WebApp.Bff.Features.Identity.Register;

/// <param name="Email">Used only when the session has no email.</param>
internal sealed record RegisterRequest(string? Email, string? FirstName, string? LastName);