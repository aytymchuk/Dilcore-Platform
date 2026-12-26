namespace Dilcore.MediatR.Abstractions;

/// <summary>
/// Represents a command that returns a Result.
/// </summary>
public interface ICommand : IRequest<Result>
{
}
