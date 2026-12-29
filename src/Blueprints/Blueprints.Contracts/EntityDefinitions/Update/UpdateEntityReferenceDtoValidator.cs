using FluentValidation;

namespace Dilcore.Blueprints.Contracts.EntityDefinitions.Update;

public class UpdateEntityReferenceDtoValidator : AbstractValidator<UpdateEntityReferenceDto>
{
    public UpdateEntityReferenceDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Name is required.").MustBeName("Name");
        RuleFor(x => x.ReverseName).NotEmpty().WithMessage("ReverseName is required.").MustBeName("ReverseName");
        RuleFor(x => x.Description).MustBeDescription("Description");
        RuleFor(x => x.ReverseDescription).MustBeDescription("ReverseDescription");
    }
}