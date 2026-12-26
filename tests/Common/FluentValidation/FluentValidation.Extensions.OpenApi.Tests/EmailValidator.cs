using FluentValidation.Validators;

namespace Dilcore.FluentValidation.Extensions.OpenApi.Tests;

internal sealed class EmailValidator<T> : PropertyValidator<T, string>, IRegularExpressionValidator
{
    public string Expression => "^.+@.+$";
    public override string Name => "EmailValidator";

    public override bool IsValid(ValidationContext<T> context, string value)
    {
        return true;
    }
}
