using Dilcore.WebApp.Bff.Extensions;
using Dilcore.WebApp.Bff.Proxy;
using Microsoft.Extensions.DependencyInjection;

namespace Dilcore.WebApp.Bff.Tests;

/// <summary>A further API needs a name, an address and routes, and gets the same rules.</summary>
[TestFixture]
public class ApiProxySecondApiTests : ApiProxyTestBase
{
    private StubPlatformApi _reports = null!;

    [OneTimeSetUp]
    public async Task StartReportsAsync() => _reports = await StubPlatformApi.StartAsync();

    [OneTimeTearDown]
    public async Task StopReportsAsync() => await _reports.DisposeAsync();

    [SetUp]
    public void ForgetRequests() => _reports.Requests.Clear();

    private protected override void AddServices(IServiceCollection services)
    {
        var address = new Uri(_reports.Url);
        services.AddBackendApi(new BackendApi("reports-api", address, "/api/reports", ["/api/reports/{**path}"]));
    }

    [Test]
    public async Task Get_PathOfTheSecondApi_GoesThereWithTheToken()
    {
        // Act
        using var response = await Spa.GetAsync("/api/reports/monthly");

        // Assert
        var request = _reports.Requests.ShouldHaveSingleItem();
        request.Path.ShouldBe("/monthly");
        request.Headers["Authorization"].ShouldBe("Bearer access-token-1");
        Api.Requests.ShouldBeEmpty();
    }

    [Test]
    public async Task Get_PathOfTheSecondApiWithoutTheAppHeaders_ReturnsForbidden()
    {
        // Act
        using var response = await Host.SendAsync("/api/reports/monthly");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        _reports.Requests.ShouldBeEmpty();
    }
}