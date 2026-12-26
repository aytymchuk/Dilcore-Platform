using AutoMapper;
using Dilcore.Blueprints.Domain.Entities.Fields;

namespace Dilcore.Blueprints.Actors.Profiles;

internal class FieldDefinitionFieldsResolver
    : IValueResolver<FieldDefinition, FieldDefinitionGrainDto, FieldDefinitionGrainDto[]?>
{
    public FieldDefinitionGrainDto[]? Resolve(
        FieldDefinition source, FieldDefinitionGrainDto destination,
        FieldDefinitionGrainDto[]? destMember, ResolutionContext context)
    {
        if (source is not ComplexFieldDefinition complex)
        {
            return null;
        }

        return complex.Fields
            .Select(MapField)
            .ToArray();

        FieldDefinitionGrainDto MapField(FieldDefinition field) => context.Mapper.Map<FieldDefinitionGrainDto>(field);
    }
}
