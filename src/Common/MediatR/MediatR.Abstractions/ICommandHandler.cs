namespace Dilcore.MediatR.Abstractions;

/// <summary>
/// Defines a handler for a command that returns a Result.
/// </summary>
/// <typeparam name="TCommand">The type of command being handled.</typeparam>
public interface ICommandHandler<TCommand> : IRequestHandler<TCommand, Result>
    where TCommand : ICommand
{
}
