using FluentValidation;

namespace Dilcore.Blueprints.Contracts.EntityDefinitions;

public class CreateEntityReferenceDtoValidator : AbstractValidator<CreateEntityReferenceDto>
{
    private static readonly HashSet<string> ValidReferenceTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "OneToOne", "OneToMany", "ManyToOne"
    };

    public CreateEntityReferenceDtoValidator()
    {
        RuleFor(x => x.SchemaName)
            .MaximumLength(ValidationConstants.SchemaNameMaxLength)
            .WithMessage($"SchemaName must not exceed {ValidationConstants.SchemaNameMaxLength} characters.")
            .When(x => !string.IsNullOrWhiteSpace(x.SchemaName));

        RuleFor(x => x.ReferenceType)
            .NotEmpty()
            .WithMessage("ReferenceType is required.")
            .Must(ValidReferenceTypes.Contains)
            .WithMessage("ReferenceType must be OneToOne, OneToMany, or ManyToOne.");

        RuleFor(x => x.RelatedEntityDefinitionId)
            .NotEqual(Guid.Empty)
            .WithMessage("RelatedEntityDefinitionId is required.");

        AddTextRules();
    }

    private void AddTextRules()
    {
        RuleFor(x => x.Name).MustBeName("Name").When(x => !string.IsNullOrWhiteSpace(x.Name));
        RuleFor(x => x.ReverseName).MustBeName("ReverseName").When(x => !string.IsNullOrWhiteSpace(x.ReverseName));
        RuleFor(x => x.Description).MustBeDescription("Description");
        RuleFor(x => x.ReverseDescription).MustBeDescription("ReverseDescription");

        RuleFor(x => x.ReverseSchemaName)
            .MaximumLength(ValidationConstants.SchemaNameMaxLength)
            .WithMessage($"ReverseSchemaName must not exceed {ValidationConstants.SchemaNameMaxLength} characters.");

        RuleFor(x => x.ReverseSchemaName)
            .Matches(ValidationConstants.AlphanumericRequiredPattern)
            .WithMessage("ReverseSchemaName must contain at least one alphanumeric character.")
            .When(x => !string.IsNullOrWhiteSpace(x.ReverseSchemaName));
    }
}