using Dilcore.MediatR.Abstractions;

namespace Dilcore.WebApp.Bff.Features.Identity.Register;

internal sealed record RegisterCommand(RegisterRequest Request) : ICommand<RegisteredResponse>;