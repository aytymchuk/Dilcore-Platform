namespace Dilcore.Blueprints.Domain.Tests;

public record SchemaNameExampleSet(
    SchemaNameExample[] Generated,
    SchemaNameValidity[] Validity,
    RelationshipSchemaNameExample[] Relationship);