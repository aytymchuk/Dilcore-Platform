using Bunit;
using Dilcore.WebApp.Features.Tenants.List;
using Dilcore.WebApp.Models.Tenants;
using Dilcore.WebApp.Services;
using Dilcore.WebApp.Services.Loading;
using FluentResults;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;

namespace Dilcore.WebApp.Tests.Features.Tenants.List;

[TestFixture]
public class TenantListComponentTests
{
    private BunitContext _ctx = default!;
    private Mock<ISender> _mockMediator = default!;
    private Mock<IAppNavigator> _mockNavigator = default!;
    private Mock<IDialogService> _mockDialogService = default!;
    private Mock<ILoadingService> _mockLoadingService = default!;

    private const string ExpectedEntityCardSubtitle = "0 active projects • 0 members";

    [SetUp]
    public void Setup()
    {
        _ctx = new BunitContext();
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _ctx.Services.AddMudServices();

        _mockMediator = new Mock<ISender>();
        _mockNavigator = new Mock<IAppNavigator>();
        _mockDialogService = new Mock<IDialogService>();
        _mockLoadingService = new Mock<ILoadingService>();

        RegisterServices();
        _ctx.Render<MudPopoverProvider>();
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
    public void RendersTenantCards_WhenQuerySucceeds()
    {
        // Arrange
        SetupSuccessfulQuery(CreateTestTenants());

        // Act
        var cut = _ctx.Render<TenantList>();

        // Assert
        AssertTenantCardsRendered(cut);
        cut.FindAll("div[data-testid='loading-tenants']").ShouldBeEmpty();
    }

    [Test]
    public void RendersTenantDetails_ForEachCard()
    {
        // Arrange
        SetupSuccessfulQuery(CreateTestTenants());

        // Act
        var cut = _ctx.Render<TenantList>();

        // Assert
        AssertTenantCardDetails(cut);
    }

    [Test]
    public void RendersCreateEntityCard_WhenQuerySucceeds()
    {
        // Arrange
        SetupSuccessfulQuery(CreateTestTenants());

        // Act
        var cut = _ctx.Render<TenantList>();

        // Assert
        cut.Find("div[data-testid='create-tenant-card']").TextContent.ShouldContain("Deploy New Tenant");
    }

    [Test]
    public void NavigatesToWorkspace_WhenTenantCardClicked()
    {
        // Arrange
        SetupSuccessfulQuery([CreateTenant("Solo Tenant", "solo-tenant", "Only tenant")]);

        // Act
        var cut = _ctx.Render<TenantList>();
        ClickTenantSelectButton(cut);

        // Assert
        _mockNavigator.Verify(n => n.ToTenantWorkspace("solo-tenant"), Times.Once);
    }

    [Test]
    public void RendersOnlyCreateCard_WhenQueryReturnsEmptyList()
    {
        // Arrange
        SetupSuccessfulQuery(new List<Tenant>());

        // Act
        var cut = _ctx.Render<TenantList>();

        // Assert
        AssertEmptyTenantList(cut);
    }

    [Test]
    public void RendersEmptyState_WhenQueryFails()
    {
        // Arrange
        SetupFailedQuery();

        // Act
        var cut = _ctx.Render<TenantList>();

        // Assert
        AssertEmptyTenantList(cut);
    }

    private void RegisterServices()
    {
        _ctx.Services.AddSingleton(_mockMediator.Object);
        _ctx.Services.AddSingleton<IAppNavigator>(_mockNavigator.Object);
        _ctx.Services.AddSingleton(_mockDialogService.Object);
        _ctx.Services.AddSingleton(_mockLoadingService.Object);
    }

    private void SetupSuccessfulQuery(List<Tenant> tenants)
    {
        var result = Result.Ok(tenants);
        _mockMediator
            .Setup(m => m.Send(It.IsAny<GetTenantListQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);
    }

    private void SetupFailedQuery()
    {
        var failedResult = Result.Fail<List<Tenant>>("Something went wrong");
        _mockMediator
            .Setup(m => m.Send(It.IsAny<GetTenantListQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(failedResult);
    }

    private static void AssertTenantCardsRendered(IRenderedComponent<TenantList> cut)
    {
        var cards = cut.FindAll("div[data-testid='tenant-card']");
        cards.Count.ShouldBe(2);
        cards[0].TextContent.ShouldContain("Acme Corp");
        cards[1].TextContent.ShouldContain("Fin Consult");
    }

    private static void AssertTenantCardDetails(IRenderedComponent<TenantList> cut)
    {
        var cards = cut.FindAll("div[data-testid='tenant-card']");
        cards[0].TextContent.ShouldContain("Acme Corp");
        cards[0].TextContent.ShouldContain(ExpectedEntityCardSubtitle);
        cards[1].TextContent.ShouldContain("Fin Consult");
        cards[1].TextContent.ShouldContain(ExpectedEntityCardSubtitle);
    }

    private static void ClickTenantSelectButton(IRenderedComponent<TenantList> cut)
    {
        var card = cut.Find("div[data-testid='tenant-card']");
        var selectButton = card.QuerySelector("button");
        selectButton.ShouldNotBeNull();
        selectButton.Click();
    }

    private static void AssertEmptyTenantList(IRenderedComponent<TenantList> cut)
    {
        cut.FindAll("div[data-testid='loading-tenants']").ShouldBeEmpty();
        cut.Find("div[data-testid='create-tenant-card']").TextContent.ShouldContain("Deploy New Tenant");
        cut.FindAll("div[data-testid='tenant-card']").ShouldBeEmpty();
    }

    private static List<Tenant> CreateTestTenants()
    {
        return
        [
            CreateTenant("Acme Corp", "acme-corp", "Enterprise solutions provider"),
            CreateTenant("Fin Consult", "fin-consult", "Financial consulting services")
        ];
    }

    private static Tenant CreateTenant(string name, string systemName, string description)
    {
        return new Tenant
        {
            Id = Guid.NewGuid(),
            Name = name,
            SystemName = systemName,
            Description = description
        };
    }
}