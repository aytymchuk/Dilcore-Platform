using Dilcore.Identity.Domain;

namespace Dilcore.Identity.Actors.Profiles;

/// <summary>
/// AutoMapper profile for mapping between UserState and User domain entity.
/// </summary>
public class UserStateMappingProfile : Profile
{
    public UserStateMappingProfile()
    {
        // Map from User domain entity to UserState (for reading from repository)
        CreateMap<User, UserState>()
            .ForMember(dest => dest.RegisteredAt, MapRegisteredAt)
            .ForMember(dest => dest.IsRegistered, MapIsRegistered);

        // Map from UserState to User domain entity (for writing to repository)
        CreateMap<UserState, User>()
            .ForMember(dest => dest.CreatedAt, MapCreatedAt);

        // Map between TenantAccess types
        CreateMap<Dilcore.Identity.Domain.TenantAccess, Dilcore.Identity.Actors.Abstractions.TenantAccess>();
        CreateMap<Dilcore.Identity.Actors.Abstractions.TenantAccess, Dilcore.Identity.Domain.TenantAccess>();
    }

    private static void MapRegisteredAt(IMemberConfigurationExpression<User, UserState, DateTime> opt) =>
        opt.MapFrom(src => src.CreatedAt);

    private static void MapIsRegistered(IMemberConfigurationExpression<User, UserState, bool> opt) =>
        opt.MapFrom(_ => true);

    private static void MapCreatedAt(IMemberConfigurationExpression<UserState, User, DateTime> opt) =>
        opt.MapFrom(src => src.RegisteredAt);
}
