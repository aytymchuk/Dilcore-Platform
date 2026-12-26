using Bunit;
using Dilcore.WebApp.Components.Common.Cards;
using MudBlazor.Services;

namespace Dilcore.WebApp.Tests.Components.Common.Cards;

[TestFixture]
public class EntityCardTests : BunitContext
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
        // Act
        var cut = RenderWithTitle(title);

        // Assert
        AssertInitials(cut, expectedInitials);
    }

    [Test]
    public void EntityCard_ShouldRenderRole()
    {
        // Arrange
        var role = "Admin";

        // Act
        var cut = RenderWithRole(role);

        // Assert
        cut.Markup.ShouldContain(role);
    }

    [Test]
    public void EntityCard_ShouldRenderStatusLabel()
    {
        // Arrange
        var statusLabel = "Active";

        // Act
        var cut = RenderWithStatusLabel(statusLabel);

        // Assert
        cut.Markup.ShouldContain(statusLabel);
    }

    [Test]
    public void EntityCard_ShouldRenderTitleAndSubtitle_WhenProvided()
    {
        // Arrange
        var title = "Test Title";
        var subtitle = "Test Subtitle";

        // Act
        var cut = RenderWithTitleAndSubtitle(title, subtitle);

        // Assert
        cut.Find("h6").TextContent.ShouldBe(title);
        cut.Find(".mud-typography-body2").TextContent.ShouldBe(subtitle);
    }

    [Test]
    public void EntityCard_ShouldRenderButton_WithCorrectText()
    {
        // Arrange
        var buttonText = "Click Me";

        // Act
        var cut = RenderWithButtonText(buttonText);

        // Assert
        cut.Find("button").TextContent.ShouldContain(buttonText);
    }

    [Test]
    public void EntityCard_ShouldTriggerOnClick_WhenButtonClicked()
    {
        // Act
        var clicked = false;
        var cut = RenderWithOnClick(MarkClicked);
        cut.Find("button").Click();

        // Assert
        clicked.ShouldBeTrue();

        void MarkClicked()
        {
            clicked = true;
        }
    }

    private IRenderedComponent<EntityCard> RenderWithTitle(string title)
    {
        return Render<EntityCard>(AddTitle);

        void AddTitle(ComponentParameterCollectionBuilder<EntityCard> parameters)
        {
            parameters.Add(p => p.Title, title);
        }
    }

    private IRenderedComponent<EntityCard> RenderWithRole(string role)
    {
        return Render<EntityCard>(AddRole);

        void AddRole(ComponentParameterCollectionBuilder<EntityCard> parameters)
        {
            parameters.Add(p => p.Role, role);
        }
    }

    private IRenderedComponent<EntityCard> RenderWithStatusLabel(string statusLabel)
    {
        return Render<EntityCard>(AddStatusLabel);

        void AddStatusLabel(ComponentParameterCollectionBuilder<EntityCard> parameters)
        {
            parameters.Add(p => p.StatusLabel, statusLabel);
        }
    }

    private IRenderedComponent<EntityCard> RenderWithTitleAndSubtitle(string title, string subtitle)
    {
        return Render<EntityCard>(AddTitleAndSubtitle);

        void AddTitleAndSubtitle(ComponentParameterCollectionBuilder<EntityCard> parameters)
        {
            parameters.Add(p => p.Title, title);
            parameters.Add(p => p.Subtitle, subtitle);
        }
    }

    private IRenderedComponent<EntityCard> RenderWithButtonText(string buttonText)
    {
        return Render<EntityCard>(AddButtonText);

        void AddButtonText(ComponentParameterCollectionBuilder<EntityCard> parameters)
        {
            parameters.Add(p => p.ButtonText, buttonText);
        }
    }

    private IRenderedComponent<EntityCard> RenderWithOnClick(Action onClick)
    {
        return Render<EntityCard>(AddOnClick);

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