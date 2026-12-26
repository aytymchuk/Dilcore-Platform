using AutoMapper;
using Dilcore.Identity.Domain;

namespace Dilcore.Identity.Store.Profiles;

/// <summary>
/// AutoMapper profile for mapping between User domain entity and UserDocument storage entity.
/// </summary>
public class UserMappingProfile : Profile
{
    public UserMappingProfile()
    {
        // Map from User (domain) to UserDocument (storage)
        CreateMap<User, UserDocument>()
            .ForMember(dest => dest.IsDeleted, IgnoreDeleted);

        // Map from UserDocument (storage) to User (domain)
        CreateMap<UserDocument, User>();

        // Map between TenantAccess types
        CreateMap<Dilcore.Identity.Domain.TenantAccess, Dilcore.Identity.Store.Entities.TenantAccess>();
        CreateMap<Dilcore.Identity.Store.Entities.TenantAccess, Dilcore.Identity.Domain.TenantAccess>();
    }

    private static void IgnoreDeleted(IMemberConfigurationExpression<User, UserDocument, bool> opt) =>
        opt.Ignore();
}
