using Dilcore.MediatR.Abstractions;

namespace Dilcore.WebApp.Bff.Features.Identity.Session;

internal sealed record GetSessionQuery : IQuery<SessionResponse>;