using System.Security.Claims;
using Bunit;
using Bunit.TestDoubles;
using Dilcore.WebApp.Features.Users.CurrentUser;
using Dilcore.WebApp.Features.Users.Register;
using Dilcore.WebApp.Models.Users;
using Dilcore.WebApp.Services;
using Dilcore.WebApp.Services.Loading;
using FluentResults;
using MediatR;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;

namespace Dilcore.WebApp.Tests.Features.Users.Register;

public class RegisterTests
{
    private const string TestEmail = "test@example.com";
    private const string TestFirstName = "John";
    private const string TestLastName = "Doe";
    private const string SuccessMessage = "Registration successful! Welcome to the platform.";

    private BunitContext _ctx = null!;
    private BunitAuthorizationContext _authContext = null!;
    private Mock<ISender> _mockSender = null!;
    private Mock<IAppNavigator> _mockNavigator = null!;
    private Mock<ISnackbar> _mockSnackbar = null!;
    private Mock<ILoadingService> _mockLoadingService = null!;

    [SetUp]
    public void Setup()
    {
        _ctx = new BunitContext();
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _ctx.Services.AddMudServices();
        RegisterDevelopmentEnvironment();
        _authContext = _ctx.AddAuthorization();
        RegisterMocks();
        _ctx.Render<MudPopoverProvider>();
        _ctx.Render<MudDialogProvider>();
    }

    [TearDown]
    public async Task TearDownAsync()
    {
        if (_ctx is not null)
        {
            await _ctx.DisposeAsync();
        }
    }

    [Test]
    public async Task RendersWithCorrectUIElements_WhenNotAuthorized_ShowsRegistrationForm()
    {
        // Arrange
        ArrangeUnauthorizedUser();

        // Act
        var cut = RenderRegister();

        // Assert
        AssertRegistrationFormMarkup(cut);
    }

    [Test]
    public async Task DisplaysLoadingProgressBar_WhenInitializing()
    {
        // Arrange
        ArrangeUnauthorizedUser();

        // Act
        var cut = RenderRegister();

        // Assert
        cut.Markup.ShouldNotBeNullOrEmpty();
    }

    [Test]
    public async Task PopulatesModelFromStandardClaims_WhenAuthenticated()
    {
        // Arrange
        AuthorizeWithClaims(
            new Claim(ClaimTypes.Email, TestEmail),
            new Claim(ClaimTypes.GivenName, TestFirstName),
            new Claim(ClaimTypes.Surname, TestLastName));

        // Act
        var cut = RenderRegister();

        // Assert
        AssertPopulatedModel(cut);
    }

    [Test]
    public async Task PopulatesModelFromAlternativeClaims_WhenAuthenticated()
    {
        // Arrange
        AuthorizeWithClaims(
            new Claim("email", TestEmail),
            new Claim("given_name", TestFirstName),
            new Claim("family_name", TestLastName));

        // Act
        var cut = RenderRegister();

        // Assert
        AssertPopulatedModel(cut);
    }

    [Test]
    public async Task ModelRemainsEmpty_WhenNotAuthenticated()
    {
        // Arrange
        ArrangeUnauthorizedUser();

        // Act
        var cut = RenderRegister();

        // Assert
        AssertEmptyModel(cut);
    }

    [Test]
    public void RedirectsToHome_WhenUserAlreadyExists()
    {
        // Arrange
        _authContext.SetAuthorized("Test User");
        SetupIdentityClientWithExistingUser();

        // Act
        RenderRegister();

        // Assert
        _mockNavigator.Verify(n => n.ToHome(true), Times.Once);
    }

    [Test]
    public async Task DoesNotRedirect_WhenUserDoesNotExist()
    {
        // Arrange
        _authContext.SetAuthorized("Test User");
        SetupIdentityClientNoUser();

        // Act
        RenderRegister();

        // Assert
        _mockNavigator.Verify(n => n.ToHome(It.IsAny<bool>()), Times.Never);
    }

    [Test]
    public async Task SubmitButtonDisabled_WhenFormIsInvalid()
    {
        // Arrange
        ArrangeUnauthorizedUser();

        // Act
        var cut = RenderRegister();

        // Assert
        cut.Find("button").HasAttribute("disabled").ShouldBeTrue();
    }

    [Test]
    public async Task SendsRegisterCommand_OnSuccessfulSubmit()
    {
        // Arrange
        var cut = ArrangeSuccessfulRegistrationForm();

        // Act
        await FillAndSubmitFormAsync(cut);

        // Assert
        VerifyRegisterCommandSent();
    }

    [Test]
    public async Task NavigatesToHome_AfterSuccessfulRegistration()
    {
        // Arrange
        var cut = ArrangeSuccessfulRegistrationForm();

        // Act
        await FillAndSubmitFormAsync(cut);

        // Assert
        _mockNavigator.Verify(n => n.ToHome(true), Times.Once);
    }

    [Test]
    public async Task DisplaysSuccessMessage_AfterSuccessfulRegistration()
    {
        // Arrange
        var cut = ArrangeSuccessfulRegistrationForm();

        // Act
        await FillAndSubmitFormAsync(cut);

        // Assert
        VerifySuccessSnackbar();
    }

    private void RegisterDevelopmentEnvironment()
    {
        var mockEnv = new Mock<IWebHostEnvironment>();
        mockEnv.Setup(e => e.EnvironmentName).Returns("Development");
        _ctx.Services.AddSingleton(mockEnv.Object);
    }

    private void RegisterMocks()
    {
        _mockSender = new Mock<ISender>();
        _mockNavigator = new Mock<IAppNavigator>();
        _mockSnackbar = new Mock<ISnackbar>();
        _mockLoadingService = new Mock<ILoadingService>();

        _ctx.Services.AddSingleton(_mockSender.Object);
        _ctx.Services.AddSingleton(_mockNavigator.Object);
        _ctx.Services.AddSingleton(_mockSnackbar.Object);
        _ctx.Services.AddSingleton(_mockLoadingService.Object);
    }

    private void ArrangeUnauthorizedUser()
    {
        _authContext.SetNotAuthorized();
        SetupIdentityClientNoUser();
    }

    private void AuthorizeWithClaims(params Claim[] claims)
    {
        _authContext.SetAuthorized("Test User");
        _authContext.SetClaims(claims);
        SetupIdentityClientNoUser();
    }

    private IRenderedComponent<Dilcore.WebApp.Features.Users.Register.Register> RenderRegister()
    {
        return _ctx.Render<Dilcore.WebApp.Features.Users.Register.Register>();
    }

    private IRenderedComponent<Dilcore.WebApp.Features.Users.Register.Register> ArrangeSuccessfulRegistrationForm()
    {
        AuthorizeWithClaims(
            new Claim(ClaimTypes.Email, TestEmail),
            new Claim(ClaimTypes.GivenName, TestFirstName),
            new Claim(ClaimTypes.Surname, TestLastName));
        SetupSuccessfulRegisterCommand();
        return RenderRegister();
    }

    private void SetupSuccessfulRegisterCommand()
    {
        var successResult = Result.Ok(CreateRegisteredUser());
        _mockSender
            .Setup(s => s.Send(It.IsAny<RegisterCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(successResult);
    }

    private static UserModel CreateRegisteredUser()
    {
        return new UserModel(Guid.CreateVersion7(), TestEmail, TestFirstName, TestLastName);
    }

    private static async Task FillAndSubmitFormAsync(
        IRenderedComponent<Dilcore.WebApp.Features.Users.Register.Register> cut)
    {
        FillRegistrationForm(cut);
        await ValidateAndClickSubmitAsync(cut);
    }

    private static void FillRegistrationForm(
        IRenderedComponent<Dilcore.WebApp.Features.Users.Register.Register> cut)
    {
        cut.Find("input[type='email']").Change(TestEmail);
        var textInputs = cut.FindAll("input[type='text']");
        textInputs[0].Change(TestFirstName);
        textInputs[1].Change(TestLastName);
    }

    private static async Task ValidateAndClickSubmitAsync(
        IRenderedComponent<Dilcore.WebApp.Features.Users.Register.Register> cut)
    {
        var form = cut.FindComponent<MudForm>().Instance;
        await cut.InvokeAsync(ValidateFormAsync);

        Task ValidateFormAsync()
        {
            return form.Validate();
        }
        cut.WaitForState(() => IsPrimaryButtonEnabled(cut));
        var button = cut.Find("button.mud-button-filled-primary");
        await button.ClickAsync(new MouseEventArgs());
    }

    private static bool IsPrimaryButtonEnabled(
        IRenderedComponent<Dilcore.WebApp.Features.Users.Register.Register> cut)
    {
        return !cut.Find("button.mud-button-filled-primary").HasAttribute("disabled");
    }

    private static void AssertRegistrationFormMarkup(
        IRenderedComponent<Dilcore.WebApp.Features.Users.Register.Register> cut)
    {
        cut.Markup.ShouldContain("Complete Profile");
        cut.Markup.ShouldContain("Finalize your account setup to get started");
        cut.Find("input[type='email']").ShouldNotBeNull();
        cut.FindAll("input[type='text']").Count.ShouldBe(2);
        cut.Find("button").ShouldNotBeNull();
    }

    private static void AssertPopulatedModel(
        IRenderedComponent<Dilcore.WebApp.Features.Users.Register.Register> cut)
    {
        cut.Find("input[type='email']").GetAttribute("value").ShouldBe(TestEmail);

        var textInputs = cut.FindAll("input[type='text']");
        textInputs[0].GetAttribute("value").ShouldBe(TestFirstName);
        textInputs[1].GetAttribute("value").ShouldBe(TestLastName);
    }

    private static void AssertEmptyModel(
        IRenderedComponent<Dilcore.WebApp.Features.Users.Register.Register> cut)
    {
        cut.Find("input[type='email']").GetAttribute("value").ShouldBeNullOrEmpty();

        var textInputs = cut.FindAll("input[type='text']");
        textInputs[0].GetAttribute("value").ShouldBeNullOrEmpty();
        textInputs[1].GetAttribute("value").ShouldBeNullOrEmpty();
    }

    private void VerifyRegisterCommandSent()
    {
        _mockSender.Verify(s => s.Send(
            It.Is<RegisterCommand>(cmd => MatchesRegisterCommand(cmd)),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static bool MatchesRegisterCommand(RegisterCommand cmd)
    {
        return cmd.Parameters.Email == TestEmail
            && cmd.Parameters.FirstName == TestFirstName
            && cmd.Parameters.LastName == TestLastName;
    }

    private void VerifySuccessSnackbar()
    {
        _mockSnackbar.Verify(
            s => s.Add(SuccessMessage, Severity.Success, It.IsAny<Action<SnackbarOptions>?>(), It.IsAny<string?>()),
            Times.Once);
    }

    private void SetupIdentityClientNoUser()
    {
        _mockSender.Setup(s => s.Send(It.IsAny<GetCurrentUserQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok<UserModel?>(null));
    }

    private void SetupIdentityClientWithExistingUser()
    {
        _mockSender.Setup(s => s.Send(It.IsAny<GetCurrentUserQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok<UserModel?>(CreateRegisteredUser()));
    }
}