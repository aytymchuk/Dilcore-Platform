using Dilcore.Results.Abstractions;
using FluentValidation.Results;
using Humanizer;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Logging;

namespace Dilcore.FluentValidation.Extensions.MinimalApi;

/// <summary>
/// Endpoint filter that automatically validates request parameters using FluentValidation.
/// Returns Problem Details response with validation errors on failure.
/// </summary>
public sealed partial class ValidationEndpointFilter<T> : IEndpointFilter where T : class
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var services = context.HttpContext.RequestServices;
        var logger = services.GetService<ILogger<ValidationEndpointFilter<T>>>();
        var validator = services.GetService<IValidator<T>>();

        if (validator is null)
        {
            return await SkipMissingValidatorAsync(context, next, logger);
        }

        var argument = context.Arguments.OfType<T>().FirstOrDefault();
        if (argument is null)
        {
            return await SkipMissingArgumentAsync(context, next, logger);
        }

        return await ValidateAndContinueAsync(context, next, logger, validator, argument);
    }

    private static async ValueTask<object?> SkipMissingValidatorAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next,
        ILogger<ValidationEndpointFilter<T>>? logger)
    {
        if (logger is not null)
        {
            LogValidationSkippedNoValidatorRegisteredForTypeTypeNameRequestMethodPath(logger, typeof(T).Name,
                context.HttpContext.Request.Method, context.HttpContext.Request.Path);
        }

        return await next(context);
    }

    private static async ValueTask<object?> SkipMissingArgumentAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next,
        ILogger<ValidationEndpointFilter<T>>? logger)
    {
        if (logger is not null)
        {
            LogValidationSkippedArgumentOfTypeTypeNameNotFoundRequestMethodPath(logger, typeof(T).Name,
                context.HttpContext.Request.Method, context.HttpContext.Request.Path);
        }

        return await next(context);
    }

    private static async ValueTask<object?> ValidateAndContinueAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next,
        ILogger<ValidationEndpointFilter<T>>? logger,
        IValidator<T> validator,
        T argument)
    {
        var validationResult = await validator.ValidateAsync(argument);

        if (validationResult.IsValid)
        {
            return await next(context);
        }

        LogValidationFailure(logger, context, validationResult);
        return CreateValidationProblem(validationResult);
    }

    private static void LogValidationFailure(
        ILogger<ValidationEndpointFilter<T>>? logger,
        EndpointFilterInvocationContext context,
        ValidationResult validationResult)
    {
        if (logger is null)
        {
            return;
        }

        LogValidationFailedForTypeTypenameRequestMethodPathErrorsErrors(logger, typeof(T).Name,
            context.HttpContext.Request.Method, context.HttpContext.Request.Path,
            FormatValidationErrors(validationResult));
    }

    private static string FormatValidationErrors(ValidationResult validationResult)
    {
        return string.Join("; ", validationResult.Errors
            .GroupBy(GetPropertyName)
            .Select(FormatPropertyErrors));
    }

    private static ValidationProblem CreateValidationProblem(ValidationResult validationResult)
    {
        var errors = validationResult.Errors
            .GroupBy(GetPropertyName)
            .ToDictionary(
                GetCamelizedPropertyName,
                GetErrorMessages);

        return TypedResults.ValidationProblem(
            errors,
            title: ProblemDetailsConstants.DataValidationTitle,
            detail: ProblemDetailsConstants.DataValidationDetail,
            type: $"{ProblemDetailsConstants.TypeBaseUri}/data-validation-failed",
            extensions: new Dictionary<string, object?>
            {
                [ProblemDetailsConstants.ErrorCodeKey] = ProblemDetailsConstants.DataValidationFailed
            }
        );
    }

    private static string GetPropertyName(ValidationFailure error) => error.PropertyName;

    private static string FormatPropertyErrors(IGrouping<string, ValidationFailure> group) =>
        $"{group.Key}: {string.Join(", ", group.Select(GetErrorMessage))}";

    private static string GetCamelizedPropertyName(IGrouping<string, ValidationFailure> group) =>
        group.Key.Camelize();

    private static string[] GetErrorMessages(IGrouping<string, ValidationFailure> group) =>
        group.Select(GetErrorMessage).ToArray();

    private static string GetErrorMessage(ValidationFailure error) => error.ErrorMessage;

    [LoggerMessage(LogLevel.Warning, "Validation failed for type {typeName}. Request: {method} {path}. Errors: {errors}")]
    static partial void LogValidationFailedForTypeTypenameRequestMethodPathErrorsErrors(ILogger<ValidationEndpointFilter<T>> logger, string typeName, string method, PathString path, string errors);

    [LoggerMessage(LogLevel.Debug, "Validation skipped: Argument of type {typeName} not found. Request: {method} {path}")]
    static partial void LogValidationSkippedArgumentOfTypeTypeNameNotFoundRequestMethodPath(ILogger<ValidationEndpointFilter<T>> logger, string typeName, string method, PathString path);

    [LoggerMessage(LogLevel.Debug, "Validation skipped: No validator registered for type {typeName}. Request: {method} {path}")]
    static partial void LogValidationSkippedNoValidatorRegisteredForTypeTypeNameRequestMethodPath(ILogger<ValidationEndpointFilter<T>> logger, string typeName, string method, PathString path);
}
