using Dilcore.Data.Actors.Abstractions;
using Dilcore.Data.Core.Abstractions;
using Moq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Tests.Features.Records.Links;

[TestFixture]
public class RecordLinksTests
{
    private static readonly Guid Record = Guid.ParseExact("01950000-0000-7000-8000-000000000001", "D");
    private static readonly Guid First = Guid.ParseExact("01950000-0000-7000-8000-000000000002", "D");
    private static readonly Guid Second = Guid.ParseExact("01950000-0000-7000-8000-000000000003", "D");

    [TestCase(true, """{"customerId":null,"lineIds":["01950000-0000-7000-8000-000000000002","01950000-0000-7000-8000-000000000003"]}""")]
    [TestCase(false, """{"customerId":null,"lineIds":"01950000-0000-7000-8000-000000000002"}""")]
    public async Task AddToAsync_LinkedRecords_AddsBothSides(bool isMany, string expected)
    {
        // Arrange
        var fakes = new RecordLinksFakes(
            fields: [RecordLinksFakes.Stored(), RecordLinksFakes.Computed(isMany: isMany)]);
        SetupLinking(fakes, new LinkHolder(First, Record), new LinkHolder(Second, Record));

        // Act
        var result = await fakes.Links.AddToAsync(Record, [], CancellationToken.None);

        // Assert
        result.Value.ToString(Formatting.None).ShouldBe(expected);
    }

    [Test]
    public async Task AddToAsync_NoRecords_AnswersNullOnBothSides()
    {
        // Arrange
        var fakes = new RecordLinksFakes(fields: [RecordLinksFakes.Computed()]);
        SetupLinking(fakes);

        // Act
        var result = await fakes.Links.AddToAsync(Record, new JObject(), CancellationToken.None);

        // Assert
        result.Value["lineIds"]!.Type.ShouldBe(JTokenType.Null);
    }

    [Test]
    public async Task AddReadableAsync_LookupThrows_LeavesTheFieldOut()
    {
        // Arrange
        var fakes = new RecordLinksFakes(fields: [RecordLinksFakes.Computed(), RecordLinksFakes.Stored()]);
        fakes.Repository
            .Setup(x => x.FindLinkingAsync("line", "orderId", new[] { Record }, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new TimeoutException());
        var body = new JObject();

        // Act
        await fakes.Links.AddReadableAsync(Record, body, CancellationToken.None);

        // Assert
        body.ContainsKey("lineIds").ShouldBeFalse();
        body.ContainsKey("customerId").ShouldBeTrue();
    }

    [Test]
    public async Task ReloadAsync_ChangedRecords_TellsTheirGrains()
    {
        // Arrange
        var fakes = new RecordLinksFakes();
        var grain = new Mock<IEntityDataGrain>();
        fakes.GrainFactory.Setup(f => f.GetGrain<IEntityDataGrain>(First, "acme", null)).Returns(grain.Object);

        // Act
        await fakes.Links.ReloadAsync([First]);

        // Assert
        grain.Verify(g => g.ReloadAsync(), Times.Once);
    }

    [Test]
    public async Task ReloadAsync_OneGrainFails_StillTellsTheOthersAndDoesNotFail()
    {
        // Arrange
        var fakes = new RecordLinksFakes();
        SetupGrain(fakes, First).Setup(g => g.ReloadAsync()).ThrowsAsync(new TimeoutException());
        var second = SetupGrain(fakes, Second);

        // Act
        await fakes.Links.ReloadAsync([First, Second]);

        // Assert
        second.Verify(g => g.ReloadAsync(), Times.Once);
    }

    private static Mock<IEntityDataGrain> SetupGrain(RecordLinksFakes fakes, Guid id)
    {
        var grain = new Mock<IEntityDataGrain>();
        fakes.GrainFactory.Setup(f => f.GetGrain<IEntityDataGrain>(id, "acme", null)).Returns(grain.Object);
        return grain;
    }

    private static void SetupLinking(RecordLinksFakes fakes, params LinkHolder[] holders) =>
        fakes.Repository
            .Setup(x => x.FindLinkingAsync("line", "orderId", new[] { Record }, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok<IReadOnlyList<LinkHolder>>(holders));
}