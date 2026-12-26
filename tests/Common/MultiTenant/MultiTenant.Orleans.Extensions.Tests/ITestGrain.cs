namespace Dilcore.MultiTenant.Orleans.Extensions.Tests;

public interface ITestGrain : IGrain
{
    Task DoSomethingAsync();
}
