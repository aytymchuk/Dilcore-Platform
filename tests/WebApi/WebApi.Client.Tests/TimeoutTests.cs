using System.Net.Sockets;

namespace Dilcore.WebApi.Client.Tests;

/// <summary>Over a real connection, because a mocked handler does not fail the way a socket does.</summary>
[TestFixture]
public class TimeoutTests
{
    [Test]
    public async Task SafeGetTenantAsync_ApiTooSlow_ReturnsTimeout()
    {
        // Arrange
        using var silent = new TcpListener(IPAddress.Loopback, 0);
        silent.Start();
        using var http = new HttpClient { BaseAddress = AddressOf(silent), Timeout = TimeSpan.FromMilliseconds(200) };

        // Act
        var result = await Refit.RestService.For<ITenancyClient>(http).SafeGetTenantAsync();

        // Assert
        ((ApiError)result.Errors[0]).Code.ShouldBe(ProblemDetailsConstants.Timeout);
    }

    private static Uri AddressOf(TcpListener listener) => new($"http://{listener.LocalEndpoint}");
}