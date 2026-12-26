using Dilcore.Tenancy.Domain;

namespace Dilcore.Tenancy.Actors.Profiles;

public class TenantStateMappingProfile : Profile
{
    public TenantStateMappingProfile()
    {
        CreateMap<TenantState, Tenant>()
            .ReverseMap()
            .ForMember(dest => dest.IsCreated, MapIsCreated);
    }

    private static void MapIsCreated(IMemberConfigurationExpression<Tenant, TenantState, bool> opt) =>
        opt.MapFrom(_ => true);
}
