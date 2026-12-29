using FluentValidation;

namespace Dilcore.Tenancy.Contracts.Tenants.Update;

/// <summary>
/// Validator for UpdateTenantDto.
/// </summary>
public class UpdateTenantDtoValidator : AbstractValidator<UpdateTenantDto>
{
    public UpdateTenantDtoValidator()
    {
        RuleFor(x => x.Name).TenantName();
        RuleFor(x => x.Description).TenantDescription();
        RuleFor(x => x.ETag).NotEmpty().WithMessage("ETag is required");
    }
}