using System.Runtime.ExceptionServices;

namespace Dilcore.Blueprints.Actors;

internal sealed record StepExecutionOutcome(
    bool IsSuccess,
    EntityDefinitionGrainResult? Result,
    ExceptionDispatchInfo? Failure)
{
    public static StepExecutionOutcome Succeeded(EntityDefinitionGrainResult result) =>
        new(true, result, null);

    public static StepExecutionOutcome Refused(EntityDefinitionGrainResult result) =>
        new(false, result, null);

    public static StepExecutionOutcome Failed(ExceptionDispatchInfo failure) =>
        new(false, null, failure);
}