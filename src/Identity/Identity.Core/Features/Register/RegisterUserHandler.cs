using Dilcore.Authentication.Abstractions;
using Dilcore.Results.Abstractions;

namespace Dilcore.Identity.Core.Features.Register;

/// <summary>
/// Handles user registration by invoking the UserGrain.
/// </summary>
public sealed class RegisterUserHandler : ICommandHandler<RegisterUserCommand, UserResponse>
{
    private readonly IUserContextResolver _userContextResolver;
    private readonly IGrainFactory _grainFactory;

    public RegisterUserHandler(IUserContextResolver userContextResolver, IGrainFactory grainFactory)
    {
        _userContextResolver = userContextResolver ?? throw new ArgumentNullException(nameof(userContextResolver));
        _grainFactory = grainFactory ?? throw new ArgumentNullException(nameof(grainFactory));
    }

    public async Task<Result<UserResponse>> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        var userContext = _userContextResolver.Resolve();

        if (userContext.Id is null)
        {
            return Result.Fail<UserResponse>(new ValidationError("User ID is required for registration"));
        }

        var grain = _grainFactory.GetGrain<IUserGrain>(userContext.Id);
        var result = await grain.RegisterAsync(request.Email, request.FirstName, request.LastName);
        return MapRegisterResult(result);
    }

    private static Result<UserResponse> MapRegisterResult(UserCreationResult result)
    {
        if (!result.IsSuccess)
        {
            return Result.Fail(new ConflictError(result.ErrorMessage ?? "Failed to register user."));
        }

        if (result.User is null)
        {
            return Result.Fail<UserResponse>("User registration succeeded but returned null.");
        }

        return Result.Ok(result.User);
    }
}
