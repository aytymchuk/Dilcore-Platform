using Dilcore.Data.Core.Features.Records.Links;
using Dilcore.Data.Core.Features.Records.Shared;
using Dilcore.Data.Core.Tests.Features.Records.Create;
using MediatR;
using Moq;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Tests.Features.Records.Links;

[TestFixture]
public class ValidateRecordLinksBehaviorTests
{
    private static readonly Guid Found = Guid.ParseExact("01950000-0000-7000-8000-000000000001", "D");

    [Test]
    public async Task Handle_ExistingRecords_SplitsOwnLinksFromThoseOfRelatedRecords()
    {
        // Arrange
        var fakes = Fakes(RecordLinksFakes.Stored(), RecordLinksFakes.Computed());
        SetupExisting(fakes, Found);

        // Act
        await HandleAsync(fakes, $$"""{"customerId":"{{Found}}","lineIds":["{{Found}}","{{Found}}"]}""");

        // Assert
        fakes.Context.Errors.ShouldBeEmpty();
        fakes.Context.Own["customerId"]!.ToString(Newtonsoft.Json.Formatting.None)
            .ShouldBe($$"""{"$uuid":"{{Found}}"}""");
        var inbound = fakes.Context.Inbound.ShouldHaveSingleItem();
        (inbound.Field, inbound.EntitySchemaName, inbound.LinkName).ShouldBe(("lineIds", "line", "orderId"));
        inbound.Ids.ShouldBe([Found]);
    }

    [TestCase("null")]
    [TestCase("[]")]
    public async Task Handle_NoRecords_ClearsTheLinks(string cleared)
    {
        // Arrange
        var fakes = Fakes(RecordLinksFakes.Stored(), RecordLinksFakes.Computed());

        // Act
        await HandleAsync(fakes, $$"""{"customerId":null,"lineIds":{{cleared}}}""");

        // Assert
        fakes.Context.Own["customerId"]!.Type.ShouldBe(JTokenType.Null);
        fakes.Context.Inbound.ShouldHaveSingleItem().Ids.ShouldBeEmpty();
    }

    [Test]
    public async Task Handle_ValuesThatAreNoRecords_KeepsAnErrorForEachPath()
    {
        // Arrange
        var fakes = Fakes(
            RecordLinksFakes.Stored(), RecordLinksFakes.Computed(), RecordLinksFakes.Computed("noteIds"));

        // Act
        await HandleAsync(
            fakes, $$"""{"customerId":"x","lineIds":["{{Guid.CreateVersion7()}}",null],"noteIds":"{{Found}}"}""");

        // Assert
        fakes.Context.Errors.Select(PathOf).ShouldBe(
            ["customerId", "lineIds[0]", "lineIds[1]", "noteIds"], ignoreOrder: true);
    }

    [Test]
    public async Task Handle_FieldWithTheNameOfARelationship_IsNoLink()
    {
        // Arrange
        var title = RecordTestSchemas.Scalar("customerId", FieldType.String);
        var entity = new EntitySchemaContext { Schema = RecordTestSchemas.Entity("order", false, title) };
        var fakes = new RecordLinksFakes(entity: entity, fields: RecordLinksFakes.Stored());

        // Act
        await HandleAsync(fakes, """{"customerId":"text"}""");

        // Assert
        fakes.Context.Errors.ShouldBeEmpty();
        fakes.Context.Own.Count.ShouldBe(0);
    }

    [Test]
    public async Task Handle_Write_IndexesStoredLinksAndThoseItChangesElsewhere()
    {
        // Arrange
        var fakes = Fakes(RecordLinksFakes.Stored(), RecordLinksFakes.Computed("profileId", isMany: false));

        // Act
        await HandleAsync(fakes, """{"profileId":null}""");

        // Assert
        VerifyIndex(fakes, "order", "customerId", isUnique: false);
        VerifyIndex(fakes, "line", "orderId", isUnique: true);
    }

    [Test]
    public async Task Handle_RelatedEntityWithAFieldOfTheCounterpartName_RefusesToWriteIt()
    {
        // Arrange
        var fakes = Fakes(RecordLinksFakes.Computed());
        var field = RecordTestSchemas.Scalar("orderId", FieldType.String);
        fakes.SetupEntity(RecordTestSchemas.Entity("line", false, field));

        // Act
        await HandleAsync(fakes, """{"lineIds":[]}""");

        // Assert
        fakes.Context.Errors.ShouldHaveSingleItem().Path.ShouldBe("lineIds");
    }

    [Test]
    public async Task Handle_Write_IndexesWithTheRequestsToken()
    {
        // Arrange
        var fakes = Fakes(RecordLinksFakes.Stored());
        using var source = new CancellationTokenSource();

        // Act
        await HandleAsync(fakes, "{}", source.Token);

        // Assert
        fakes.Repository.Verify(x => x.EnsureIndexAsync("order", "customerId", false, source.Token), Times.Once);
    }

    [Test]
    public async Task Handle_InvalidLink_CreatesNoIndex()
    {
        // Arrange
        var fakes = Fakes(RecordLinksFakes.Stored(), RecordLinksFakes.Computed());

        // Act
        await HandleAsync(fakes, """{"customerId":"x","lineIds":[]}""");

        // Assert
        fakes.Repository.Verify(
            x => x.EnsureIndexAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    // The names match, but each side leads to another entity, so they are two relationships.
    [TestCase("customer", "line")]
    [TestCase("order", "line")]
    [TestCase("customer", "order")]
    public async Task Handle_SidesOfTwoRelationships_AreNotComparedAsASelfLink(string storedTo, string computedTo)
    {
        // Arrange
        var id = Guid.CreateVersion7();
        var fakes = Fakes(Side("parentId", "childIds", storedTo, true), Side("childIds", "parentId", computedTo, false));
        SetupExisting(fakes, id);

        // Act
        await HandleAsync(fakes, $$"""{"parentId":"{{id}}","childIds":[]}""", id: id);

        // Assert
        fakes.Context.Errors.ShouldBeEmpty();
    }

    [Test]
    public async Task Handle_SelfRelationshipSidesThatDisagree_KeepsAnError()
    {
        // Arrange
        var id = Guid.CreateVersion7();
        var fakes = Fakes(Side("parentId", "childIds", "order", true), Side("childIds", "parentId", "order", false));
        SetupExisting(fakes, id);

        // Act
        await HandleAsync(fakes, $$"""{"parentId":"{{id}}","childIds":[]}""", id: id);

        // Assert
        fakes.Context.Errors.ShouldHaveSingleItem().Path.ShouldBe("childIds");
    }

    private static RelationshipFieldGrainDto Side(string name, string counterpart, string related, bool isStored) =>
        new()
        {
            Name = name,
            CounterpartName = counterpart,
            RelatedEntitySchemaName = related,
            IsStored = isStored,
            IsMany = isStored is false
        };

    private static RecordLinksFakes Fakes(params RelationshipFieldGrainDto[] fields) => new(fields: fields);

    private static void SetupExisting(RecordLinksFakes fakes, params Guid[] ids) =>
        fakes.Repository
            .Setup(x => x.FindExistingAsync(
                It.IsAny<string>(), It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok<IReadOnlyList<Guid>>(ids));

    private static void VerifyIndex(RecordLinksFakes fakes, string entity, string link, bool isUnique) =>
        fakes.Repository.Verify(
            x => x.EnsureIndexAsync(entity, link, isUnique, It.IsAny<CancellationToken>()), Times.Once);

    private static Task<Result<JObject>> HandleAsync(
        RecordLinksFakes fakes, string body, CancellationToken cancellationToken = default, Guid? id = null)
    {
        var behavior = new ValidateRecordLinksBehavior<Data.Core.Features.Records.Update.UpdateRecordCommand, JObject>(
            fakes.Reader, fakes.Repository.Object, new RecordLinkIndexes(fakes.Repository.Object), fakes.Context);
        var command = new Data.Core.Features.Records.Update.UpdateRecordCommand(
            "order", id ?? Guid.CreateVersion7(), RecordTestSchemas.Read(body));

        return behavior.Handle(command, NextAsync, cancellationToken);
    }

    private static Task<Result<JObject>> NextAsync(CancellationToken cancellationToken) =>
        Task.FromResult(Result.Ok(new JObject()));

    private static string PathOf(ValidationError error) => error.Path!;
}