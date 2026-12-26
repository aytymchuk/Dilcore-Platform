using Bunit;
using Dilcore.WebApp.Components.Common.Cards;
using MudBlazor.Services;

namespace Dilcore.WebApp.Tests.Components.Common.Cards;

[TestFixture]
public class EntityCardTests : Bunit.TestContext
{
    public EntityCardTests()
    {
        Services.AddMudServices();
    }

    [TestCase("Acme Corp", "AC")]
    [TestCase("Acme", "AC")]
    [TestCase("A", "A")]
    [TestCase("", "")]
    [TestCase("   ", "")]
    public void EntityCard_ShouldRenderInitials(string title, string expectedInitials)
    {
        var cut = RenderWithTitle(title);

        AssertInitials(cut, expectedInitials);
    }

    [Test]
    public void EntityCard_ShouldRenderRole()
    {
        var role = "Admin";

        var cut = RenderWithRole(role);

        cut.Markup.ShouldContain(role);
    }

    [Test]
    public void EntityCard_ShouldRenderStatusLabel()
    {
        var statusLabel = "Active";

        var cut = RenderWithStatusLabel(statusLabel);

        cut.Markup.ShouldContain(statusLabel);
    }

    [Test]
    public void EntityCard_ShouldRenderTitleAndSubtitle_WhenProvided()
    {
        var title = "Test Title";
        var subtitle = "Test Subtitle";

        var cut = RenderWithTitleAndSubtitle(title, subtitle);

        cut.Find("h6").TextContent.ShouldBe(title);
        cut.Find(".mud-typography-body2").TextContent.ShouldBe(subtitle);
    }

    [Test]
    public void EntityCard_ShouldRenderButton_WithCorrectText()
    {
        var buttonText = "Click Me";

        var cut = RenderWithButtonText(buttonText);

        cut.Find("button").TextContent.ShouldContain(buttonText);
    }

    [Test]
    public void EntityCard_ShouldTriggerOnClick_WhenButtonClicked()
    {
        var clicked = false;
        var cut = RenderWithOnClick(MarkClicked);

        cut.Find("button").Click();

        clicked.ShouldBeTrue();

        void MarkClicked()
        {
            clicked = true;
        }
    }

    private IRenderedComponent<EntityCard> RenderWithTitle(string title)
    {
        return RenderComponent<EntityCard>(AddTitle);

        void AddTitle(ComponentParameterCollectionBuilder<EntityCard> parameters)
        {
            parameters.Add(p => p.Title, title);
        }
    }

    private IRenderedComponent<EntityCard> RenderWithRole(string role)
    {
        return RenderComponent<EntityCard>(AddRole);

        void AddRole(ComponentParameterCollectionBuilder<EntityCard> parameters)
        {
            parameters.Add(p => p.Role, role);
        }
    }

    private IRenderedComponent<EntityCard> RenderWithStatusLabel(string statusLabel)
    {
        return RenderComponent<EntityCard>(AddStatusLabel);

        void AddStatusLabel(ComponentParameterCollectionBuilder<EntityCard> parameters)
        {
            parameters.Add(p => p.StatusLabel, statusLabel);
        }
    }

    private IRenderedComponent<EntityCard> RenderWithTitleAndSubtitle(string title, string subtitle)
    {
        return RenderComponent<EntityCard>(AddTitleAndSubtitle);

        void AddTitleAndSubtitle(ComponentParameterCollectionBuilder<EntityCard> parameters)
        {
            parameters.Add(p => p.Title, title);
            parameters.Add(p => p.Subtitle, subtitle);
        }
    }

    private IRenderedComponent<EntityCard> RenderWithButtonText(string buttonText)
    {
        return RenderComponent<EntityCard>(AddButtonText);

        void AddButtonText(ComponentParameterCollectionBuilder<EntityCard> parameters)
        {
            parameters.Add(p => p.ButtonText, buttonText);
        }
    }

    private IRenderedComponent<EntityCard> RenderWithOnClick(Action onClick)
    {
        return RenderComponent<EntityCard>(AddOnClick);

        void AddOnClick(ComponentParameterCollectionBuilder<EntityCard> parameters)
        {
            parameters.Add(p => p.OnClick, onClick);
        }
    }

    private static void AssertInitials(IRenderedComponent<EntityCard> cut, string expectedInitials)
    {
        if (string.IsNullOrEmpty(expectedInitials))
        {
            AssertEmptyInitials(cut, expectedInitials);
            return;
        }

        cut.Markup.ShouldContain(expectedInitials);
    }

    private static void AssertEmptyInitials(IRenderedComponent<EntityCard> cut, string expectedInitials)
    {
        var initialsEl = cut.FindAll(".rounded-lg").FirstOrDefault();
        initialsEl.ShouldNotBeNull();
        initialsEl.TextContent.Trim().ShouldBe(expectedInitials);
    }
}
