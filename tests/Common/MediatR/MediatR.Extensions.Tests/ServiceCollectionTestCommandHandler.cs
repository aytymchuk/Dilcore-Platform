using FluentResults;

namespace Dilcore.MediatR.Extensions.Tests;

public class ServiceCollectionTestCommandHandler : ICommandHandler<ServiceCollectionTestCommand, string>
{
    public Task<Result<string>> Handle(ServiceCollectionTestCommand request, CancellationToken cancellationToken)
    {
        if (request.Input == "Throw")
        {
            throw new InvalidOperationException("Test Exception");
        }

        if (request.Input == "FailRequest")
        {
            return Task.FromResult(Result.Fail<string>("Simulated Error"));
        }

        return Task.FromResult(Result.Ok($"Processed: {request.Input}"));
    }
}
