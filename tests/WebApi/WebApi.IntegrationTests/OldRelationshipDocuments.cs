using MongoDB.Bson;

namespace Dilcore.WebApi.IntegrationTests;

/// <summary>Two related definitions as they were stored before ownership and the second reverse name.</summary>
internal static class OldRelationshipDocuments
{
    public static (BsonDocument Order, BsonDocument Customer, Guid OrderId, Guid CustomerId) Create()
    {
        var orderId = Guid.CreateVersion7();
        var customerId = Guid.CreateVersion7();
        var suffix = Guid.NewGuid().ToString("N");

        var buyer = Reference("buyer", "ManyToOne", customerId);
        buyer["reverseSchemaName"] = "purchases";
        var order = Definition(orderId, $"oldOrder{suffix}", buyer);
        var customer = Definition(customerId, $"oldCustomer{suffix}", Reference("purchases", "OneToMany", orderId));

        return (order, customer, orderId, customerId);
    }

    private static BsonDocument Reference(string schemaName, string type, Guid relatedId)
    {
        return new BsonDocument
        {
            ["schemaName"] = schemaName,
            ["referenceType"] = type,
            ["relatedEntityDefinitionId"] = ToBinary(relatedId),
            ["relatedEntitySchemaName"] = "related"
        };
    }

    private static BsonDocument Definition(Guid id, string schemaName, BsonDocument reference)
    {
        var definition = LegacyIndexDocuments.ActiveDefinition(schemaName);
        definition["_id"] = ToBinary(id);
        definition["references"] = new BsonArray { reference };
        return definition;
    }

    private static BsonBinaryData ToBinary(Guid id) => new(id, GuidRepresentation.Standard);
}