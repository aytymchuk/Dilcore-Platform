namespace Dilcore.MediatR.Extensions.Tests;

public class TestQuery : IQuery<string>
{
    public int Id { get; set; }
    public string? SearchTerm { get; set; }
}
