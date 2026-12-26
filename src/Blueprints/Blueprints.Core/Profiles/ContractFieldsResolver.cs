using AutoMapper;
using Dilcore.Blueprints.Domain.Entities.Fields;
using ContractFieldDto = Dilcore.Blueprints.Contracts.EntityDefinitions.FieldDefinitionDto;

namespace Dilcore.Blueprints.Core.Profiles;

internal class ContractFieldsResolver : IValueResolver<FieldDefinition, ContractFieldDto, List<ContractFieldDto>?>
{
    public List<ContractFieldDto>? Resolve(
        FieldDefinition source, ContractFieldDto destination,
        List<ContractFieldDto>? destMember, ResolutionContext context)
    {
        return source is ComplexFieldDefinition complex
            ? context.Mapper.Map<List<ContractFieldDto>>(complex.Fields)
            : null;
    }
}
