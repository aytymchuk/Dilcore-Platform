# Blueprints.Actors

`EntityDefinitionGrain`, `EntityRelationshipGrain`, `EntityDefinitionValidator`, `FieldSchemaProcessor`, and `BlueprintDefinitionStorage` implement Blueprints actor behavior. Grains enforce definition invariants and persist through Store. The entity grain keeps both sides of a relationship in step: it names each on the other, marks the link owner, removes the matching side, and edits the texts of both sides. When a grain's own save fails, it undoes what it changed on the related entity and reads its saved state again. `EntityRelationshipGrain`, one per tenant, runs add, remove and edit one at a time, so two entity grains never wait for each other. How to call them is in [core.md](../../../.rules/core.md). Related-grain lookups use the owning grain's tenant, and storage rejects a missing or mismatched tenant before touching MongoDB. This project does not reference Blueprints.Core.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)