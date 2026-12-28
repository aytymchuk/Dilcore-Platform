namespace Dilcore.WebApp.Bff.Tests;

public abstract class SignInTestBase
{
    private protected SignInHost Host { get; private set; } = null!;

    [SetUp]
    public void StartHost() => Host = new SignInHost();

    [TearDown]
    public void StopHost() => Host.Dispose();
}