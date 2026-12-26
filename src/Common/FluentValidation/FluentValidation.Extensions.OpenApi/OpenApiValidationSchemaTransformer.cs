using System.Reflection;
using FluentValidation;
using FluentValidation.Validators;
using Humanizer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;

namespace Dilcore.FluentValidation.Extensions.OpenApi;

/// <summary>
/// OpenAPI schema filter that reflects FluentValidation rules into OpenAPI schema properties.
/// Adds required, minLength, maxLength, pattern, minimum, maximum constraints.
/// </summary>
public sealed class OpenApiValidationSchemaTransformer(IServiceScopeFactory serviceScopeFactory) : IOpenApiSchemaTransformer
{
    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        var type = context.JsonTypeInfo.Type;

        // Create a scope to resolve validators which are likely Scoped
        using var scope = serviceScopeFactory.CreateScope();

        var validator = ResolveValidator(scope, type);
        if (validator is null)
        {
            return Task.CompletedTask;
        }

        ApplyValidatorRules(schema, validator);
        return Task.CompletedTask;
    }

    private static IValidator? ResolveValidator(IServiceScope scope, Type type)
    {
        var validatorType = typeof(IValidator<>).MakeGenericType(type);
        return scope.ServiceProvider.GetService(validatorType) as IValidator;
    }

    private static void ApplyValidatorRules(OpenApiSchema schema, IValidator validator)
    {
        var descriptor = validator.CreateDescriptor();

        if (schema.Properties is null)
        {
            return;
        }

        foreach (var property in schema.Properties)
        {
            ApplyPropertyRules(descriptor, property.Key, property.Value, schema);
        }
    }

    private static void ApplyPropertyRules(
        IValidatorDescriptor descriptor,
        string propertyName,
        IOpenApiSchema propertySchemaValue,
        OpenApiSchema parentSchema)
    {
        var propertySchema = propertySchemaValue as OpenApiSchema;
        if (propertySchema is null)
        {
            return;
        }

        var rules = descriptor.GetRulesForMember(propertyName.Pascalize());
        foreach (var rule in rules)
        {
            ProcessValidationRule(rule, propertySchema, parentSchema);
        }
    }

    private static void ProcessValidationRule(IValidationRule rule, OpenApiSchema propertySchema, OpenApiSchema parentSchema)
    {
        foreach (var component in rule.Components)
        {
            ApplyValidatorComponent(rule, component.Validator, propertySchema, parentSchema);
        }
    }

    private static void ApplyValidatorComponent(
        IValidationRule rule,
        IPropertyValidator? validator,
        OpenApiSchema propertySchema,
        OpenApiSchema parentSchema)
    {
        if (validator is null)
        {
            return;
        }

        ApplyRequiredConstraint(rule, validator, parentSchema);
        ApplyLengthConstraints(validator, propertySchema);
        ApplyPatternConstraint(validator, propertySchema);
        ApplyEmailFormat(validator, propertySchema);
        ApplyComparisonOrRangeConstraints(validator, propertySchema);
    }

    private static void ApplyRequiredConstraint(IValidationRule rule, IPropertyValidator validator, OpenApiSchema parentSchema)
    {
        if (validator is not INotEmptyValidator && validator is not INotNullValidator)
        {
            return;
        }

        parentSchema.Required ??= new HashSet<string>();
        AddRequiredProperty(rule, parentSchema);
    }

    private static void AddRequiredProperty(IValidationRule rule, OpenApiSchema parentSchema)
    {
        var boundaryPropertyName = GetPropertyNameFromRule(rule);
        if (string.IsNullOrEmpty(boundaryPropertyName))
        {
            return;
        }

        parentSchema.Required!.Add(boundaryPropertyName.Camelize());
    }

    private static void ApplyLengthConstraints(IPropertyValidator validator, OpenApiSchema propertySchema)
    {
        if (validator is not ILengthValidator lengthValidator)
        {
            return;
        }

        ApplyMinLength(lengthValidator, propertySchema);
        ApplyMaxLength(lengthValidator, propertySchema);
    }

    private static void ApplyMinLength(ILengthValidator lengthValidator, OpenApiSchema propertySchema)
    {
        if (lengthValidator.Min > 0)
        {
            propertySchema.MinLength = lengthValidator.Min;
        }
    }

    private static void ApplyMaxLength(ILengthValidator lengthValidator, OpenApiSchema propertySchema)
    {
        if (lengthValidator.Max > 0 && lengthValidator.Max < int.MaxValue)
        {
            propertySchema.MaxLength = lengthValidator.Max;
        }
    }

    private static void ApplyPatternConstraint(IPropertyValidator validator, OpenApiSchema propertySchema)
    {
        if (validator is IRegularExpressionValidator regexValidator)
        {
            propertySchema.Pattern = regexValidator.Expression;
        }
    }

    private static void ApplyEmailFormat(IPropertyValidator validator, OpenApiSchema propertySchema)
    {
        if (!validator.GetType().Name.Contains("EmailValidator"))
        {
            return;
        }

        propertySchema.Format = "email";
        ApplyEmailPattern(validator, propertySchema);
    }

    private static void ApplyEmailPattern(IPropertyValidator validator, OpenApiSchema propertySchema)
    {
        if (validator is IRegularExpressionValidator emailRegexValidator)
        {
            propertySchema.Pattern = emailRegexValidator.Expression;
            return;
        }

        ApplyEmailPatternFromReflection(validator, propertySchema);
    }

    private static void ApplyEmailPatternFromReflection(IPropertyValidator validator, OpenApiSchema propertySchema)
    {
        var expressionProp = validator.GetType().GetProperty("Expression");
        if (expressionProp?.GetValue(validator) is string expression)
        {
            propertySchema.Pattern = expression;
        }
    }

    private static void ApplyComparisonOrRangeConstraints(IPropertyValidator validator, OpenApiSchema propertySchema)
    {
        if (validator is IBetweenValidator)
        {
            SetRangeConstraints(validator, propertySchema);
            return;
        }

        ApplyComparisonConstraints(validator, propertySchema);
    }

    private static void ApplyComparisonConstraints(IPropertyValidator validator, OpenApiSchema propertySchema)
    {
        if (validator is not IComparisonValidator)
        {
            return;
        }

        ApplyComparisonByName(validator, propertySchema);
    }

    private static void ApplyComparisonByName(IPropertyValidator validator, OpenApiSchema propertySchema)
    {
        var name = validator.GetType().Name;
        if (name.Contains("GreaterThan"))
        {
            SetMinimumConstraint(validator, propertySchema);
            return;
        }

        ApplyMaximumIfLessThan(name, validator, propertySchema);
    }

    private static void ApplyMaximumIfLessThan(string name, IPropertyValidator validator, OpenApiSchema propertySchema)
    {
        if (name.Contains("LessThan"))
        {
            SetMaximumConstraint(validator, propertySchema);
        }
    }

    private static string? GetPropertyNameFromRule(IValidationRule rule)
    {
        // Use reflection to get the property name from the rule
        var propertyNameProp = rule.GetType().GetProperty("PropertyName", BindingFlags.Public | BindingFlags.Instance);
        return propertyNameProp?.GetValue(rule) as string;
    }

    private static void SetRangeConstraints(IPropertyValidator? validator, OpenApiSchema schema)
    {
        if (validator is null)
        {
            return;
        }

        ApplyRangeBound(validator, schema, "From", isMinimum: true);
        ApplyRangeBound(validator, schema, "To", isMinimum: false);
    }

    private static void ApplyRangeBound(IPropertyValidator validator, OpenApiSchema schema, string propertyName, bool isMinimum)
    {
        var boundProperty = validator.GetType().GetProperty(propertyName);
        if (boundProperty?.GetValue(validator) is not IComparable bound || !TryConvertToString(bound, out var converted))
        {
            return;
        }

        SetSchemaBound(schema, converted, isMinimum);
    }

    private static void SetSchemaBound(OpenApiSchema schema, string converted, bool isMinimum)
    {
        if (isMinimum)
        {
            schema.Minimum = converted;
            return;
        }

        schema.Maximum = converted;
    }

    private static void SetMinimumConstraint(IPropertyValidator? validator, OpenApiSchema schema)
    {
        if (validator is null)
        {
            return;
        }

        var valueProperty = validator.GetType().GetProperty("ValueToCompare");
        if (valueProperty?.GetValue(validator) is IComparable value && TryConvertToString(value, out var min))
        {
            schema.Minimum = min;
        }
    }

    private static void SetMaximumConstraint(IPropertyValidator? validator, OpenApiSchema schema)
    {
        if (validator is null)
        {
            return;
        }

        var valueProperty = validator.GetType().GetProperty("ValueToCompare");
        if (valueProperty?.GetValue(validator) is IComparable value && TryConvertToString(value, out var max))
        {
            schema.Maximum = max;
        }
    }

    private static bool TryConvertToString(object value, out string result)
    {
        try
        {
            var decimalValue = Convert.ToDecimal(value);
            result = decimalValue.ToString(System.Globalization.CultureInfo.InvariantCulture);
            return true;
        }
        catch (Exception ex) when (ex is FormatException or InvalidCastException or OverflowException or ArgumentNullException)
        {
            result = string.Empty;
            return false;
        }
    }
}
