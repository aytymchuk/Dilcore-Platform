using System.Net;
using System.Security.Claims;
using System.Text;
using Dilcore.Authentication.Abstractions;
using Dilcore.Data.Core.Features.Records.Create;
using Dilcore.Data.Core.Features.Records.Delete;
using Dilcore.Data.Core.Features.Records.Get;
using Dilcore.Data.Core.Features.Records.Update;
using Dilcore.Results.Abstractions;
using FluentResults;
using MediatR;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Newtonsoft.Json.Linq;
using Shouldly;

namespace Dilcore.Data.WebApi.Tests;

[TestFixture]
public class DataEndpointsTests
{
    private const string RecordJson = """{"id":"01950000-0000-7000-8000-000000000001","eTag":"1","title":"Desk"}""";

    [Test]
    public async Task Post_ValidCommand_Returns201WithCanonicalLocationAndUnescapedJson()
    {
        // Arrange
        var recordId = Guid.ParseExact("01950000-0000-7000-8000-000000000001", "D");
        var mediator = new Mock<IMediator>();
        SetupMediatorSuccess(mediator, recordId);
        await using var app = await StartAppAsync(mediator.Object, Permissions.WorkspaceDataWrite);
        using var client = app.GetTestClient();
        using var content = new StringContent("""{"title":"Desk"}""", Encoding.UTF8, "application/json");

        // Act
        using var response = await client.PostAsync(new Uri("/data/CustomerOrder", UriKind.Relative), content);
        var body = await response.Content.ReadAsStringAsync();

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        response.Headers.Location?.ToString().ShouldBe($"/data/customerOrder/{recordId:D}");
        body.ShouldBe(RecordJson);
    }

    [Test]
    public async Task Post_WithoutWorkspaceDataWritePermission_Returns403Forbidden()
    {
        // Arrange
        var mediator = new Mock<IMediator>();
        await using var app = await StartAppAsync(mediator.Object, permission: null);
        using var client = app.GetTestClient();
        using var content = new StringContent("{}", Encoding.UTF8, "application/json");

        // Act
        using var response = await client.PostAsync(new Uri("/data/order", UriKind.Relative), content);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task Post_NotFoundResult_Returns404ProblemDetails()
    {
        // Arrange
        var mediator = new Mock<IMediator>();
        SetupMediatorNotFound(mediator);
        await using var app = await StartAppAsync(mediator.Object, Permissions.WorkspaceDataWrite);
        using var client = app.GetTestClient();
        using var content = new StringContent("{}", Encoding.UTF8, "application/json");

        // Act
        using var response = await client.PostAsync(new Uri("/data/unknown", UriKind.Relative), content);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [TestCase("")]
    [TestCase("[]")]
    [TestCase("42")]
    [TestCase("{broken")]
    [TestCase("""{"title":"a"}{"title":"b"}""")]
    [TestCase("""{"title":"a","title":"b"}""")]
    [TestCase("""{"total":1e400}""")]
    [TestCase("""{"total":NaN}""")]
    public async Task Post_AnythingButOneObject_Returns400(string json)
    {
        // Arrange
        var mediator = new Mock<IMediator>();
        await using var app = await StartAppAsync(mediator.Object, Permissions.WorkspaceDataWrite);
        using var client = app.GetTestClient();
        using var content = new StringContent(json, Encoding.UTF8, "application/json");

        // Act
        using var response = await client.PostAsync(new Uri("/data/order", UriKind.Relative), content);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        mediator.Invocations.ShouldBeEmpty();
    }

    [Test]
    public async Task Get_FoundRecord_Returns200WithTheRecord()
    {
        // Arrange
        var recordId = Guid.ParseExact("01950000-0000-7000-8000-000000000001", "D");
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(new GetRecordQuery("customerOrder", recordId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok(JObject.Parse(RecordJson)));
        await using var app = await StartAppAsync(mediator.Object, Permissions.WorkspaceDataRead);
        using var client = app.GetTestClient();

        // Act
        using var response = await client.GetAsync(new Uri($"/data/customerOrder/{recordId:D}", UriKind.Relative));
        var body = await response.Content.ReadAsStringAsync();

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/json");
        body.ShouldBe(RecordJson);
    }

    [Test]
    public async Task Get_WithoutWorkspaceDataReadPermission_Returns403Forbidden()
    {
        // Arrange
        var mediator = new Mock<IMediator>();
        await using var app = await StartAppAsync(mediator.Object, Permissions.WorkspaceDataWrite);
        using var client = app.GetTestClient();

        // Act
        using var response = await client.GetAsync(new Uri($"/data/order/{Guid.CreateVersion7()}", UriKind.Relative));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task Get_NotFoundResult_Returns404ProblemDetails()
    {
        // Arrange
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<GetRecordQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<JObject>(new NotFoundError("Record was not found.")));
        await using var app = await StartAppAsync(mediator.Object, Permissions.WorkspaceDataRead);
        using var client = app.GetTestClient();

        // Act
        using var response = await client.GetAsync(new Uri($"/data/order/{Guid.CreateVersion7()}", UriKind.Relative));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
    }

    [Test]
    public async Task Get_AnIdThatIsNotAUuid_Returns404()
    {
        // Arrange
        var mediator = new Mock<IMediator>();
        await using var app = await StartAppAsync(mediator.Object, Permissions.WorkspaceDataRead);
        using var client = app.GetTestClient();

        // Act
        using var response = await client.GetAsync(new Uri("/data/order/42", UriKind.Relative));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        mediator.Invocations.ShouldBeEmpty();
    }

    [Test]
    public async Task Patch_ValidCommand_Returns200WithTheRecord()
    {
        // Arrange
        var recordId = Guid.ParseExact("01950000-0000-7000-8000-000000000001", "D");
        var mediator = new Mock<IMediator>();
        SetupUpdateSuccess(mediator, recordId);
        await using var app = await StartAppAsync(mediator.Object, Permissions.WorkspaceDataWrite);

        // Act
        using var response = await PatchAsync(app, $"/data/customerOrder/{recordId:D}", """{"title":"Desk"}""");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).ShouldBe(RecordJson);
    }

    [Test]
    public async Task Patch_WithoutWorkspaceDataWritePermission_Returns403Forbidden()
    {
        // Arrange
        var mediator = new Mock<IMediator>();
        await using var app = await StartAppAsync(mediator.Object, Permissions.WorkspaceDataRead);

        // Act
        using var response = await PatchAsync(app, $"/data/order/{Guid.CreateVersion7()}", "{}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task Patch_ABodyThatIsNotOneObject_Returns400()
    {
        // Arrange
        var mediator = new Mock<IMediator>();
        await using var app = await StartAppAsync(mediator.Object, Permissions.WorkspaceDataWrite);

        // Act
        using var response = await PatchAsync(app, $"/data/order/{Guid.CreateVersion7()}", "[]");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        mediator.Invocations.ShouldBeEmpty();
    }

    [Test]
    public async Task Patch_OutdatedResult_Returns409()
    {
        // Arrange
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<UpdateRecordCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<JObject>(new ConflictError("Record was changed.")));
        await using var app = await StartAppAsync(mediator.Object, Permissions.WorkspaceDataWrite);

        // Act
        using var response = await PatchAsync(app, $"/data/order/{Guid.CreateVersion7()}", "{}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Test]
    public async Task Delete_DeletedRecord_Returns204()
    {
        // Arrange
        var recordId = Guid.CreateVersion7();
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(new DeleteRecordCommand("order", recordId, "3"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok(recordId));
        await using var app = await StartAppAsync(mediator.Object, Permissions.WorkspaceDataWrite);

        // Act
        using var response = await DeleteAsync(app, $"/data/order/{recordId:D}?eTag=3");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await response.Content.ReadAsStringAsync()).ShouldBeEmpty();
    }

    [Test]
    public async Task Delete_WithoutAnETag_ReachesTheUseCase()
    {
        // Arrange
        var recordId = Guid.CreateVersion7();
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(new DeleteRecordCommand("order", recordId, null), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<Guid>(new ValidationError("The eTag is required.")));
        await using var app = await StartAppAsync(mediator.Object, Permissions.WorkspaceDataWrite);

        // Act
        using var response = await DeleteAsync(app, $"/data/order/{recordId:D}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
    }

    [Test]
    public async Task Delete_WithoutWorkspaceDataWritePermission_Returns403Forbidden()
    {
        // Arrange
        var mediator = new Mock<IMediator>();
        await using var app = await StartAppAsync(mediator.Object, Permissions.WorkspaceDataRead);

        // Act
        using var response = await DeleteAsync(app, $"/data/order/{Guid.CreateVersion7()}?eTag=1");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    private static async Task<HttpResponseMessage> DeleteAsync(WebApplication app, string path)
    {
        using var client = app.GetTestClient();
        return await client.DeleteAsync(new Uri(path, UriKind.Relative));
    }

    private static async Task<HttpResponseMessage> PatchAsync(WebApplication app, string path, string json)
    {
        using var client = app.GetTestClient();
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        return await client.PatchAsync(new Uri(path, UriKind.Relative), content);
    }

    private static void SetupUpdateSuccess(Mock<IMediator> mediator, Guid recordId) =>
        mediator.Setup(m => m.Send(
                It.Is<UpdateRecordCommand>(c => c.Id == recordId && c.Body.Value<string>("title") == "Desk"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok(JObject.Parse(RecordJson)));

    private static void SetupMediatorSuccess(Mock<IMediator> mediator, Guid recordId)
    {
        var created = new CreatedRecord("customerOrder", recordId, JObject.Parse(RecordJson));
        mediator.Setup(m => m.Send(
                It.Is<CreateRecordCommand>(c => c.EntitySchemaName == "CustomerOrder" && c.Record.Value<string>("title") == "Desk"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok(created));
    }

    private static void SetupMediatorNotFound(Mock<IMediator> mediator)
    {
        mediator.Setup(m => m.Send(It.IsAny<CreateRecordCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<CreatedRecord>(new NotFoundError("Entity 'unknown' was not found.")));
    }

    private static async Task<WebApplication> StartAppAsync(IMediator mediator, string? permission)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        TestPermissionAuthHandler.CurrentPermission = permission;
        ConfigureServices(builder.Services, mediator);

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapDataEndpoints();
        await app.StartAsync();
        return app;
    }

    private static void ConfigureServices(IServiceCollection services, IMediator mediator)
    {
        services.AddSingleton(mediator);
        services.AddAuthentication(TestPermissionAuthHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, TestPermissionAuthHandler>(TestPermissionAuthHandler.SchemeName, null);
        services.AddAuthorization();
    }
}