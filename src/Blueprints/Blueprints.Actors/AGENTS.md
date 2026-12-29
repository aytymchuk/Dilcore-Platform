# Blueprints.Actors

`EntityDefinitionGrain`, `EntityDefinitionValidator`, `FieldSchemaProcessor`, and `BlueprintDefinitionStorage` implement Blueprints actor behavior. Grains enforce definition invariants and persist through Store. The entity grain keeps both sides of a relationship in step: it names each on the other, marks the link owner, and removes the matching side. Related-grain lookups use the owning grain's tenant, and storage rejects a missing or mismatched tenant before touching MongoDB. This project does not reference Blueprints.Core.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)