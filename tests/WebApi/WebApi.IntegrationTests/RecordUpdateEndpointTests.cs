using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.Blueprints.Contracts.EntityDefinitions.Update;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApi.IntegrationTests.Infrastructure;
using Newtonsoft.Json.Linq;
using Shouldly;
using static Dilcore.WebApi.IntegrationTests.EntityDefinitionEndpointDtos;

namespace Dilcore.WebApi.IntegrationTests;

[TestFixture]
public class RecordUpdateEndpointTests : RecordEndpointTestBase
{
    [Test]
    public async Task Update_ShouldChangeOnlyTheValuesSent_AndAnswerWhatIsStored()
    {
        // Arrange
        var (entity, id, eTag) = await CreateRecordAsync(EveryFieldType(), EveryValue(Guid.CreateVersion7()));
        var before = (await _data.Client.SafeGetRecordAsync(entity.SchemaName, id)).Value;
        await DropActivationsAsync();

        // Act
        var changes = new JObject { ["eTag"] = eTag, ["flag"] = false, ["createdAt"] = "x", ["id"] = "x" };
        var updated = await _data.Client.SafeUpdateRecordAsync(entity.SchemaName, id, changes);

        // Assert
        updated.IsSuccess.ShouldBeTrue();
        ShouldHaveChangedOnlyTheFlag(before, updated.Value);
        await DropActivationsAsync();
        var stored = await _data.Client.SafeGetRecordAsync(entity.SchemaName, id);
        Text(stored.Value).ShouldBe(Text(updated.Value));
    }

    [Test]
    public async Task Update_ShouldMergeObjects_ReplaceArrays_AndSetNulls()
    {
        // Arrange
        var body = JObject.Parse(
            """{"address":{"city":"Kyiv","geo":{"lat":1,"lon":2}},"home":{"city":"Lviv"},"lines":[{"amount":1},{"amount":2}]}""");
        var (entity, id, eTag) = await CreateRecordAsync(NestedFields(), body);

        // Act
        var (status, record) = await PatchAsync(
            _http, entity.SchemaName, id,
            $$$"""{"eTag":"{{{eTag}}}","address":{"geo":{"lat":3}},"home":null,"lines":[{"amount":5}]}""");

        // Assert
        status.ShouldBe(HttpStatusCode.OK);
        record["address"]!.ToJsonString().ShouldBe("""{"city":"Kyiv","geo":{"lat":3,"lon":2}}""");
        record["home"].ShouldBeNull();
        record.ContainsKey("home").ShouldBeTrue();
        record["lines"]!.ToJsonString().ShouldBe("""[{"amount":5}]""");
    }

    [Test]
    public async Task Update_ShouldKeepTheValuesOfARemovedField()
    {
        // Arrange
        var (entity, id, eTag) = await CreateRecordAsync(
            [Field("Old", "String", "old"), Field("Kept", "String", "kept")],
            new JObject { ["old"] = "a", ["kept"] = "b" });
        await ReplaceFieldsAsync(entity, [Field("Kept", "String", "kept")]);

        // Act
        var (_, record) = await PatchAsync(_http, entity.SchemaName, id, $$"""{"eTag":"{{eTag}}","old":"z","kept":"c"}""");

        // Assert
        record["old"]!.GetValue<string>().ShouldBe("a");
        record["kept"]!.GetValue<string>().ShouldBe("c");
    }

    [Test]
    public async Task Update_ShouldReturnEveryErrorByItsPath()
    {
        // Arrange
        var (entity, id, _) = await CreateRecordAsync(NestedFields(), []);

        // Act
        var (status, problem) = await PatchAsync(
            _http, entity.SchemaName, id, """{"address":{"city":1},"lines":[{"amount":"1"}],"unknown":1}""");

        // Assert
        status.ShouldBe(HttpStatusCode.BadRequest);
        var errors = problem["errors"]!.AsObject();
        errors.Select(FieldPathOf).ShouldBe(["eTag", "address.city", "lines[0].amount"], ignoreOrder: true);
    }

    [Test]
    public async Task Update_WithOneETagTwiceAtOnce_ShouldChangeTheRecordOnce()
    {
        // Arrange
        var (entity, id, eTag) = await CreateRecordAsync(NestedFields(), []);

        // Act
        var body = $$"""{"eTag":"{{eTag}}"}""";
        var results = await Task.WhenAll(
            PatchAsync(_http, entity.SchemaName, id, body),
            PatchAsync(_http, entity.SchemaName, id, body));
        await DropActivationsAsync();
        var outdated = await PatchAsync(_http, entity.SchemaName, id, body);

        // Assert
        results.Select(StatusOf).ShouldBe([HttpStatusCode.OK, HttpStatusCode.Conflict], ignoreOrder: true);
        outdated.Status.ShouldBe(HttpStatusCode.Conflict);
    }

    [Test]
    public async Task Update_ShouldReturn404_ForAnUnknownRecordAndAnUnknownEntity()
    {
        // Arrange
        var (entity, id, _) = await CreateRecordAsync(NestedFields(), []);

        // Act
        var unknownRecord = await PatchAsync(_http, entity.SchemaName, Guid.CreateVersion7(), """{"eTag":"1"}""");
        var unknownEntity = await PatchAsync(_http, "nothing", id, """{"eTag":"1"}""");

        // Assert
        unknownRecord.Status.ShouldBe(HttpStatusCode.NotFound);
        unknownEntity.Status.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task Update_OfAnEntityMadeAbstract_ShouldReturn400()
    {
        // Arrange
        var (entity, id, _) = await CreateRecordAsync(NestedFields(), []);
        var request = new UpdateEntityDefinitionDto { ETag = entity.ETag, IsAbstract = true };
        (await _blueprints.Client.SafeUpdateEntityDefinitionAsync(entity.Id, request)).IsSuccess.ShouldBeTrue();

        // Act
        var (status, _) = await PatchAsync(_http, entity.SchemaName, id, """{"eTag":"1"}""");

        // Assert
        status.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task Update_InAnotherWorkspace_ShouldReturn404_AndChangeNothing()
    {
        // Arrange
        var name = $"Shared {Guid.CreateVersion7():N}";
        var entity = await CreateNamedAsync(_workspace, name);
        await CreateNamedAsync(_otherWorkspace, name);
        var id = Guid.CreateVersion7();
        var created = await PostAsync(_http, entity.SchemaName, $$"""{"id":"{{id}}"}""");
        var eTag = created.Record["eTag"]!.GetValue<string>();
        using var other = _factory.CreateTenantHttpClient(_otherWorkspace);

        // Act
        var (status, _) = await PatchAsync(other, entity.SchemaName, id, """{"eTag":"1"}""");

        // Assert
        status.ShouldBe(HttpStatusCode.NotFound);
        var own = await _data.Client.SafeGetRecordAsync(entity.SchemaName, id);
        own.Value["eTag"]!.Value<string>().ShouldBe(eTag);
    }

    [Test]
    public async Task Update_WithoutTheDataWritePermission_ShouldReturn403()
    {
        // Arrange
        var member = $"rec-auditor-{Guid.CreateVersion7():N}";
        await BaseIntegrationTest.SeedMemberAsync(_factory, member, _workspace, "auditor");
        var owner = _factory.FakeUser.UserId;
        _factory.FakeUser.UserId = member;

        // Act
        var (status, _) = await PatchAsync(_http, "anything", Guid.CreateVersion7(), """{"eTag":"1"}""");

        // Assert
        _factory.FakeUser.UserId = owner;
        status.ShouldBe(HttpStatusCode.Forbidden);
    }

    private static List<FieldDefinitionDto> NestedFields() =>
    [
        Field("Address", "Object", "address",
            [Field("City", "String", "city"), Field("Geo", "Object", "geo",
                [Field("Lat", "Number", "lat"), Field("Lon", "Number", "lon")])]),
        Field("Home", "Object", "home", [Field("City", "String", "city")]),
        Field("Lines", "Array", "lines", [Field("Amount", "Number", "amount")])
    ];

    private async Task<(EntityDefinitionDto Entity, Guid Id, string ETag)> CreateRecordAsync(
        List<FieldDefinitionDto> fields, JObject body)
    {
        var entity = await CreateEntityAsync(fields: fields);
        var created = await _data.Client.SafeCreateRecordAsync(entity.SchemaName, body);
        created.IsSuccess.ShouldBeTrue();
        var record = created.Value;
        return (entity, Guid.Parse(record["id"]!.Value<string>()!), record["eTag"]!.Value<string>()!);
    }

    private static void ShouldHaveChangedOnlyTheFlag(JObject before, JObject after)
    {
        ETagOf(after).ShouldBeGreaterThan(ETagOf(before));
        string.CompareOrdinal(after["updatedAt"]!.ToString(), before["updatedAt"]!.ToString()).ShouldBeGreaterThan(0);
        var expected = (JObject)before.DeepClone();
        expected["flag"] = false;
        expected["eTag"] = after["eTag"];
        expected["updatedAt"] = after["updatedAt"];
        Text(after).ShouldBe(Text(expected));
    }

    private static long ETagOf(JObject record) =>
        long.Parse(record["eTag"]!.Value<string>()!, CultureInfo.InvariantCulture);

    private static HttpStatusCode StatusOf((HttpStatusCode Status, JsonObject Body) result) => result.Status;

    private static string FieldPathOf(KeyValuePair<string, JsonNode?> error) => error.Key;

    private static async Task<(HttpStatusCode Status, JsonObject Body)> PatchAsync(
        HttpClient client, string entity, Guid id, string json)
    {
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await client.PatchAsync(new Uri($"/data/{entity}/{id}", UriKind.Relative), content);
        var text = await response.Content.ReadAsStringAsync();
        return (response.StatusCode, text.Length == 0 ? [] : JsonNode.Parse(text)!.AsObject());
    }
}