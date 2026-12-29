using FluentValidation;

namespace Dilcore.Tenancy.Contracts.Tenants.Create;

/// <summary>
/// Validator for CreateTenantDto.
/// </summary>
public class CreateTenantDtoValidator : AbstractValidator<CreateTenantDto>
{
    public CreateTenantDtoValidator()
    {
        RuleFor(x => x.Name).TenantName();
        RuleFor(x => x.Description).TenantDescription();
    }
}