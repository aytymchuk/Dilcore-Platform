using Dilcore.MediatR.Abstractions;

namespace Dilcore.WebApp.Bff.Features.Identity.GetProfile;

internal sealed record GetProfileQuery : IQuery<ProfileResponse>;