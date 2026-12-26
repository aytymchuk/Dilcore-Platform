using FluentValidation;
using FluentValidation.Internal;

namespace Dilcore.WebApp.Validation;

/// <summary>
/// Adapts FluentValidation to match MudBlazor's validation signature.
/// </summary>
/// <typeparam name="T">The type of model being validated.</typeparam>
public class FluentValidationAdapter<T>
{
    private readonly IValidator<T> _validator;

    public FluentValidationAdapter(IValidator<T> validator)
    {
        _validator = validator ?? throw new ArgumentNullException(nameof(validator));
    }

    /// <summary>
    /// Validates a specific property of the model.
    /// Matches MudBlazor's Func&lt;object, string, Task&lt;IEnumerable&lt;string&gt;&gt;&gt; signature.
    /// </summary>
    public async Task<IEnumerable<string>> ValidateValueAsync(object model, string propertyName)
    {
        if (model is not T typedModel)
        {
            return [];
        }

        var result = await _validator.ValidateAsync(CreatePropertyContext(typedModel, propertyName));

        if (result.IsValid)
        {
            return [];
        }

        return result.Errors.Select(GetErrorMessage);
    }

    /// <summary>
    /// Validates the entire model.
    /// </summary>
    public async Task<bool> ValidateAsync(T model)
    {
        var result = await _validator.ValidateAsync(model);
        return result.IsValid;
    }

    private static ValidationContext<T> CreatePropertyContext(T model, string propertyName)
    {
        return ValidationContext<T>.CreateWithOptions(model, IncludeProperty);

        void IncludeProperty(ValidationStrategy<T> options) => options.IncludeProperties(propertyName);
    }

    private static string GetErrorMessage(FluentValidation.Results.ValidationFailure error) => error.ErrorMessage;
}
