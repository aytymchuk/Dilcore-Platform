using System.Net;
using Dilcore.Identity.Contracts.Profile;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApp.Features.Users.CurrentUser;
using Dilcore.WebApp.Models.Users;
using Refit;

namespace Dilcore.WebApp.Tests.Features.Users.CurrentUser;

[TestFixture]
public class GetCurrentUserQueryHandlerTests
{
    private Mock<IIdentityClient> _identityClientMock = null!;
    private GetCurrentUserQueryHandler _handler = null!;

    [SetUp]
    public void Setup()
    {
        _identityClientMock = new Mock<IIdentityClient>();
        _handler = new GetCurrentUserQueryHandler(_identityClientMock.Object);
    }

    [Test]
    public async Task Handle_Should_Return_User_When_Client_Returns_Success()
    {
        var expectedUserDto = CreateExpectedUserDto();
        SetupSuccessfulGetCurrentUser(expectedUserDto);

        var result = await _handler.Handle(new GetCurrentUserQuery(), CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(UserModel.FromDto(expectedUserDto));
    }

    [Test]
    public async Task Handle_Should_Return_Null_When_Client_Returns_404()
    {
        var apiException = await CreateNotFoundExceptionAsync();
        SetupFailedGetCurrentUser(apiException);

        var result = await _handler.Handle(new GetCurrentUserQuery(), CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeNull();
    }

    [Test]
    public async Task Handle_Should_Return_Original_Error_When_Client_Returns_Other_Error()
    {
        SetupFailedGetCurrentUser(new Exception("Fail"));

        var result = await _handler.Handle(new GetCurrentUserQuery(), CancellationToken.None);

        result.IsFailed.ShouldBeTrue();
        result.HasError<UserNotFoundError>().ShouldBeFalse();
    }

    private static UserDto CreateExpectedUserDto()
    {
        return new UserDto(
            Guid.CreateVersion7(),
            "test@example.com",
            "John",
            "Doe",
            DateTime.UtcNow);
    }

    private void SetupSuccessfulGetCurrentUser(UserDto expectedUserDto)
    {
        _identityClientMock
            .Setup(x => x.GetCurrentUserAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedUserDto);
    }

    private void SetupFailedGetCurrentUser(Exception exception)
    {
        _identityClientMock
            .Setup(x => x.GetCurrentUserAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(exception);
    }

    private static async Task<ApiException> CreateNotFoundExceptionAsync()
    {
        return await ApiException.Create(
            new HttpRequestMessage(),
            HttpMethod.Get,
            new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent("") },
            new RefitSettings());
    }
}
