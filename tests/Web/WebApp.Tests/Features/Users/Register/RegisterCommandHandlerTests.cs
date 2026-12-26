using Dilcore.Identity.Contracts.Profile;
using Dilcore.Identity.Contracts.Register;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApp.Features.Users.Register;
using Dilcore.WebApp.Models.Users;
using FluentResults;

namespace Dilcore.WebApp.Tests.Features.Users.Register;

[TestFixture]
public class RegisterCommandHandlerTests
{
    private Mock<IIdentityClient> _identityClientMock = null!;
    private RegisterCommandHandler _handler = null!;

    [SetUp]
    public void Setup()
    {
        _identityClientMock = new Mock<IIdentityClient>();
        _handler = new RegisterCommandHandler(_identityClientMock.Object);
    }

    [Test]
    public async Task Handle_Should_Call_SafeRegisterUserAsync_With_Correct_UserDto()
    {
        // Arrange
        var parameters = CreateParameters("test@example.com", "John", "Doe");
        var expectedUserDto = CreateUserDto(parameters);
        SetupSuccessfulRegister(expectedUserDto);

        // Act
        var result = await _handler.Handle(new RegisterCommand(parameters), CancellationToken.None);

        // Assert
        AssertSuccessfulRegistration(result, expectedUserDto, parameters);
        VerifyRegisterCalled(parameters);
    }

    [Test]
    public async Task Handle_Should_Return_Fail_When_Client_Fails()
    {
        // Arrange
        var parameters = CreateParameters("fail@example.com", "Fail", "User");
        const string expectedError = "API Error";
        SetupFailedRegister(expectedError);

        // Act
        var result = await _handler.Handle(new RegisterCommand(parameters), CancellationToken.None);

        // Assert
        AssertFailedRegistration(result, expectedError);
    }

    private static RegisterUserParameters CreateParameters(string email, string firstName, string lastName)
    {
        return new RegisterUserParameters
        {
            Email = email,
            FirstName = firstName,
            LastName = lastName
        };
    }

    private static UserDto CreateUserDto(RegisterUserParameters parameters)
    {
        return new UserDto(
            Guid.CreateVersion7(),
            parameters.Email,
            parameters.FirstName,
            parameters.LastName,
            DateTime.UtcNow);
    }

    private void SetupSuccessfulRegister(UserDto expectedUserDto)
    {
        _identityClientMock
            .Setup(x => x.RegisterUserAsync(It.IsAny<RegisterUserDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedUserDto);
    }

    private void SetupFailedRegister(string expectedError)
    {
        _identityClientMock
            .Setup(x => x.RegisterUserAsync(It.IsAny<RegisterUserDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception(expectedError));
    }

    private static void AssertSuccessfulRegistration(
        Result<UserModel> result,
        UserDto expectedUserDto,
        RegisterUserParameters parameters)
    {
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldNotBeNull();
        result.Value.Id.ShouldBe(expectedUserDto.Id);
        result.Value.Email.ShouldBe(parameters.Email);
        result.Value.FirstName.ShouldBe(parameters.FirstName);
        result.Value.LastName.ShouldBe(parameters.LastName);
    }

    private void VerifyRegisterCalled(RegisterUserParameters parameters)
    {
        _identityClientMock.Verify(x => x.RegisterUserAsync(
            It.Is<RegisterUserDto>(dto => MatchesParameters(dto, parameters)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private static bool MatchesParameters(RegisterUserDto dto, RegisterUserParameters parameters)
    {
        return dto.Email == parameters.Email
            && dto.FirstName == parameters.FirstName
            && dto.LastName == parameters.LastName;
    }

    private static void AssertFailedRegistration(Result<UserModel> result, string expectedError)
    {
        result.IsFailed.ShouldBeTrue();
        result.Errors.ShouldNotBeEmpty();
        result.Errors.ShouldContain(e => e.Message == expectedError);
    }
}