namespace Dilcore.MediatR.Extensions.Tests;

public class ServiceCollectionTestCommand : ICommand<string>
{
    public string Input { get; set; } = string.Empty;
}
