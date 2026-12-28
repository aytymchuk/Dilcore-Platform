namespace Dilcore.WebApp.Bff.Tests;

[TestFixture]
public class ClerkConfigurationTests
{
    [Test]
    public async Task Start_WithoutClient_RunsAndSendsLoginToFailurePage()
    {
        // Arrange: the shared configuration has the authority and audience only.
        await using var factory = new BffFactory(TestEnvironments.Testing);
        factory.Settings[ClerkTestSettings.AuthorityKey] = ClerkTestSettings.Authority;
        factory.Settings[ClerkTestSettings.AudienceKey] = ClerkTestSettings.Audience;
        using var client = factory.CreateClient(new() { AllowAutoRedirect = false });
        using var login = new HttpRequestMessage(HttpMethod.Get, "/bff/login");
        login.Headers.Add("Sec-Fetch-Site", "same-origin");

        // Act
        using var health = await client.GetAsync("/health");
        using var response = await client.SendAsync(login);

        // Assert
        health.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.Location!.ToString().ShouldBe("/login-failed");
    }

    [TestCase(ClerkTestSettings.ClientIdKey)]
    [TestCase(ClerkTestSettings.ClientSecretKey)]
    [TestCase(ClerkTestSettings.AuthorityKey)]
    [TestCase(ClerkTestSettings.AudienceKey)]
    public void Start_WithPartialClient_Fails(string missingKey)
    {
        // Arrange
        using var factory = new BffFactory(TestEnvironments.Testing);
        ClerkTestSettings.Apply(factory.Settings);
        factory.Settings[missingKey] = string.Empty;

        // Act & Assert
        var exception = Should.Throw<InvalidOperationException>(factory.CreateClient);
        exception.Message.ShouldContain("AuthenticationSettings:Clerk");
    }
}