using System.Net;
using System.Text.Json.Nodes;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApi.IntegrationTests.Infrastructure;
using Shouldly;

namespace Dilcore.WebApi.IntegrationTests;

[TestFixture]
public class RecordLinkEndpointTests : RecordLinkEndpointTestBase
{
    [Test]
    public async Task Create_OnTheStoringSide_ShouldShowTheLinkFromBothSides()
    {
        // Arrange
        var related = await RelateAsync("ManyToOne");
        var customer = await NewRecordAsync(related.Target);

        // Act
        var (status, order) = await PostRecordAsync(related.Source, Link(related.Forward, customer));

        // Assert
        status.ShouldBe(HttpStatusCode.Created);
        order[related.Forward]!.GetValue<string>().ShouldBe(customer.ToString());
        var id = Guid.Parse(order["id"]!.GetValue<string>());
        await DropActivationsAsync();
        (await ValueAsync(related.Source, id, related.Forward)).ShouldBe(Quoted(customer));
        (await ValueAsync(related.Target, customer, related.Reverse)).ShouldBe(Listed(id));
    }

    [Test]
    public async Task Get_WithoutLinks_ShouldAnswerNullOnBothSides()
    {
        // Arrange
        var related = await RelateAsync("ManyToOne");

        // Act
        var order = await NewRecordAsync(related.Source);
        var customer = await NewRecordAsync(related.Target);

        // Assert
        (await ValueAsync(related.Source, order, related.Forward)).ShouldBe("null");
        (await ValueAsync(related.Target, customer, related.Reverse)).ShouldBe("null");
    }

    [Test]
    public async Task Create_OnTheOtherSide_ShouldLinkTheRecords_AndRaiseTheirETags()
    {
        // Arrange
        var related = await RelateAsync("ManyToOne");
        var order = await NewRecordAsync(related.Source);
        var before = await ReadAsync(related.Source, order);

        // Act
        var (status, customer) = await PostRecordAsync(related.Target, Links(related.Reverse, order, order));

        // Assert
        status.ShouldBe(HttpStatusCode.Created);
        customer[related.Reverse]!.ToJsonString().ShouldBe(Listed(order));
        var after = await ReadAsync(related.Source, order);
        after[related.Forward]!.GetValue<string>().ShouldBe(customer["id"]!.GetValue<string>());
        after["eTag"]!.GetValue<string>().ShouldNotBe(before["eTag"]!.GetValue<string>());
    }

    [Test]
    public async Task Update_OnTheStoringSide_ShouldKeepAnOmittedLink_AndClearItOnNull()
    {
        // Arrange
        var related = await RelateAsync("ManyToOne");
        var customer = await NewRecordAsync(related.Target);
        var order = await NewRecordAsync(related.Source, Link(related.Forward, customer));

        // Act
        var (_, kept) = await ChangeAsync(related.Source, order, new JsonObject { ["name"] = "kept" });
        var (status, cleared) = await ChangeAsync(related.Source, order, Link(related.Forward, null));

        // Assert
        kept[related.Forward]!.GetValue<string>().ShouldBe(customer.ToString());
        ShouldBeCleared(status, cleared, related.Forward);
        (await ValueAsync(related.Target, customer, related.Reverse)).ShouldBe("null");
    }

    [TestCase("[]")]
    [TestCase("null")]
    public async Task Update_OnTheOtherSide_ShouldTakeTheArrayAsTheWholeList(string clearing)
    {
        // Arrange
        var related = await RelateAsync("ManyToOne");
        var first = await NewRecordAsync(related.Source);
        var second = await NewRecordAsync(related.Source);
        var customer = await NewRecordAsync(related.Target, Links(related.Reverse, first));

        // Act
        var (_, replaced) = await ChangeAsync(related.Target, customer, Links(related.Reverse, second));
        var firstLink = await ValueAsync(related.Source, first, related.Forward);
        var (status, cleared) = await ChangeAsync(
            related.Target, customer, new JsonObject { [related.Reverse] = JsonNode.Parse(clearing) });

        // Assert
        replaced[related.Reverse]!.ToJsonString().ShouldBe(Listed(second));
        firstLink.ShouldBe("null");
        ShouldBeCleared(status, cleared, related.Reverse);
        (await ValueAsync(related.Source, second, related.Forward)).ShouldBe("null");
    }

    [Test]
    public async Task Write_WithLinksThatAreNoRecords_ShouldReturnEveryErrorByItsPath()
    {
        // Arrange
        var related = await RelateAsync("ManyToOne");
        var child = await CreateEntityAsync(extends: related.TargetId);
        string[] values = ["x", Guid.CreateVersion7().ToString(), (await NewRecordAsync(child.SchemaName)).ToString()];

        // Act
        var statuses = await PostEachAsync(related, values);
        var (status, problem) = await PostRecordAsync(related.Target, BrokenBody(related.Reverse));

        // Assert
        statuses.ShouldBe([HttpStatusCode.BadRequest, HttpStatusCode.BadRequest, HttpStatusCode.BadRequest]);
        status.ShouldBe(HttpStatusCode.BadRequest);
        problem["errors"]!.AsObject().Select(KeyOf).ShouldBe(
            ["name", $"{related.Reverse}[0]", $"{related.Reverse}[1]"], ignoreOrder: true);
    }

    [Test]
    public async Task Write_ALinkOfAnotherWorkspace_ShouldReportItAsMissing()
    {
        // Arrange
        var related = await RelateAsync("ManyToOne");
        var customer = await NewRecordAsync(related.Target);
        var target = await _blueprints.Client.SafeGetEntityDefinitionAsync(related.TargetId);
        var otherEntity = await CreateNamedAsync(_otherWorkspace, target.Value.DisplayName);
        otherEntity.SchemaName.ShouldBe(related.Target);
        using var other = _factory.CreateTenantHttpClient(_otherWorkspace);
        var (_, _, foreign) = await PostAsync(other, otherEntity.SchemaName, "{}");

        // Act
        var (status, _) = await PostRecordAsync(
            related.Source, Link(related.Forward, Guid.Parse(foreign["id"]!.GetValue<string>())));

        // Assert
        status.ShouldBe(HttpStatusCode.BadRequest);
        (await ValueAsync(related.Target, customer, related.Reverse)).ShouldBe("null");
    }

    [Test]
    public async Task Claim_ARecordLinkedElsewhere_ShouldReturn409AndSaveNothing()
    {
        // Arrange
        var related = await RelateAsync("ManyToOne");
        var order = await NewRecordAsync(related.Source);
        var free = await NewRecordAsync(related.Source);
        var first = await NewRecordAsync(related.Target, Links(related.Reverse, order));
        var second = await NewRecordAsync(related.Target);

        // Act
        var (status, _) = await ChangeAsync(related.Target, second, Links(related.Reverse, free, order));

        // Assert
        status.ShouldBe(HttpStatusCode.Conflict);
        (await ValueAsync(related.Source, order, related.Forward)).ShouldBe(Quoted(first));
        (await ValueAsync(related.Source, free, related.Forward)).ShouldBe("null");
        (await ChangeAsync(related.Source, order, Link(related.Forward, second))).Status.ShouldBe(HttpStatusCode.OK);
    }

    [Test]
    public async Task Claim_TheSameRecordAtOnce_ShouldLetOnlyOneWin()
    {
        // Arrange
        var related = await RelateAsync("ManyToOne");
        var order = await NewRecordAsync(related.Source);
        var first = await NewRecordAsync(related.Target);
        var second = await NewRecordAsync(related.Target);

        // Act
        var results = await Task.WhenAll(
            ChangeAsync(related.Target, first, Links(related.Reverse, order)),
            ChangeAsync(related.Target, second, Links(related.Reverse, order)));

        // Assert
        results.Select(StatusOf).ShouldBe(
            [HttpStatusCode.OK, HttpStatusCode.Conflict], ignoreOrder: true);
    }

    [Test]
    public async Task OneToOne_ShouldRefuseATakenRecordFromEitherSide()
    {
        // Arrange
        var related = await RelateAsync("OneToOne");
        var profile = await NewRecordAsync(related.Target);
        var user = await NewRecordAsync(related.Source, Link(related.Forward, profile));
        var spare = await NewRecordAsync(related.Target);

        // Act
        var (taken, _) = await PostRecordAsync(related.Source, Link(related.Forward, profile));
        var (claimed, _) = await ChangeAsync(related.Target, spare, Link(related.Reverse, user));

        // Assert
        taken.ShouldBe(HttpStatusCode.Conflict);
        claimed.ShouldBe(HttpStatusCode.Conflict);
        (await ValueAsync(related.Target, profile, related.Reverse)).ShouldBe(Quoted(user));
    }

    [Test]
    public async Task OneToOne_FromTheOtherSide_ShouldReplaceTheHolder()
    {
        // Arrange
        var related = await RelateAsync("OneToOne");
        var profile = await NewRecordAsync(related.Target);
        var former = await NewRecordAsync(related.Source, Link(related.Forward, profile));
        var latter = await NewRecordAsync(related.Source);

        // Act
        var (status, changed) = await ChangeAsync(related.Target, profile, Link(related.Reverse, latter));

        // Assert
        status.ShouldBe(HttpStatusCode.OK);
        changed[related.Reverse]!.GetValue<string>().ShouldBe(latter.ToString());
        (await ValueAsync(related.Source, former, related.Forward)).ShouldBe("null");
    }

    [Test]
    public async Task SelfRelationship_ShouldLinkRecordsOfOneEntity_ItselfIncluded()
    {
        // Arrange
        var related = await RelateToItselfAsync();
        var child = await NewRecordAsync(related.Source);
        var parent = await NewRecordAsync(related.Source, Links(related.Reverse, child));

        // Act
        var (status, changed) = await ChangeAsync(related.Source, parent, Links(related.Reverse, child, parent));

        // Assert
        status.ShouldBe(HttpStatusCode.OK, changed.ToJsonString());
        changed[related.Reverse]!.ToJsonString().ShouldBe(Listed(child, parent));
        changed[related.Forward]!.GetValue<string>().ShouldBe(parent.ToString());
        (await ChangeAsync(related.Source, parent, [])).Status.ShouldBe(HttpStatusCode.OK);
    }

    [Test]
    public async Task SelfRelationship_SidesThatContradictEachOther_ShouldBeRefused()
    {
        // Arrange
        var related = await RelateToItselfAsync();
        var record = await NewRecordAsync(related.Source);
        var without = Links(related.Reverse);
        without[related.Forward] = record.ToString();
        var with = Links(related.Reverse, record);
        with[related.Forward] = null;

        // Act
        var (emptied, _) = await ChangeAsync(related.Source, record, without);
        var (nulled, _) = await ChangeAsync(related.Source, record, with);

        // Assert
        emptied.ShouldBe(HttpStatusCode.BadRequest);
        nulled.ShouldBe(HttpStatusCode.BadRequest);
        (await ValueAsync(related.Source, record, related.Forward)).ShouldBe("null");
    }

    [Test]
    public async Task Delete_ALinkedRecord_ShouldKeepStoredIds_AndDropItFromComputedFields()
    {
        // Arrange
        var related = await RelateAsync("ManyToOne");
        var customer = await NewRecordAsync(related.Target);
        var order = await NewRecordAsync(related.Source, Link(related.Forward, customer));
        var gone = await NewRecordAsync(related.Source, Link(related.Forward, customer));
        await DeleteAsync(related.Source, gone);
        var computed = await ValueAsync(related.Target, customer, related.Reverse);

        // Act
        await DeleteAsync(related.Target, customer);
        var stored = await ValueAsync(related.Source, order, related.Forward);
        var other = await NewRecordAsync(related.Target, Links(related.Reverse, order));

        // Assert
        computed.ShouldBe(Listed(order));
        stored.ShouldBe(Quoted(customer));
        (await ValueAsync(related.Source, order, related.Forward)).ShouldBe(Quoted(other));
    }

    private async Task DeleteAsync(string entity, Guid id)
    {
        var eTag = (await ReadAsync(entity, id))["eTag"]!.GetValue<string>();
        var deleted = await _data.Client.SafeDeleteRecordAsync(entity, id, eTag);
        deleted.IsSuccess.ShouldBeTrue();
    }

    private static void ShouldBeCleared(HttpStatusCode status, JsonObject record, string name)
    {
        status.ShouldBe(HttpStatusCode.OK, record.ToJsonString());
        record.ContainsKey(name).ShouldBeTrue();
        record[name].ShouldBeNull();
    }

    private static string KeyOf(KeyValuePair<string, JsonNode?> error) => error.Key;

    private static HttpStatusCode StatusOf((HttpStatusCode Status, JsonObject Body) result) => result.Status;

    private static JsonObject BrokenBody(string name) =>
        new() { ["name"] = 1, [name] = new JsonArray(Guid.CreateVersion7().ToString(), null) };

    private async Task<List<HttpStatusCode>> PostEachAsync(RelatedEntities related, string[] values)
    {
        var statuses = new List<HttpStatusCode>();
        foreach (var value in values)
        {
            var body = new JsonObject { [related.Forward] = value };
            statuses.Add((await PostRecordAsync(related.Source, body)).Status);
        }

        return statuses;
    }
}